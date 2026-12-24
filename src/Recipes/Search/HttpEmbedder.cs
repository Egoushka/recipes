using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Recipes.Search;

/// <summary>Any OpenAI-compatible <c>/v1/embeddings</c> endpoint.</summary>
public sealed class HttpEmbedder : IEmbedder
{
    private readonly HttpClient _http;

    public HttpEmbedder(HttpClient http, string url, string model, string? key)
    {
        _http = http;
        Url = new Uri(url);
        Model = model;
        if (!string.IsNullOrEmpty(key))
            _http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", key);
    }

    public string Model { get; }

    private Uri Url { get; }

    public async Task<float[]> EmbedAsync(string text, CancellationToken ct)
    {
        EmbeddingsResponse? body;
        try
        {
            using var response = await _http.PostAsJsonAsync(Url, new { model = Model, input = text }, ct);
            response.EnsureSuccessStatusCode();
            body = await response.Content.ReadFromJsonAsync<EmbeddingsResponse>(ct);
        }
        catch (Exception e) when (e is JsonException or NotSupportedException)
        {
            // Callers only treat HTTP, cancellation and InvalidOperationException as "the embedder failed".
            throw new InvalidOperationException("The embeddings endpoint could not be called or did not answer with JSON embeddings.", e);
        }

        return body?.Data is [{ Embedding: { Length: > 0 } v }, ..]
            ? v
            : throw new InvalidOperationException("The embeddings endpoint returned no vector.");
    }

    private sealed record EmbeddingsResponse([property: JsonPropertyName("data")] List<Item>? Data);

    private sealed record Item([property: JsonPropertyName("embedding")] float[]? Embedding);
}
