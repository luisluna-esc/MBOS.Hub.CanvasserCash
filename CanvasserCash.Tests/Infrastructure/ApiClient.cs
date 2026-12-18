using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json.Nodes;

namespace CanvasserCash.Tests.Infrastructure;

/// <summary>Cliente HTTP de pruebas: envía JSON y devuelve el estado y el cuerpo ya parseado.</summary>
public sealed class ApiClient(HttpClient http)
{
    public HttpClient Http { get; } = http;

    public Task<ApiResult> Get(string url) => Send(HttpMethod.Get, url);
    public Task<ApiResult> Post(string url, object? body = null) => Send(HttpMethod.Post, url, body);
    public Task<ApiResult> Put(string url, object body) => Send(HttpMethod.Put, url, body);
    public Task<ApiResult> Delete(string url) => Send(HttpMethod.Delete, url);

    private async Task<ApiResult> Send(HttpMethod method, string url, object? body = null)
    {
        using var request = new HttpRequestMessage(method, url);
        if (body is not null) request.Content = JsonContent.Create(body);
        using var response = await Http.SendAsync(request);
        var raw = await response.Content.ReadAsByteArrayAsync();
        var contentType = response.Content.Headers.ContentType?.MediaType;

        JsonNode? json = null;
        if (contentType is not null && contentType.Contains("json") && raw.Length > 0)
        {
            json = JsonNode.Parse(raw);
        }
        return new ApiResult(response.StatusCode, json, raw, contentType);
    }
}

public sealed record ApiResult(HttpStatusCode Status, JsonNode? Body, byte[] Raw, string? ContentType)
{
    public long Id => Body!["id"]!.GetValue<long>();
    public JsonNode Data => Body!["data"]!;
    public JsonArray Items => Data["items"]!.AsArray();
    public int TotalRecords => Data["totalRecords"]!.GetValue<int>();

    /// <summary>Descripciones de los mensajes del sobre, para los asserts y para leer los fallos.</summary>
    public string Messages => Body?["messages"] is JsonArray messages
        ? string.Join(" | ", messages.Select(m => m?["description"]?.GetValue<string>()))
        : System.Text.Encoding.UTF8.GetString(Raw);

    public override string ToString() => $"{(int)Status} {Status}: {Messages}";
}

public static class ApiResultAssertions
{
    /// <summary>Falla mostrando el cuerpo de la respuesta, que es lo que explica el porqué.</summary>
    public static ApiResult ShouldBe(this ApiResult result, HttpStatusCode expected)
    {
        Assert.True(result.Status == expected, $"Se esperaba {(int)expected} {expected} y llegó {result}");
        return result;
    }

    public static ApiResult ShouldMention(this ApiResult result, string text)
    {
        Assert.Contains(text, result.Messages, StringComparison.OrdinalIgnoreCase);
        return result;
    }

    public static void Bearer(this HttpClient http, string token) =>
        http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
}
