using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;

namespace YMH219.Translator.Services;

public sealed class TranslationService
{
    public const int MaximumInputBytes = 500;
    private static readonly HttpClient Client = CreateClient();
    private const string Endpoint = "https://api.mymemory.translated.net/get";

    public async Task<string> TranslateAsync(string text, string sourceCode, string targetCode, CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(text);
        ArgumentException.ThrowIfNullOrWhiteSpace(sourceCode);
        ArgumentException.ThrowIfNullOrWhiteSpace(targetCode);
        var trimmedText = text.Trim();
        if (trimmedText.Contains('\n') || trimmedText.Contains('\r'))
            throw new TranslationServiceException("Lütfen tek paragraf gönderin.");
        if (Encoding.UTF8.GetByteCount(trimmedText) > MaximumInputBytes)
            throw new TranslationServiceException("Metin MyMemory'nin 500 UTF-8 bayt sınırını aşıyor.");
        if (sourceCode.Equals(targetCode, StringComparison.OrdinalIgnoreCase))
            throw new TranslationServiceException("Kaynak ve hedef diller farklı olmalıdır.");

        var query = $"q={Uri.EscapeDataString(trimmedText)}&langpair={Uri.EscapeDataString($"{sourceCode}|{targetCode}")}";
        using var request = new HttpRequestMessage(HttpMethod.Get, $"{Endpoint}?{query}");
        string payload;
        try
        {
            using var response = await Client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, cancellationToken).ConfigureAwait(false);
            payload = await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);
            if (!response.IsSuccessStatusCode)
                throw MapHttpError((int)response.StatusCode);
        }
        catch (HttpRequestException)
        {
            throw new TranslationServiceException("MyMemory API'ye ulaşılamadı. İnternet bağlantınızı kontrol edip yeniden deneyin.");
        }
        catch (TaskCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            throw new TranslationServiceException("Çeviri servisi zamanında yanıt vermedi. Biraz sonra tekrar deneyin.");
        }

        try
        {
            using var document = JsonDocument.Parse(payload);
            var root = document.RootElement;
            var responseCode = GetInt(root, "responseStatus");
            var details = GetString(root, "responseDetails");
            if (responseCode != 200)
                throw MapApiError(responseCode, details);
            if (!root.TryGetProperty("responseData", out var responseData)
                || !responseData.TryGetProperty("translatedText", out var translatedNode))
                throw new TranslationServiceException("Servis anlaşılır bir çeviri döndürmedi. Metni kısaltıp tekrar deneyin.");

            var translatedText = WebUtility.HtmlDecode(translatedNode.GetString() ?? string.Empty).Trim();
            if (translatedText.Length == 0)
                throw new TranslationServiceException("Bu dil çifti için çeviri bulunamadı. Dilleri veya metni kontrol edin.");
            return translatedText;
        }
        catch (JsonException)
        {
            throw new TranslationServiceException("Çeviri servisi beklenmeyen bir yanıt verdi. Biraz sonra tekrar deneyin.");
        }
    }

    private static HttpClient CreateClient()
    {
        var client = new HttpClient { Timeout = TimeSpan.FromSeconds(30) };
        client.DefaultRequestHeaders.UserAgent.Add(new ProductInfoHeaderValue("YMH219-Translator", "1.0"));
        client.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
        return client;
    }

    private static int GetInt(JsonElement element, string propertyName)
    {
        if (!element.TryGetProperty(propertyName, out var value))
            return 0;
        return value.ValueKind == JsonValueKind.Number && value.TryGetInt32(out var numeric)
            ? numeric
            : int.TryParse(value.ToString(), out var parsed) ? parsed : 0;
    }

    private static string GetString(JsonElement element, string propertyName) =>
        element.TryGetProperty(propertyName, out var value) && value.ValueKind == JsonValueKind.String
            ? value.GetString() ?? string.Empty
            : string.Empty;

    private static TranslationServiceException MapHttpError(int statusCode) => statusCode switch
    {
        429 => new TranslationServiceException("Servis kısa sürede çok fazla istek aldı. Biraz bekleyip tekrar deneyin."),
        401 or 403 => new TranslationServiceException("MyMemory isteği reddetti veya günlük ücretsiz kullanım sınırına ulaşıldı."),
        >= 500 => new TranslationServiceException("MyMemory servisi geçici olarak yanıt veremiyor. Biraz sonra tekrar deneyin."),
        _ => new TranslationServiceException($"Çeviri isteği tamamlanamadı (HTTP {statusCode}). Tekrar deneyin.")
    };

    private static TranslationServiceException MapApiError(int responseCode, string details)
    {
        var normalized = details.ToLowerInvariant();
        if (normalized.Contains("free translation") || normalized.Contains("quota") || normalized.Contains("daily"))
            return new TranslationServiceException("MyMemory anonim günlük kullanım sınırına ulaşıldı. Daha sonra tekrar deneyin.");
        if (responseCode is 401 or 403)
            return new TranslationServiceException("MyMemory isteği reddetti veya ücretsiz kullanım sınırına ulaşıldı.");
        if (responseCode == 429)
            return new TranslationServiceException("Servis kısa sürede çok fazla istek aldı. Biraz bekleyip tekrar deneyin.");
        if (responseCode >= 500)
            return new TranslationServiceException("MyMemory servisi geçici olarak yanıt veremiyor. Biraz sonra tekrar deneyin.");
        if (details.Contains("language", StringComparison.OrdinalIgnoreCase))
            return new TranslationServiceException("Bu dil eşleşmesi kullanılamıyor. Başka bir kaynak veya hedef dili deneyin.");
        return new TranslationServiceException("Çeviri servisi isteği tamamlayamadı. Metni ve dil seçimini kontrol edin.");
    }
}

public sealed class TranslationServiceException(string message) : Exception(message);
