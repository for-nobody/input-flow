[CmdletBinding()]
param([string]$PackageRoot)

$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest
$repo = Split-Path -Parent $PSScriptRoot
$assets = if ($PackageRoot) {
    Join-Path $PackageRoot 'Assets'
} else {
    Join-Path $repo 'apps/settings-winui/InputFlow.Settings/Assets'
}

Add-Type -AssemblyName System.Drawing

function Read-IconFrames([string]$Path, [int[]]$Sizes) {
    $bytes = [IO.File]::ReadAllBytes($Path)
    if ([BitConverter]::ToUInt32($bytes, 0) -ne 0x00010000 -or
        [BitConverter]::ToUInt16($bytes, 4) -ne $Sizes.Count) {
        throw "Invalid ICO header or frame count: $Path"
    }
    for ($i = 0; $i -lt $Sizes.Count; $i++) {
        $size = $Sizes[$i]
        $entry = 6 + 16 * $i
        if ($bytes[$entry] -ne ($size % 256) -or $bytes[$entry + 1] -ne ($size % 256) -or
            [BitConverter]::ToUInt16($bytes, $entry + 6) -ne 32) {
            throw "Incorrect ICO frame at size ${size}: $Path"
        }
        $length = [BitConverter]::ToInt32($bytes, $entry + 8)
        $offset = [BitConverter]::ToInt32($bytes, $entry + 12)
        $stream = [IO.MemoryStream]::new($bytes, $offset, $length, $false)
        try {
            $frame = [Drawing.Bitmap]::new($stream)
            try {
                if ($frame.Width -ne $size -or $frame.Height -ne $size -or
                    $frame.GetPixel(0, 0).A -ne 0 -or
                    -not [Drawing.Image]::IsAlphaPixelFormat($frame.PixelFormat)) {
                    throw "Frame must preserve its dimensions and alpha: $Path ($size px)"
                }
            } finally { $frame.Dispose() }
        } finally { $stream.Dispose() }
        [pscustomobject]@{ Size = $size; Length = $length }
    }
}

$application = @(Read-IconFrames (Join-Path $assets 'AppIcon.ico') @(16, 20, 24, 32, 40, 48, 64, 128, 256))
$states = @('rules-active', 'touchpad-active', 'all-active', 'paused', 'warning', 'error')
$stateFrames = @()
foreach ($theme in @('dark', 'light')) {
    foreach ($state in $states) {
        $frames = @(Read-IconFrames (Join-Path $assets "Status/$theme-$state.ico") @(16, 20, 24, 32, 40, 48))
        $stateFrames += [pscustomobject]@{ Frames = $frames }
    }
}
if (-not (Test-Path -LiteralPath (Join-Path $assets 'BrandSymbol.png') -PathType Leaf)) {
    throw 'The Settings About brand symbol is missing.'
}
Write-Host 'Brand artwork verified: 9 application frames and 72 status frames with alpha.'

if (!$PackageRoot) { return }

Add-Type -TypeDefinition @'
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Runtime.InteropServices;

public static class InputFlowIconResources {
    private static readonly IntPtr GroupIcon = new IntPtr(14);
    private delegate bool EnumResource(IntPtr module, IntPtr type, IntPtr name, IntPtr parameter);
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern IntPtr LoadLibraryEx(string path, IntPtr file, uint flags);
    [DllImport("kernel32.dll")]
    private static extern bool FreeLibrary(IntPtr module);
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern bool EnumResourceNames(IntPtr module, IntPtr type, EnumResource callback, IntPtr parameter);
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern IntPtr FindResource(IntPtr module, IntPtr name, IntPtr type);
    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern IntPtr LoadResource(IntPtr module, IntPtr resource);
    [DllImport("kernel32.dll")]
    private static extern IntPtr LockResource(IntPtr resource);
    [DllImport("kernel32.dll")]
    private static extern int SizeofResource(IntPtr module, IntPtr resource);

    public static Dictionary<int, byte[]> Read(string path) {
        IntPtr module = LoadLibraryEx(path, IntPtr.Zero, 0x22);
        if (module == IntPtr.Zero) throw new Win32Exception();
        try {
            var groups = new Dictionary<int, byte[]>();
            bool success = EnumResourceNames(module, GroupIcon, (m, type, name, unused) => {
                var resource = FindResource(m, name, type);
                var data = LockResource(LoadResource(m, resource));
                var bytes = new byte[SizeofResource(m, resource)];
                if (data == IntPtr.Zero || bytes.Length < 6) return false;
                Marshal.Copy(data, bytes, 0, bytes.Length);
                groups.Add((int)name, bytes);
                return true;
            }, IntPtr.Zero);
            if (!success) throw new Win32Exception();
            return groups;
        } finally { FreeLibrary(module); }
    }
}
'@

function Assert-IconGroup([byte[]]$Group, [object[]]$Frames, [string]$Label) {
    if ($null -eq $Group -or $Group.Length -ne (6 + 14 * $Frames.Count) -or
        [BitConverter]::ToUInt16($Group, 4) -ne $Frames.Count) {
        throw "Unexpected PE icon group: $Label"
    }
    for ($i = 0; $i -lt $Frames.Count; $i++) {
        $offset = 6 + 14 * $i
        $frame = $Frames[$i]
        if ($Group[$offset] -ne ($frame.Size % 256) -or
            $Group[$offset + 1] -ne ($frame.Size % 256) -or
            [BitConverter]::ToInt32($Group, $offset + 8) -ne $frame.Length) {
            throw "PE icon frame does not match the official export: $Label ($($frame.Size) px)"
        }
    }
}

$launcher = [InputFlowIconResources]::Read((Resolve-Path (Join-Path $PackageRoot 'InputFlow.exe')).Path)
$agent = [InputFlowIconResources]::Read((Resolve-Path (Join-Path $PackageRoot 'inputflow-agent.exe')).Path)
$settings = [InputFlowIconResources]::Read((Resolve-Path (Join-Path $PackageRoot 'InputFlow.Settings.exe')).Path)
Assert-IconGroup $launcher[101] $application 'Launcher'
Assert-IconGroup $agent[101] $application 'Agent'
if ($settings.Count -ne 1) { throw 'The Settings executable must contain one official application icon group.' }
$settingsGroup = @($settings.Values)[0]
Assert-IconGroup $settingsGroup $application 'Settings'
for ($i = 0; $i -lt $stateFrames.Count; $i++) {
    Assert-IconGroup $agent[(201 + $i)] $stateFrames[$i].Frames "Agent state $(201 + $i)"
}
Write-Host 'PE icon groups verified for Launcher, Agent, and Settings.'
