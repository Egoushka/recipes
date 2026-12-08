using Microsoft.Extensions.Configuration;
using Recipes.Diagnostics;

namespace Recipes.Tests;

// Environment variables are process-wide, so the tests that plant them must not run beside each other.
[Collection("environment")]
public sealed class DoctorTests : IDisposable
{
    private static readonly string[] Names =
    [
        "Recipes__Token", "Shell__ActionKey", "Shell__PublicUrl", "Journal__Path",
        "Embeddings__Url", "Embeddings__Model", "Embeddings__Key",
    ];

    private readonly string _dir = Directory.CreateTempSubdirectory("recipes-doctor-").FullName;

    public DoctorTests()
    {
        foreach (var n in Names)
            Environment.SetEnvironmentVariable(n, null);
    }

    public void Dispose()
    {
        foreach (var n in Names)
            Environment.SetEnvironmentVariable(n, null);
        Directory.Delete(_dir, recursive: true);
    }

    [Fact]
    public void Planted_secrets_in_environment_and_config_never_reach_the_report()
    {
        var planted = new[]
        {
            "ghp_PLANTEDenvtoken0123456789abcdef",
            "f3a9c2e17b4d58a6903be1d27c4f8a65e0b1d93c7a2f4e68",
            "sk-PLANTEDembeddingskey0123456789",
            "hunter2-planted-password",
            "PLANTEDconfigSecretValue0123456789AB",
            "100.64.9.9",
            "192.168.7.7",
            "planted-box.tail1234.ts.net",
            "planted-nas.lab",
        };
        Environment.SetEnvironmentVariable("Recipes__Token", planted[0]);
        Environment.SetEnvironmentVariable("Shell__ActionKey", planted[1]);
        Environment.SetEnvironmentVariable("Embeddings__Key", planted[2]);
        Environment.SetEnvironmentVariable("Embeddings__Url", "https://svc:hunter2-planted-password@planted-nas.lab:8443/v1");
        Environment.SetEnvironmentVariable("Shell__PublicUrl", "https://planted-box.tail1234.ts.net");
        Environment.SetEnvironmentVariable("Journal__Path", Path.Combine(_dir, "recipes.db"));

        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Embeddings:Model"] = planted[4],
                ["Journal:Path"] = Path.Combine(_dir, "from-config-100.64.9.9-192.168.7.7", "recipes.db"),
            })
            .AddEnvironmentVariables()
            .Build();

        var (report, _) = Doctor.Run(config, home: _dir);

        foreach (var secret in planted)
            Assert.DoesNotContain(secret, report, StringComparison.Ordinal);
        Assert.DoesNotContain(_dir, report, StringComparison.Ordinal);
        Assert.Contains("- Recipes__Token: set", report, StringComparison.Ordinal);
        Assert.Contains("- Embeddings__Model: set", report, StringComparison.Ordinal);
    }

    [Fact]
    public void Report_has_the_four_sections_and_exits_0_when_every_check_passes()
    {
        Environment.SetEnvironmentVariable("Journal__Path", Path.Combine(_dir, "recipes.db"));

        var (report, exit) = Doctor.Run(Doctor.FromEnvironment(), home: null);

        Assert.Equal(0, exit);
        foreach (var heading in new[] { "### Tool", "### Platform", "### Configuration", "### Checks" })
            Assert.Contains(heading, report, StringComparison.Ordinal);
        Assert.DoesNotContain("FAIL", report, StringComparison.Ordinal);
        Assert.Contains($"- version: {Doctor.Build().Version}", report, StringComparison.Ordinal);
    }

    [Fact]
    public void A_failing_check_exits_1_and_is_named()
    {
        var blocker = Path.Combine(_dir, "blocker");
        File.WriteAllText(blocker, "a file where a directory is needed");
        Environment.SetEnvironmentVariable("Journal__Path", Path.Combine(blocker, "recipes.db"));

        var (report, exit) = Doctor.Run(Doctor.FromEnvironment(), home: _dir);

        Assert.Equal(1, exit);
        Assert.Contains("- FAIL `journal`", report, StringComparison.Ordinal);
    }

    [Fact]
    public void A_malformed_public_url_fails_without_echoing_it()
    {
        Environment.SetEnvironmentVariable("Journal__Path", ":memory:");
        Environment.SetEnvironmentVariable("Shell__PublicUrl", "not-a-url-PLANTEDvalue");

        var (report, exit) = Doctor.Run(Doctor.FromEnvironment(), home: null);

        Assert.Equal(1, exit);
        Assert.DoesNotContain("PLANTEDvalue", report, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("see https://user:pw@example.org/x", "pw@")]
    [InlineData("Authorization: Bearer abc.def.ghi", "abc.def.ghi")]
    [InlineData("addr 10.1.2.3 and 172.20.0.9 and 100.100.1.1", "10.1.2.3")]
    [InlineData("host build.corp and nas.lab and a.b.ts.net", "nas.lab")]
    [InlineData("key AKIAABCDEFGHIJKLMNOP", "AKIAABCDEFGHIJKLMNOP")]
    public void Redactor_removes_each_class(string input, string leaked)
    {
        Assert.DoesNotContain(leaked, Redactor.Redact(input, home: null), StringComparison.Ordinal);
    }

    [Fact]
    public void Redactor_keeps_public_addresses_and_a_short_commit()
    {
        var text = "commit a1e5cabe4e9a, 8.8.8.8, https://github.com/Egoushka/recipes";
        Assert.Equal(text, Redactor.Redact(text, home: null));
    }

    [Fact]
    public void Redactor_replaces_the_home_path_with_a_tilde()
    {
        Assert.Equal("~/work/recipes.db", Redactor.Redact("/home/someone/work/recipes.db", "/home/someone"));
    }
}
