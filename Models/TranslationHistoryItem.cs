namespace YMH219.Translator.Models;

public sealed class TranslationHistoryItem(
    DateTimeOffset createdAt,
    LanguageOption source,
    LanguageOption target,
    string sourceText,
    string translatedText)
{
    public DateTimeOffset CreatedAt { get; } = createdAt;
    public LanguageOption Source { get; } = source;
    public LanguageOption Target { get; } = target;
    public string SourceText { get; } = sourceText;
    public string TranslatedText { get; } = translatedText;
    public string Preview => $"{Source.Name} → {Target.Name}  ·  {SourceText}";
}
