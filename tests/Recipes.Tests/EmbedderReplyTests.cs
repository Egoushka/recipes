using System.Net;
using System.Text;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Time.Testing;
using Recipes.Domain;
using Recipes.Search;
using Recipes.Storage;

namespace Recipes.Tests;

/// <summary>An embedding endpoint that answers, but not with embeddings: a failure like any other.</summary>
public sealed class EmbedderReplyTests : IDisposable
{
    private const string Endpoint = "http://embeddings.invalid/v1/embeddings";

    private readonly JournalStore _store = new("Data Source=:memory:",
        new FakeTimeProvider(new DateTimeOffset(2026, 11, 1, 12, 0, 0, TimeSpan.Zero)));

    public static TheoryData<string> UnusableReplies => new()
    {
        "<html><body>Sign in</body></html>",
        "",
        "[]",
        """{"data":[{"embedding":"AACAPw=="}]}""",
    };

    private static HttpEmbedder Replying(string body) =>
        new(new HttpClient(new Reply(body)), Endpoint, "m", null);

    private static EntryInput Soup => new(null, null, "recipe", "Leek soup", "leek, broth", [], null, null);

    [Theory]
    [MemberData(nameof(UnusableReplies))]
    public async Task Embedder_UnusableReplyStillSavesAndSearchFallsBackToText(string reply)
    {
        var journal = new JournalService(_store, Replying(reply));

        var saved = await journal.SaveAsync(Soup, default);
        Assert.Equal(SaveStatus.Saved, saved.Status);

        var hybrid = await journal.SearchAsync("leek", null, SearchMode.Hybrid, 5, default);
        Assert.Equal("text", hybrid.ModeUsed);
        Assert.Equal(saved.Entry!.Id, hybrid.Hits.Single().Entry.Id);

        await Assert.ThrowsAsync<MeaningUnavailableException>(
            () => journal.SearchAsync("leek", null, SearchMode.Meaning, 5, default));
    }

    [Theory]
    [MemberData(nameof(UnusableReplies))]
    public async Task Embedder_UnusableReplyDoesNotFailTheReindexThatWouldStopTheHost(string reply)
    {
        _store.SeedIfMissing();
        var embedder = Replying(reply);
        using var reindex = new EmbeddingReindexService(new JournalService(_store, embedder), _store, embedder,
            NullLogger<EmbeddingReindexService>.Instance);

        await reindex.StartAsync(default);
        await reindex.ExecuteTask!;

        Assert.Single(_store.WithoutVector("m", 10));
    }

    [Fact]
    public async Task Embedder_UrlWithoutHttpSchemeStillSaves()
    {
        using var http = new HttpClient();
        var journal = new JournalService(_store,
            new HttpEmbedder(http, "localhost:11434/v1/embeddings", "m", null));

        var saved = await journal.SaveAsync(Soup, default);

        Assert.Equal(SaveStatus.Saved, saved.Status);
    }

    [Fact]
    public async Task Embedder_UnusableReplyDoesNotTurnAQueuedPhoneSaveIntoDuplicates()
    {
        await using var app = new AppFactory { Embedder = Replying("<html></html>") };
        using var client = app.Authed();
        var context = new System.Text.Json.Nodes.JsonObject { ["kind"] = "recipe", ["title"] = "Leek soup" };
        var actionId = AppFactory.NewUlid();

        using var first = await client.SendAsync(app.SignedAction("entry.save", "entry-new", context, actionId));
        using var retry = await client.SendAsync(app.SignedAction("entry.save", "entry-new", context, actionId));

        Assert.Equal(HttpStatusCode.OK, first.StatusCode);
        Assert.Equal(HttpStatusCode.OK, retry.StatusCode);
        Assert.Single(app.Store.SearchText("Leek", null, 10));
    }

    public void Dispose() => _store.Dispose();

    private sealed class Reply(string body) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) =>
            Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(body, Encoding.UTF8, "application/json"),
            });
    }
}
