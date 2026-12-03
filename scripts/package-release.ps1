[CmdletBinding()]
param(
    [string]$OutputRoot = '',
    [switch]$SkipBuild,
    [switch]$SkipRestore,
    [switch]$RequireClean,
    [switch]$Force
)

$ErrorActionPreference = 'Stop'
if ($RequireClean -and $SkipBuild) {
    throw '-RequireClean requires the full build so the native binaries come from the checked commit.'
}
$repoRoot = [System.IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..'))
if ([string]::IsNullOrWhiteSpace($OutputRoot)) {
    $OutputRoot = Join-Path $repoRoot 'target\distribution'
}
$resolvedOutputRoot = [System.IO.Path]::GetFullPath($OutputRoot)
$workspacePrefix = $repoRoot.TrimEnd('\') + '\'
if (-not $resolvedOutputRoot.StartsWith($workspacePrefix, [StringComparison]::OrdinalIgnoreCase)) {
    throw 'OutputRoot must remain inside the repository workspace.'
}

$agentManifest = Join-Path $repoRoot 'apps\inputflow-agent\Cargo.toml'
$agentAppManifest = Join-Path $repoRoot 'apps\inputflow-agent\inputflow-agent.manifest'
$launcherAppManifest = Join-Path $repoRoot 'apps\inputflow-launcher\InputFlow.manifest'
$settingsProject = Join-Path $repoRoot 'apps\settings-winui\InputFlow.Settings\InputFlow.Settings.csproj'
$settingsAppManifest = Join-Path $repoRoot 'apps\settings-winui\InputFlow.Settings\app.manifest'
$settingsPackageManifest = Join-Path $repoRoot 'apps\settings-winui\InputFlow.Settings\Package.appxmanifest'
$protocolConstants = Join-Path $repoRoot 'apps\settings-winui\InputFlow.Protocol\ProtocolConstants.cs'
$projectLicense = Join-Path $repoRoot 'LICENSE'
$artworkLicense = Join-Path $repoRoot 'artworks\LICENSE.txt'
$brandPolicy = Join-Path $repoRoot 'docs\governance\BRAND_POLICY.md'
$thirdPartyNotices = Join-Path $repoRoot 'THIRD-PARTY-NOTICES.txt'
$englishUserGuide = Join-Path $repoRoot 'docs\guides\USER_GUIDE.en-US.md'
$chineseUserGuide = Join-Path $repoRoot 'docs\guides\USER_GUIDE.md'

foreach ($requiredInput in @(
    $agentManifest,
    $agentAppManifest,
    $launcherAppManifest,
    $settingsProject,
    $settingsAppManifest,
    $settingsPackageManifest,
    $protocolConstants,
    $projectLicense,
    $artworkLicense,
    $brandPolicy,
    $thirdPartyNotices,
    $englishUserGuide,
    $chineseUserGuide
)) {
    if (-not (Test-Path -LiteralPath $requiredInput -PathType Leaf)) {
        throw "Required release input is missing: $requiredInput"
    }
}

$agentVersionMatch = Select-String -LiteralPath $agentManifest -Pattern '^version\s*=\s*"([^"]+)"' | Select-Object -First 1
if ($null -eq $agentVersionMatch) { throw 'Unable to read the Agent version.' }
$agentVersion = $agentVersionMatch.Matches[0].Groups[1].Value
[xml]$settingsXml = Get-Content -LiteralPath $settingsProject -Raw
$settingsVersionNode = $settingsXml.SelectSingleNode('/Project/PropertyGroup/Version')
if ($null -eq $settingsVersionNode) { throw 'Unable to read the Settings version.' }
$settingsVersion = $settingsVersionNode.InnerText.Trim()
$windowsAppSdkNode = $settingsXml.SelectSingleNode('/Project/PropertyGroup/InputFlowWindowsAppSdkVersion')
if ($null -eq $windowsAppSdkNode) { throw 'Unable to read the Windows App SDK version.' }
$windowsAppSdkVersion = $windowsAppSdkNode.InnerText.Trim()
$buildToolsVersion = $settingsXml.SelectSingleNode('/Project/ItemGroup/PackageReference[@Include="Microsoft.Windows.SDK.BuildTools"]/@Version').Value
$targetFrameworkNode = $settingsXml.SelectSingleNode('/Project/PropertyGroup/TargetFramework')
$targetPlatformMinVersionNode = $settingsXml.SelectSingleNode('/Project/PropertyGroup/TargetPlatformMinVersion')
if ($null -eq $targetFrameworkNode -or $null -eq $targetPlatformMinVersionNode) {
    throw 'Unable to read the Settings target framework or minimum platform version.'
}
$targetFramework = $targetFrameworkNode.InnerText.Trim()
$targetPlatformMinVersion = $targetPlatformMinVersionNode.InnerText.Trim()
if ($agentVersion -ne $settingsVersion) {
    throw "Version mismatch: Agent=$agentVersion Settings=$settingsVersion"
}
$version = $agentVersion
if ($version -notmatch '^\d+\.\d+\.\d+$') {
    throw "Release version must be a three-component SemVer without a prefix: $version"
}
$numericVersion = "$version.0"
$copyright = 'Copyright (c) 2026 for-nobody'
$licenseLines = [System.IO.File]::ReadAllLines($projectLicense)
if ($licenseLines[0] -ne 'MIT License' -or $copyright -notin $licenseLines) {
    throw 'The project license and copyright must match the distribution metadata.'
}
$releaseNotes = Join-Path $repoRoot "docs\releases\V$version.md"
if (-not (Test-Path -LiteralPath $releaseNotes -PathType Leaf)) {
    throw "Versioned release notes are missing: $releaseNotes"
}

$protocolVersionMatch = Select-String -LiteralPath $protocolConstants -Pattern 'ProductVersion\s*=\s*"([^"]+)"' | Select-Object -First 1
if ($null -eq $protocolVersionMatch -or $protocolVersionMatch.Matches[0].Groups[1].Value -ne $version) {
    throw 'InputFlow.Protocol product version does not match the Agent and Settings version.'
}
foreach ($appManifest in @($agentAppManifest, $launcherAppManifest, $settingsAppManifest)) {
    [xml]$manifestXml = Get-Content -LiteralPath $appManifest -Raw
    if ($manifestXml.assembly.assemblyIdentity.version -ne $numericVersion) {
        throw "Application manifest version must be ${numericVersion}: $appManifest."
    }
}
$packageManifestVersionMatch = Select-String -LiteralPath $settingsPackageManifest -Pattern '^\s+Version="([^"]+)"\s*/>' | Select-Object -First 1
if ($null -eq $packageManifestVersionMatch -or $packageManifestVersionMatch.Matches[0].Groups[1].Value -ne $numericVersion) {
    throw "Settings Package.appxmanifest version must be $numericVersion."
}

$cargoMetadataJson = (& cargo metadata --format-version 1 --locked --filter-platform x86_64-pc-windows-msvc) | Out-String
if ($LASTEXITCODE -ne 0) { throw 'Unable to read locked Cargo metadata.' }
$cargoMetadata = $cargoMetadataJson | ConvertFrom-Json
$workspacePackages = @($cargoMetadata.packages | Where-Object { $cargoMetadata.workspace_members -contains $_.id })
$productPackages = @($workspacePackages | Where-Object { $_.name -in @('inputflow-agent', 'inputflow-launcher') })
if ($productPackages.Count -ne 2 -or @($productPackages | Where-Object { $_.version -ne $version }).Count -ne 0) {
    throw "The Agent and launcher must both have product version $version."
}

$commit = (& git -C $repoRoot rev-parse HEAD).Trim()
if ($LASTEXITCODE -ne 0) { throw 'Unable to read the Git commit.' }
$dirty = -not [string]::IsNullOrWhiteSpace((& git -C $repoRoot status --porcelain | Out-String))
if ($RequireClean -and $dirty) {
    throw 'The RC package requires a clean Git worktree.'
}

$packageName = "InputFlow-$version-win-x64"
$packageDirectory = Join-Path $resolvedOutputRoot $packageName
$zipPath = Join-Path $resolvedOutputRoot "$packageName.zip"
$checksumPath = Join-Path $resolvedOutputRoot 'SHA256SUMS.txt'
$stagingRoot = Join-Path $resolvedOutputRoot ('.staging-' + [guid]::NewGuid().ToString('N'))
$stagingPackage = Join-Path $stagingRoot $packageName

function Assert-SafeOutputTarget([string]$Path) {
    $full = [System.IO.Path]::GetFullPath($Path)
    $rootPrefix = $resolvedOutputRoot.TrimEnd('\') + '\'
    if (-not $full.StartsWith($rootPrefix, [StringComparison]::OrdinalIgnoreCase)) {
        throw "Refusing to modify a path outside OutputRoot: $full"
    }
}

function Remove-ExistingOutput([string]$Path) {
    if (-not (Test-Path -LiteralPath $Path)) { return }
    if (-not $Force) { throw "Output already exists; use -Force to replace it: $Path" }
    Assert-SafeOutputTarget $Path
    Remove-Item -LiteralPath $Path -Recurse -Force
}

function Invoke-Checked([string]$Label, [scriptblock]$Command) {
    & $Command
    if ($LASTEXITCODE -ne 0) { throw "$Label failed with exit code $LASTEXITCODE." }
}

function Invoke-BoundedProcess([string]$Label, [string]$Executable, [string]$Arguments = '') {
    Write-Host "==> $Label"
    $start = [System.Diagnostics.ProcessStartInfo]::new($Executable, $Arguments)
    $start.WorkingDirectory = $stagingPackage
    $start.UseShellExecute = $false
    $start.CreateNoWindow = $true
    $start.RedirectStandardError = $true
    $process = [System.Diagnostics.Process]::Start($start)
    try {
        $stderr = $process.StandardError.ReadToEndAsync()
        if (-not $process.WaitForExit(30000)) {
            $process.Kill()
            throw "$Label timed out."
        }
        if ($process.ExitCode -ne 0) {
            $detail = if ($stderr.Wait(1000)) { $stderr.Result.Trim() } else { '' }
            throw ("$Label failed with exit code $($process.ExitCode).`n$detail").Trim()
        }
    }
    finally { $process.Dispose() }
}

function Get-PeMachine([string]$Path) {
    $stream = [System.IO.File]::OpenRead($Path)
    try {
        $reader = [System.IO.BinaryReader]::new($stream)
        if ($reader.ReadUInt16() -ne 0x5A4D) { throw "Not a PE file: $Path" }
        $stream.Position = 0x3C
        $peOffset = $reader.ReadUInt32()
        $stream.Position = $peOffset
        if ($reader.ReadUInt32() -ne 0x00004550) { throw "Invalid PE signature: $Path" }
        return $reader.ReadUInt16()
    }
    finally { $stream.Dispose() }
}

function Copy-LegalFiles([string]$SourceDirectory, [string]$DestinationDirectory) {
    $legalFiles = @(Get-ChildItem -LiteralPath $SourceDirectory -File -ErrorAction Stop | Where-Object {
        $_.Name -match '^(LICENSE|LICENCE|UNLICENSE|COPYRIGHT|NOTICE|THIRDPARTYNOTICES|THIRD-PARTY-NOTICES)([-.].*)?$'
    })
    if ($legalFiles.Count -eq 0) { return $false }
    New-Item -ItemType Directory -Path $DestinationDirectory -Force | Out-Null
    foreach ($legalFile in $legalFiles) {
        Copy-Item -LiteralPath $legalFile.FullName -Destination (Join-Path $DestinationDirectory $legalFile.Name)
    }
    return $true
}

function Get-PublishedDependencies([string]$Path) {
    $deps = Get-Content -LiteralPath $Path -Raw | ConvertFrom-Json
    $target = $deps.targets.PSObject.Properties[$deps.runtimeTarget.name]
    if ($null -eq $target -or $target.Name -notlike '*/win-x64') {
        throw 'The published Settings dependency manifest has no active win-x64 target.'
    }
    return $target.Value.PSObject.Properties
}

function Find-EmbeddedPrivatePaths([string]$Root, [string[]]$PrivateRoots) {
    $needles = @($PrivateRoots |
        Where-Object { -not [string]::IsNullOrWhiteSpace($_) } |
        ForEach-Object { $_.TrimEnd('\', '/') } |
        Select-Object -Unique)
    $matches = @()
    foreach ($file in Get-ChildItem -LiteralPath $Root -File -Recurse) {
        $bytes = [System.IO.File]::ReadAllBytes($file.FullName)
        $utf8Text = [System.Text.Encoding]::UTF8.GetString($bytes)
        $utf16Text = [System.Text.Encoding]::Unicode.GetString($bytes)
        foreach ($needle in $needles) {
            $variants = @($needle, ($needle -replace '\\', '/')) | Select-Object -Unique
            foreach ($variant in $variants) {
                if ($utf8Text.IndexOf($variant, [StringComparison]::OrdinalIgnoreCase) -ge 0 -or
                    $utf16Text.IndexOf($variant, [StringComparison]::OrdinalIgnoreCase) -ge 0) {
                    $matches += $file.FullName
                    break
                }
            }
            if ($matches.Count -ne 0 -and $matches[-1] -eq $file.FullName) { break }
        }
    }
    return @($matches | Select-Object -Unique)
}

New-Item -ItemType Directory -Path $resolvedOutputRoot -Force | Out-Null
Remove-ExistingOutput $packageDirectory
Remove-ExistingOutput $zipPath
Remove-ExistingOutput $checksumPath

try {
    New-Item -ItemType Directory -Path $stagingPackage -Force | Out-Null

    if (-not $SkipBuild) {
        $buildArgs = @('-NoProfile', '-ExecutionPolicy', 'Bypass', '-File', (Join-Path $repoRoot 'scripts\build-windows.ps1'))
        if ($SkipRestore) { $buildArgs += '-SkipRestore' }
        Invoke-Checked 'Complete Windows build' { & powershell.exe @buildArgs }
    }

    $publishArgs = @(
        'publish', $settingsProject,
        '-c', 'Release',
        '-r', 'win-x64',
        '-p:PublishProfile=win-x64',
        '-p:InputFlowPortable=true',
        '-p:DebugSymbols=false',
        '-p:DebugType=None',
        ('-p:PublishDir=' + ($stagingPackage.TrimEnd('\') + '\'))
    )
    if ($SkipRestore) { $publishArgs += '--no-restore' }
    Invoke-Checked 'Settings framework-dependent publish' { & dotnet @publishArgs }

    foreach ($binary in @(
        @{ source = 'inputflow-agent.exe'; destination = 'inputflow-agent.exe' },
        @{ source = 'inputflow-launcher.exe'; destination = 'InputFlow.exe' }
    )) {
        $path = Join-Path $repoRoot "target\release\$($binary.source)"
        if (-not (Test-Path -LiteralPath $path -PathType Leaf)) { throw "Release executable is missing: $path" }
        Copy-Item -LiteralPath $path -Destination (Join-Path $stagingPackage $binary.destination)
    }

    # Project-reference PDBs can still appear even with DebugSymbols=false.
    Get-ChildItem -LiteralPath $stagingPackage -Filter '*.pdb' -File -Recurse |
        ForEach-Object { Remove-Item -LiteralPath $_.FullName -Force }
    $startupFiles = @(Get-ChildItem -LiteralPath $stagingPackage -File -Recurse |
        ForEach-Object { $_.FullName.Substring($stagingPackage.Length + 1).Replace('\', '/') } | Sort-Object)

    foreach ($name in @(
        'Manage-InputFlow-Autostart.ps1',
        'Enable-InputFlow-Autostart.cmd',
        'Disable-InputFlow-Autostart.cmd',
        'Get-InputFlow-Autostart-Status.cmd'
    )) {
        Copy-Item -LiteralPath (Join-Path $repoRoot "scripts\distribution\$name") -Destination $stagingPackage
    }
    $utf8 = [System.Text.UTF8Encoding]::new($false)
    $documents = [ordered]@{
        'README.md' = $englishUserGuide
        'README.zh-CN.md' = $chineseUserGuide
        'RELEASE_NOTES.md' = $releaseNotes
    }
    foreach ($document in $documents.GetEnumerator()) {
        $content = [System.IO.File]::ReadAllText($document.Value)
        $content = [regex]::Replace($content, '\((?:\.\./guides/)?USER_GUIDE\.md\)', '(README.zh-CN.md)')
        $content = [regex]::Replace($content, '\((?:\.\./guides/)?USER_GUIDE\.en-US\.md\)', '(README.md)')
        $content = $content.Replace('(../governance/BRAND_POLICY.md)', '(BRAND_POLICY.md)')
        [System.IO.File]::WriteAllText((Join-Path $stagingPackage $document.Key), $content, $utf8)
    }
    Copy-Item -LiteralPath $projectLicense -Destination (Join-Path $stagingPackage 'LICENSE.txt')
    Copy-Item -LiteralPath $artworkLicense -Destination (Join-Path $stagingPackage 'ARTWORKS-LICENSE.txt')
    Copy-Item -LiteralPath $brandPolicy -Destination (Join-Path $stagingPackage 'BRAND_POLICY.md')
    Copy-Item -LiteralPath $thirdPartyNotices -Destination (Join-Path $stagingPackage 'THIRD-PARTY-NOTICES.txt')

    $licensesRoot = Join-Path $stagingPackage 'Licenses'
    $rustReleaseTree = & cargo tree --locked --target x86_64-pc-windows-msvc -e normal,build --prefix none -p inputflow-agent -p inputflow-launcher
    if ($LASTEXITCODE -ne 0) { throw 'Unable to read the targeted native release dependency graph.' }
    $rustReleaseIds = @($rustReleaseTree | ForEach-Object {
        if ($_ -match '^(\S+) v(\S+)') { "$($Matches[1])/$($Matches[2])" }
    })
    foreach ($package in @($cargoMetadata.packages | Where-Object {
        $null -ne $_.source -and "$($_.name)/$($_.version)" -in $rustReleaseIds
    })) {
        $packageSource = Split-Path -Parent $package.manifest_path
        $packageDirectoryName = ("$($package.name)-$($package.version)" -replace '[^A-Za-z0-9._-]', '_')
        $packageLicenseDirectory = Join-Path (Join-Path $licensesRoot 'Rust') $packageDirectoryName
        if (-not (Copy-LegalFiles $packageSource $packageLicenseDirectory)) {
            throw "Locked Rust dependency has no local legal file: $($package.name) $($package.version)"
        }
    }

    $dotnetCommand = Get-Command dotnet -ErrorAction Stop
    $dotnetRoot = Split-Path -Parent $dotnetCommand.Source
    $netHostVersion = (Get-Item -LiteralPath (Join-Path $stagingPackage 'nethost.dll')).VersionInfo
    $netHostVersionMatch = [regex]::Match($netHostVersion.ProductVersion, '^\d+\.\d+\.\d+')
    if (-not $netHostVersionMatch.Success) { throw 'Cannot identify the published .NET host version.' }
    if (-not (Copy-LegalFiles $dotnetRoot (Join-Path $licensesRoot "DotNet/Host-$($netHostVersionMatch.Value)"))) {
        throw "The .NET installation has no redistributable legal files: $dotnetRoot"
    }

    $assetsPath = Join-Path (Split-Path -Parent $settingsProject) 'obj\portable\project.assets.json'
    if (-not (Test-Path -LiteralPath $assetsPath -PathType Leaf)) {
        throw "NuGet assets are missing after publish: $assetsPath"
    }
    $assets = Get-Content -LiteralPath $assetsPath -Raw | ConvertFrom-Json
    $packageFolders = @($assets.packageFolders.PSObject.Properties.Name)
    $publishedDependencies = @(Get-PublishedDependencies (Join-Path $stagingPackage 'InputFlow.Settings.deps.json'))
    $publishedNuGetIds = @($publishedDependencies | Where-Object {
        $_.Value.runtime -or $_.Value.native -or $_.Value.runtimeTargets
    } | Select-Object -ExpandProperty Name)
    $windowsAppSdkRuntimeSource = $null
    $buildToolsSource = $null
    foreach ($library in $assets.libraries.PSObject.Properties) {
        if ($library.Value.type -ne 'package') { continue }
        $packageSource = $packageFolders |
            ForEach-Object { Join-Path $_ ($library.Value.path -replace '/', '\') } |
            Where-Object { Test-Path -LiteralPath $_ -PathType Container } |
            Select-Object -First 1
        if (-not $packageSource) { throw "Restored NuGet package directory is missing: $($library.Name)" }
        $packageDirectoryName = ($library.Name -replace '/', '-' -replace '[^A-Za-z0-9._-]', '_')
        $packageLicenseDirectory = Join-Path (Join-Path $licensesRoot 'NuGet') $packageDirectoryName
        # Keep the SDK umbrella terms and notices alongside those of the packages
        # that contribute binary files. The Runtime package supplies bootstrap metadata.
        if (($library.Name -in $publishedNuGetIds -or $library.Name -like 'Microsoft.WindowsAppSDK.Base/*' -or
            $library.Name -eq "Microsoft.WindowsAppSDK.Runtime/$windowsAppSdkVersion") -and
            -not (Copy-LegalFiles $packageSource $packageLicenseDirectory)) {
            throw "No upstream legal files were found for $($library.Name)."
        }
        if ($library.Name -eq "Microsoft.WindowsAppSDK.Runtime/$windowsAppSdkVersion") {
            $windowsAppSdkRuntimeSource = $packageSource
        }
        if ($library.Name -eq "Microsoft.Windows.SDK.BuildTools/$buildToolsVersion") {
            $buildToolsSource = $packageSource
        }
    }
    if (-not $windowsAppSdkRuntimeSource -or -not $buildToolsSource) {
        throw 'The pinned Windows App SDK Runtime legal files or Windows SDK BuildTools were not found.'
    }
    $sdkProjection = @($publishedDependencies | Where-Object Name -like 'runtimepack.Microsoft.Windows.SDK.NET.Ref/*')
    if ($sdkProjection.Count -ne 1) { throw 'The published Windows SDK projection pack could not be identified.' }
    $sdkProjectionVersion = ($sdkProjection[0].Name -split '/')[1]
    $sdkProjectionSource = $packageFolders |
        ForEach-Object { Join-Path $_ "microsoft.windows.sdk.net.ref/$sdkProjectionVersion" } |
        Where-Object { Test-Path -LiteralPath $_ -PathType Container } |
        Select-Object -First 1
    if (-not $sdkProjectionSource) { throw 'The restored Windows SDK projection pack was not found.' }
    $sdkProjectionLegal = Join-Path $licensesRoot "NuGet/Microsoft.Windows.SDK.NET.Ref-$sdkProjectionVersion"
    New-Item -ItemType Directory -Path $sdkProjectionLegal -Force | Out-Null
    [xml]$projectionMetadata = Get-Content -LiteralPath (Join-Path $sdkProjectionSource 'microsoft.windows.sdk.net.ref.nuspec') -Raw
    $projectionLicenseUrl = $projectionMetadata.package.metadata.licenseUrl
    if (-not $projectionLicenseUrl) { throw 'The Windows SDK projection package has no upstream license URL.' }
    [System.IO.File]::WriteAllLines((Join-Path $sdkProjectionLegal 'SOURCE.txt'), @(
        "Microsoft.Windows.SDK.NET.Ref $sdkProjectionVersion",
        "https://www.nuget.org/packages/Microsoft.Windows.SDK.NET.Ref/$sdkProjectionVersion",
        "Package license: $projectionLicenseUrl",
        'C#/WinRT runtime source and MIT license: https://github.com/microsoft/CsWinRT/blob/master/LICENSE'
    ), $utf8)
    # The targeting pack links the SDK terms instead of shipping a copy.
    # Preserve the locally installed, matching Windows SDK terms when available.
    $sdkVersion = $targetFramework -replace '^.*-windows', ''
    $sdkLegal = Join-Path ${env:ProgramFiles(x86)} "Windows Kits/10/Licenses/$sdkVersion"
    foreach ($file in @('sdk_license.rtf', 'sdk_third_party_notices.rtf')) {
        $source = Join-Path $sdkLegal $file
        if (Test-Path -LiteralPath $source -PathType Leaf) {
            Copy-Item -LiteralPath $source -Destination $sdkProjectionLegal
        }
    }
    $versionHeader = Get-Content -LiteralPath (Join-Path $windowsAppSdkRuntimeSource 'include\WindowsAppSDK-VersionInfo.h') -Raw
    $releaseMajorMinor = [regex]::Match($versionHeader, '(?m)^#define WINDOWSAPPSDK_RELEASE_MAJORMINOR\s+0x([0-9A-Fa-f]+)')
    $versionTag = [regex]::Match($versionHeader, '(?m)^#define WINDOWSAPPSDK_RELEASE_VERSION_TAG_W\s+L"([^"]*)"')
    $minimumRuntimeVersion = [regex]::Match($versionHeader, '(?m)^#define WINDOWSAPPSDK_RUNTIME_VERSION_UINT64\s+0x([0-9A-Fa-f]+)')
    if (-not ($releaseMajorMinor.Success -and $versionTag.Success -and $minimumRuntimeVersion.Success)) {
        throw 'The Windows App SDK Bootstrap arguments could not be read from the restored version header.'
    }

    $required = @(
        'InputFlow.exe',
        'inputflow-agent.exe',
        'InputFlow.Settings.exe',
        'InputFlow.Settings.dll',
        'InputFlow.Protocol.dll',
        'InputFlow.Settings.Core.dll',
        'InputFlow.Settings.deps.json',
        'InputFlow.Settings.pri',
        'InputFlow.Settings.runtimeconfig.json',
        'Assets/AppIcon.ico',
        'Assets/BrandSymbol.png',
        'README.md',
        'README.zh-CN.md',
        'RELEASE_NOTES.md',
        'LICENSE.txt',
        'ARTWORKS-LICENSE.txt',
        'BRAND_POLICY.md',
        'THIRD-PARTY-NOTICES.txt',
        'Manage-InputFlow-Autostart.ps1',
        'Enable-InputFlow-Autostart.cmd',
        'Disable-InputFlow-Autostart.cmd',
        'Get-InputFlow-Autostart-Status.cmd',
        'nethost.dll',
        'Microsoft.WindowsAppRuntime.Bootstrap.dll',
        'Microsoft.WindowsAppRuntime.Bootstrap.Net.dll'
    )
    foreach ($dependency in $publishedDependencies) {
        foreach ($asset in @($dependency.Value.runtime.PSObject.Properties) + @($dependency.Value.native.PSObject.Properties)) {
            if ($null -ne $asset) { $required += [System.IO.Path]::GetFileName($asset.Name) }
        }
    }
    foreach ($name in $required) {
        if (-not (Test-Path -LiteralPath (Join-Path $stagingPackage $name) -PathType Leaf)) {
            throw "Required package file is missing: $name"
        }
    }
    Invoke-Checked 'Package artwork and PE icon audit' {
        & powershell.exe -NoProfile -ExecutionPolicy Bypass -File (Join-Path $PSScriptRoot 'test-artworks.ps1') -PackageRoot $stagingPackage
    }
    $nativeFiles = @(
        'InputFlow.exe', 'inputflow-agent.exe', 'InputFlow.Settings.exe', 'nethost.dll',
        'Microsoft.WindowsAppRuntime.Bootstrap.dll', 'WebView2Loader.dll'
    )
    foreach ($name in $nativeFiles) {
        $path = Join-Path $stagingPackage $name
        if ((Test-Path -LiteralPath $path -PathType Leaf) -and (Get-PeMachine $path) -ne 0x8664) {
            throw "Native executable or library must be PE x64: $name"
        }
    }
    $runtimeConfig = Get-Content -LiteralPath (Join-Path $stagingPackage 'InputFlow.Settings.runtimeconfig.json') -Raw | ConvertFrom-Json
    $desktop = @($runtimeConfig.runtimeOptions.frameworks | Where-Object Name -eq 'Microsoft.WindowsDesktop.App')
    if ($desktop.Count -ne 1 -or $desktop[0].version -notmatch '^10\.' -or $runtimeConfig.runtimeOptions.includedFrameworks) {
        throw 'Settings must publish with an external .NET 10 Desktop Runtime framework reference.'
    }
    $priTool = Get-ChildItem -LiteralPath (Join-Path $buildToolsSource 'bin') -Filter makepri.exe -File -Recurse |
        Where-Object { $_.Directory.Name -eq 'x64' } | Select-Object -First 1
    if (-not $priTool) { throw 'The x64 Windows SDK PRI inspection tool was not found.' }
    $priDump = Join-Path $stagingRoot 'settings-pri.xml'
    Invoke-Checked 'Settings PRI inspection' {
        & $priTool.FullName dump /if (Join-Path $stagingPackage 'InputFlow.Settings.pri') /of $priDump /o | Out-Null
    }
    $pri = [System.Xml.XmlDocument]::new()
    $pri.Load($priDump)
    foreach ($xbf in @('App.xbf', 'MainWindow.xbf', 'MainPage.xbf', 'LocalizationProbe.xbf', 'TouchpadManagerPage.xbf', 'KeyPicker.xbf')) {
        if (-not $pri.SelectSingleNode("//NamedResource[@name='$xbf']/Candidate[@type='EmbeddedData']")) {
            throw "Compiled XAML resource is missing from the Settings PRI: $xbf"
        }
    }
    foreach ($asset in $pri.SelectNodes("//ResourceMapSubtree[@name='Files']//Candidate[@type='Path']/Value")) {
        if (-not (Test-Path -LiteralPath (Join-Path $stagingPackage $asset.InnerText) -PathType Leaf)) {
            throw "File referenced by the Settings PRI is missing: $($asset.InnerText)"
        }
    }
    $languageQualifiers = $pri.SelectSingleNode('/PriInfo/ResourceMap/Qualifiers/Language')
    if (-not $languageQualifiers -or ($languageQualifiers.InnerText -split ',') -notcontains 'en-US' -or
        ($languageQualifiers.InnerText -split ',') -notcontains 'zh-CN') {
        throw 'The Settings PRI must contain both en-US and zh-CN resources.'
    }
    foreach ($binary in @('InputFlow.exe', 'inputflow-agent.exe', 'InputFlow.Settings.exe', 'InputFlow.Settings.dll')) {
        $binaryVersion = (Get-Item -LiteralPath (Join-Path $stagingPackage $binary)).VersionInfo
        if ($binaryVersion.FileVersion -ne $numericVersion -or
            ($binaryVersion.ProductVersion -split '\+', 2)[0] -ne $version -or
            $binaryVersion.LegalCopyright -ne $copyright) {
            throw "Published version or copyright does not match the product metadata: $binary."
        }
    }
    $forbidden = @(Get-ChildItem -LiteralPath $stagingPackage -File -Recurse | Where-Object {
        $_.Extension -in @('.pdb', '.msi', '.msix', '.msixbundle', '.appx', '.appxbundle', '.svg') -or
        $_.Name -in @(
            'config.json', 'ui-preferences.json', 'agent.log', 'dotnet.exe', 'hostfxr.dll', 'hostpolicy.dll',
            'coreclr.dll', 'clrjit.dll', 'System.Private.CoreLib.dll', 'PresentationFramework.dll',
            'Microsoft.WindowsAppRuntime.dll', 'Microsoft.UI.Xaml.dll', 'Microsoft.UI.Xaml.Controls.dll',
            'MRM.dll', 'resources.pri', 'onnxruntime.dll', 'DirectML.dll'
        ) -or $_.Name -match '^(vc_redist|vcredist|windowsappruntimeinstall|windowsdesktop-runtime|dotnet-runtime|dotnet-sdk).*\.exe$' -or
        $_.Name -match '^(vcruntime|msvcp|concrt|vccorlib|ucrtbase|api-ms-win-crt-).*\.dll$'
    })
    if ($forbidden.Count -ne 0) {
        throw "Forbidden runtime, installer, private or debug files entered the package: $($forbidden.FullName -join ', ')"
    }
    $embeddedPrivatePaths = @(Find-EmbeddedPrivatePaths $stagingPackage @($repoRoot, $env:USERPROFILE))
    if ($embeddedPrivatePaths.Count -ne 0) {
        throw "Builder-private absolute paths entered the package: $($embeddedPrivatePaths -join ', ')"
    }

    $dirty = -not [string]::IsNullOrWhiteSpace((& git -C $repoRoot status --porcelain | Out-String))
    if ($RequireClean -and ($dirty -or (& git -C $repoRoot rev-parse HEAD).Trim() -ne $commit)) {
        throw 'The clean source snapshot changed while the RC package was being built.'
    }
    $fileCountBeforeManifest = @(Get-ChildItem -LiteralPath $stagingPackage -File -Recurse).Count
    $manifest = [ordered]@{
        package = $packageName
        version = $version
        architecture = 'x64'
        git_commit = $commit
        worktree_dirty = $dirty
        created_at = [DateTimeOffset]::Now.ToString('o')
        release_tag = "v$version"
        release_channel = 'release'
        project_license = 'MIT'
        project_license_file = 'LICENSE.txt'
        brand_policy_file = 'BRAND_POLICY.md'
        artwork_license_file = 'ARTWORKS-LICENSE.txt'
        project_copyright = $copyright
        legal_notices = 'THIRD-PARTY-NOTICES.txt and Licenses/'
        deployment = 'unpackaged-portable-directory'
        entry_point = 'InputFlow.exe'
        agent_entry_point = 'inputflow-agent.exe'
        settings_entry_point = 'InputFlow.Settings.exe'
        startup_files = $startupFiles
        dotnet_self_contained = $false
        windows_app_sdk_self_contained = $false
        windows_app_sdk_version = $windowsAppSdkVersion
        windows_app_bootstrap = [ordered]@{
            release_major_minor = [Convert]::ToUInt32($releaseMajorMinor.Groups[1].Value, 16)
            version_tag = $versionTag.Groups[1].Value
            minimum_version = [Convert]::ToUInt64($minimumRuntimeVersion.Groups[1].Value, 16)
        }
        external_runtime_requirements = [ordered]@{
            dotnet_desktop_x64 = $desktop[0].version + ' (see InputFlow.Settings.runtimeconfig.json for roll-forward)'
            windows_app_x64 = "$windowsAppSdkVersion-compatible (Windows App SDK Bootstrap resolution)"
            visual_cpp_x64 = 'Microsoft Visual C++ Redistributable (VCRUNTIME140.dll)'
        }
        target_framework = $targetFramework
        target_platform_min_version = $targetPlatformMinVersion
        publish_trimmed = $false
        publish_single_file = $false
        build_paths_redacted = $true
        file_count_before_manifest = $fileCountBeforeManifest
    }
    [System.IO.File]::WriteAllText(
        (Join-Path $stagingPackage 'package-manifest.json'),
        ($manifest | ConvertTo-Json -Depth 5),
        [System.Text.UTF8Encoding]::new($false))

    Invoke-BoundedProcess 'Portable launcher dependency preflight' (Join-Path $stagingPackage 'InputFlow.exe') '--check-only'
    $previousSmokeLanguage = $env:INPUTFLOW_LOCALIZATION_SMOKE
    $previousDotnetGui = $env:DOTNET_DISABLE_GUI_ERRORS
    $previousBootstrapGui = $env:MICROSOFT_WINDOWSAPPRUNTIME_BOOTSTRAP_INITIALIZE_SHOWUI
    try {
        $env:DOTNET_DISABLE_GUI_ERRORS = '1'
        $env:MICROSOFT_WINDOWSAPPRUNTIME_BOOTSTRAP_INITIALIZE_SHOWUI = $null
        foreach ($language in @('en-US', 'zh-CN')) {
            $env:INPUTFLOW_LOCALIZATION_SMOKE = $language
            Invoke-BoundedProcess "Published Settings $language localization smoke" (Join-Path $stagingPackage 'InputFlow.Settings.exe')
        }
    }
    finally {
        $env:INPUTFLOW_LOCALIZATION_SMOKE = $previousSmokeLanguage
        $env:DOTNET_DISABLE_GUI_ERRORS = $previousDotnetGui
        $env:MICROSOFT_WINDOWSAPPRUNTIME_BOOTSTRAP_INITIALIZE_SHOWUI = $previousBootstrapGui
    }

    Move-Item -LiteralPath $stagingPackage -Destination $packageDirectory
    Add-Type -AssemblyName System.IO.Compression, System.IO.Compression.FileSystem
    $archive = [System.IO.Compression.ZipFile]::Open($zipPath, [System.IO.Compression.ZipArchiveMode]::Create)
    try {
        foreach ($file in Get-ChildItem -LiteralPath $packageDirectory -File -Recurse) {
            $entry = $file.FullName.Substring($packageDirectory.Length + 1).Replace('\', '/')
            [void][System.IO.Compression.ZipFileExtensions]::CreateEntryFromFile(
                $archive, $file.FullName, $entry, [System.IO.Compression.CompressionLevel]::Optimal)
        }
    }
    finally { $archive.Dispose() }
    $zipHash = (Get-FileHash -LiteralPath $zipPath -Algorithm SHA256).Hash
    $checksumLine = "$zipHash  $([System.IO.Path]::GetFileName($zipPath))`r`n"
    [System.IO.File]::WriteAllText($checksumPath, $checksumLine, [System.Text.UTF8Encoding]::new($false))

    [ordered]@{
        package_directory = $packageDirectory
        zip_path = $zipPath
        checksum_path = $checksumPath
        zip_sha256 = $zipHash
        package_bytes = (Get-ChildItem -LiteralPath $packageDirectory -File -Recurse | Measure-Object Length -Sum).Sum
        zip_bytes = (Get-Item -LiteralPath $zipPath).Length
    } | ConvertTo-Json
}
finally {
    if (Test-Path -LiteralPath $stagingRoot) {
        Assert-SafeOutputTarget $stagingRoot
        Remove-Item -LiteralPath $stagingRoot -Recurse -Force
    }
}
