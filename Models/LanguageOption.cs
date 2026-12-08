namespace YMH219.Translator.Models;

public sealed record LanguageOption(string Name, string Code)
{
    public override string ToString() => Name;
}

public static class LanguageCatalog
{
    public static IReadOnlyList<LanguageOption> All { get; } =
    [
        new("Türkçe", "tr"),
        new("English", "en"),
        new("Deutsch", "de"),
        new("Français", "fr"),
        new("Español", "es"),
        new("Italiano", "it"),
        new("العربية", "ar"),
        new("Nederlands", "nl"),
        new("Português", "pt"),
        new("Русский", "ru"),
        new("日本語", "ja"),
        new("中文", "zh-CN")
    ];
}
