using System.Runtime.InteropServices;
using InputFlow.Protocol;
using InputFlow.Settings.Core;
using Microsoft.Windows.Globalization;

namespace InputFlow_Settings;

internal static class LocalizationSmoke
{
    private const string Switch = "--localization-smoke";
    private const string EnvironmentVariable = "INPUTFLOW_LOCALIZATION_SMOKE";

    public static string? GetRequestedEnvironmentLanguage()
    {
        string? language = Environment.GetEnvironmentVariable(EnvironmentVariable);
        return language is UiLanguagePreference.EnglishUnitedStates or UiLanguagePreference.ChineseSimplified
            ? language
            : null;
    }

    public static string? GetRequestedLanguage(IReadOnlyList<string> arguments)
    {
        int index = arguments.IndexOf(Switch);
        if (index < 0 || index + 1 >= arguments.Count)
        {
            return null;
        }

        string language = arguments[index + 1];
        return language is UiLanguagePreference.EnglishUnitedStates or UiLanguagePreference.ChineseSimplified
            ? language
            : null;
    }

    public static string? GetRequestedLanguage(string arguments)
    {
        string[] tokens = arguments.Split(
            [' ', '\t'],
            StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        return GetRequestedLanguage(tokens);
    }

    public static int? TryRun(IReadOnlyList<string> arguments)
    {
        if (!arguments.Contains(Switch, StringComparer.Ordinal))
        {
            return null;
        }

        string? language = GetRequestedLanguage(arguments);
        if (language is null)
        {
            return 2;
        }

        return Run(language);
    }

    public static int? TryRun(string launchArguments)
    {
        string[] arguments = launchArguments.Split(
            [' ', '\t'],
            StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (!arguments.Contains(Switch, StringComparer.Ordinal))
        {
            return null;
        }

        string? language = GetRequestedLanguage(arguments);
        if (language is null)
        {
            return 2;
        }

        ApplicationLanguages.PrimaryLanguageOverride = language;
        return Run(language);
    }

    public static int? TryRunEnvironment()
    {
        string? language = GetRequestedEnvironmentLanguage();
        return language is null ? null : Run(language);
    }

    private static int Run(string language)
    {
        try
        {
            var probe = new LocalizationProbe();
            var page = new MainPage();
            var managerWindow = new TouchpadManagerWindow(page);
            TouchpadManagerPage manager = managerWindow.Page;
            string expectedStatic = language == UiLanguagePreference.EnglishUnitedStates ? "Localization ready" : "本地化已就绪";
            string expectedRules = language == UiLanguagePreference.EnglishUnitedStates ? "Rules" : "快捷规则";
            string expectedDynamic = language == UiLanguagePreference.EnglishUnitedStates ? "Preview stopped." : "预览已停止。";
            string expectedAutomation = language == UiLanguagePreference.EnglishUnitedStates
                ? "Localization smoke button"
                : "本地化冒烟测试按钮";
            string expectedTouchpad = language == UiLanguagePreference.EnglishUnitedStates
                ? "Touchpad support (experimental)"
                : "触控板支持（实验性）";
            string expectedTouchClickOff = language == UiLanguagePreference.EnglishUnitedStates ? "Off" : "关";
            string expectedTouchClickRisk = language == UiLanguagePreference.EnglishUnitedStates
                ? "Unintended clicks" : "意外点击";
            string expectedPresentation = language == UiLanguagePreference.EnglishUnitedStates
                ? "Enable presentation pointer" : "启用演示激光笔";
            string version = ProtocolConstants.ProductVersion;
            Architecture architecture = RuntimeInformation.ProcessArchitecture;
            bool aboutMatches = language == UiLanguagePreference.EnglishUnitedStates
                ? page.LocalizationSmokeAbout("About InputFlow", $"Version {version} · {architecture}",
                    "MIT License", "Third-party notices", "Project homepage", "Report an issue")
                : page.LocalizationSmokeAbout("关于 InputFlow", $"版本 {version} · {architecture}",
                    "MIT 许可证", "第三方声明", "项目主页", "反馈问题");
            bool passed = AppResources.CurrentLanguageTag == language &&
                aboutMatches &&
                page.LocalizationSmokeRuleControl(language == UiLanguagePreference.EnglishUnitedStates
                    ? "Input Rules unavailable" : "输入规则暂不可用") &&
                string.Equals(probe.StaticText, expectedStatic, StringComparison.Ordinal) &&
                string.Equals(page.LocalizationSmokeRulesText, expectedRules, StringComparison.Ordinal) &&
                string.Equals(AppResources.Get("Preview_Stopped"), expectedDynamic, StringComparison.Ordinal) &&
                string.Equals(probe.AutomationName, expectedAutomation, StringComparison.Ordinal) &&
                string.Equals(page.LocalizationSmokeTouchpadName, expectedTouchpad, StringComparison.Ordinal) &&
                string.Equals(manager.LocalizationSmokeTouchClickOff, expectedTouchClickOff, StringComparison.Ordinal) &&
                manager.LocalizationSmokeTouchClickRisk.Contains("100", StringComparison.Ordinal) &&
                manager.LocalizationSmokeTouchClickRisk.Contains(expectedTouchClickRisk, StringComparison.Ordinal) &&
                string.Equals(manager.LocalizationSmokePresentationName, expectedPresentation, StringComparison.Ordinal) &&
                string.Equals(managerWindow.Title, language == UiLanguagePreference.EnglishUnitedStates
                    ? "InputFlow Touchpad Manager" : "InputFlow 触控板管理器", StringComparison.Ordinal) &&
                string.Equals(manager.LocalizationSmokeNavigationName,
                    language == UiLanguagePreference.EnglishUnitedStates ? "Touchpad Manager navigation" : "触控板管理器导航",
                    StringComparison.Ordinal);
            return passed && RoundTripLanguagePreferences() ? 0 : 1;
        }
        catch
        {
            return 1;
        }
    }

    private static bool RoundTripLanguagePreferences()
    {
        DirectoryInfo directory = Directory.CreateTempSubdirectory("InputFlow-language-smoke-");
        string path = Path.Combine(directory.FullName, "ui-preferences.json");
        try
        {
            var store = new UiLanguagePreferenceStore(path);
            string[] preferences =
            [
                UiLanguagePreference.ChineseSimplified,
                UiLanguagePreference.EnglishUnitedStates,
                UiLanguagePreference.System,
            ];
            foreach (string preference in preferences)
            {
                store.Save(preference);
                UiLanguagePreferenceLoadResult loaded = store.Load();
                if (loaded.UsedFallback || loaded.Language != preference)
                {
                    return false;
                }
            }
            return true;
        }
        finally
        {
            File.Delete(path);
            directory.Delete();
        }
    }

    private static int IndexOf(this IReadOnlyList<string> values, string value)
    {
        for (int index = 0; index < values.Count; index++)
        {
            if (string.Equals(values[index], value, StringComparison.Ordinal))
            {
                return index;
            }
        }

        return -1;
    }
}
