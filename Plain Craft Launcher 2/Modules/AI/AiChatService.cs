using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using PCL.Core.App;
using PCL.Core.App.Localization;

namespace PCL.Modules.AI;

public static class AiChatService
{
    private const string DefaultBaseUrl = "https://api.anthropic.com";
    private const string DefaultModel = "claude-3-5-sonnet-20241022";

    /// <summary>
    ///     是否已经配置了 AI API Key。
    /// </summary>
    public static bool IsConfigured => !string.IsNullOrWhiteSpace(Config.System.AiApiKey);

    public static async Task<string> SendAsync(string message, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(Config.System.AiApiKey))
            return Lang.Text("AI.Dialog.NotConfigured");

        var baseUrl = NormalizeBaseUrl(Config.System.AiBaseUrl);
        using var client = CreateClient(TimeSpan.FromMinutes(2));
        var payload = new
        {
            model = string.IsNullOrWhiteSpace(Config.System.AiModel) ? DefaultModel : Config.System.AiModel,
            max_tokens = 2048,
            messages = new[] { new { role = "user", content = message } }
        };
        using var body = new StringContent(JsonSerializer.Serialize(payload), Encoding.UTF8, "application/json");
        using var response = await client.PostAsync(baseUrl + "/v1/messages", body, cancellationToken);
        var json = await response.Content.ReadAsStringAsync(cancellationToken);
        if (!response.IsSuccessStatusCode)
            throw new HttpRequestException(DescribeFailure(response, json));
        using var document = JsonDocument.Parse(json);
        if (!document.RootElement.TryGetProperty("content", out var content) ||
            content.ValueKind != JsonValueKind.Array || content.GetArrayLength() == 0)
            throw new HttpRequestException("AI response did not contain any message content.");
        // 只拼接文本块，跳过 thinking 等非文本内容
        var builder = new StringBuilder();
        foreach (var block in content.EnumerateArray())
            if (block.ValueKind == JsonValueKind.Object &&
                block.TryGetProperty("text", out var text) &&
                text.ValueKind == JsonValueKind.String)
                builder.Append(text.GetString());
        return builder.ToString();
    }

    public static Task<IReadOnlyList<string>> DetectModelsAsync(CancellationToken cancellationToken = default)
    {
        return DetectModelsAsync(Config.System.AiApiKey, Config.System.AiBaseUrl, cancellationToken);
    }

    /// <summary>
    ///     获取服务端可用的模型列表。失败时抛出异常，由调用方展示具体原因。
    /// </summary>
    public static async Task<IReadOnlyList<string>> DetectModelsAsync(string? apiKey, string? baseUrl,
        CancellationToken cancellationToken = default)
    {
        var normalizedBaseUrl = NormalizeBaseUrl(baseUrl);
        using var client = CreateClient(TimeSpan.FromSeconds(30));
        client.DefaultRequestHeaders.Remove("x-api-key");
        if (!string.IsNullOrWhiteSpace(apiKey))
            client.DefaultRequestHeaders.Add("x-api-key", apiKey);
        using var response = await client.GetAsync(normalizedBaseUrl + "/v1/models", cancellationToken);
        var json = await response.Content.ReadAsStringAsync(cancellationToken);
        if (!response.IsSuccessStatusCode)
            throw new HttpRequestException(DescribeFailure(response, json));
        using var document = JsonDocument.Parse(json);
        if (!document.RootElement.TryGetProperty("data", out var data) || data.ValueKind != JsonValueKind.Array)
            return Array.Empty<string>();
        return data.EnumerateArray()
            .Where(item => item.TryGetProperty("id", out var id) && id.ValueKind == JsonValueKind.String)
            .Select(item => item.GetProperty("id").GetString())
            .Where(id => !string.IsNullOrWhiteSpace(id))
            .Cast<string>()
            .ToArray();
    }

    /// <summary>
    ///     尽量提取服务端返回的错误说明，避免把整段 JSON 直接展示给用户。
    /// </summary>
    private static string DescribeFailure(HttpResponseMessage response, string json)
    {
        var status = $"HTTP {(int)response.StatusCode}";
        try
        {
            using var document = JsonDocument.Parse(json);
            if (document.RootElement.TryGetProperty("error", out var error) &&
                error.ValueKind == JsonValueKind.Object &&
                error.TryGetProperty("message", out var message) &&
                message.ValueKind == JsonValueKind.String &&
                !string.IsNullOrWhiteSpace(message.GetString()))
                return $"{status}: {message.GetString()}";
        }
        catch (JsonException)
        {
            // 非 JSON 响应，只保留状态码
        }

        return status;
    }

    private static HttpClient CreateClient(TimeSpan timeout)
    {
        var client = new HttpClient { Timeout = timeout };
        client.DefaultRequestHeaders.Add("anthropic-version", "2023-06-01");
        client.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
        if (!string.IsNullOrWhiteSpace(Config.System.AiApiKey))
            client.DefaultRequestHeaders.Add("x-api-key", Config.System.AiApiKey);
        return client;
    }

    private static string NormalizeBaseUrl(string? value)
    {
        var url = string.IsNullOrWhiteSpace(value) ? DefaultBaseUrl : value.Trim();
        if (!url.StartsWith("http://", StringComparison.OrdinalIgnoreCase) &&
            !url.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
            url = "https://" + url;
        return url.TrimEnd('/').EndsWith("/v1", StringComparison.OrdinalIgnoreCase)
            ? url.TrimEnd('/')[..^3]
            : url.TrimEnd('/');
    }
}
