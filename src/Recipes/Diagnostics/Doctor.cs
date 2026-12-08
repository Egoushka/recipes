using System.Globalization;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using Microsoft.Data.Sqlite;

namespace Recipes.Diagnostics;

/// <summary>
/// <c>recipes doctor</c>: one paste-able markdown report (tool, platform, configuration names, checks). Prints names and
/// whether a setting is set, never a value, redacts the whole text before it is returned, and sends nothing anywhere.
/// </summary>
internal static class Doctor
{
    private sealed record Check(string Name, bool Ok, string Line);

    // Setting names as written in the environment; the value is never printed.
    private static readonly (string Key, string Env)[] Settings =
    [
        ("Recipes:Token", "Recipes__Token"),
        ("Shell:ActionKey", "Shell__ActionKey"),
        ("Shell:PublicUrl", "Shell__PublicUrl"),
        ("Journal:Path", "Journal__Path"),
        ("Embeddings:Url", "Embeddings__Url"),
        ("Embeddings:Model", "Embeddings__Model"),
        ("Embeddings:Key", "Embeddings__Key"),
    ];

    public static (string Version, string Commit) Build()
    {
        var info = typeof(Doctor).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion ?? "0.0.0";
        var plus = info.IndexOf('+', StringComparison.Ordinal);
        var version = plus < 0 ? info : info[..plus];
        var commit = plus < 0 ? "" : info[(plus + 1)..];
        return (version, commit.Length == 0 ? "unknown" : commit[..Math.Min(commit.Length, 12)]);
    }

    public static IConfiguration FromEnvironment() =>
        new ConfigurationBuilder().AddJsonFile("appsettings.json", optional: true).AddEnvironmentVariables().Build();

    /// <summary>The report text and the exit code: 0 when every check passes, 1 otherwise.</summary>
    public static (string Report, int ExitCode) Run(IConfiguration config, string? home)
    {
        var checks = RunChecks(config);
        var (version, commit) = Build();
        var sb = new StringBuilder();
        sb.AppendLine("### Tool");
        sb.AppendLine("- name: recipes");
        sb.AppendLine(CultureInfo.InvariantCulture, $"- version: {version}");
        sb.AppendLine(CultureInfo.InvariantCulture, $"- commit: {commit}");
        sb.AppendLine();
        sb.AppendLine("### Platform");
        sb.AppendLine(CultureInfo.InvariantCulture, $"- os: {RuntimeInformation.OSDescription}");
        sb.AppendLine(CultureInfo.InvariantCulture, $"- arch: {RuntimeInformation.OSArchitecture}");
        sb.AppendLine(CultureInfo.InvariantCulture, $"- runtime: {RuntimeInformation.FrameworkDescription}");
        sb.AppendLine(CultureInfo.InvariantCulture, $"- container: {(Environment.GetEnvironmentVariable("DOTNET_RUNNING_IN_CONTAINER") == "true" ? "yes" : "no")}");
        sb.AppendLine();
        sb.AppendLine("### Configuration");
        foreach (var (key, env) in Settings)
            sb.AppendLine(CultureInfo.InvariantCulture, $"- {env}: {(string.IsNullOrEmpty(config[key]) ? "not set" : "set")}");
        sb.AppendLine();
        sb.AppendLine("### Checks");
        foreach (var c in checks)
            sb.AppendLine(CultureInfo.InvariantCulture, $"- {(c.Ok ? "ok" : "FAIL")} `{c.Name}`: {c.Line}");

        return (Redactor.Redact(sb.ToString(), home), checks.All(c => c.Ok) ? 0 : 1);
    }

    private static List<Check> RunChecks(IConfiguration config)
    {
        var checks = new List<Check> { Journal(config["Journal:Path"] ?? "/data/recipes.db") };

        checks.Add(new("token", true, string.IsNullOrEmpty(config["Recipes:Token"])
            ? "Recipes__Token is not set: /mcp, /shell and /stats are closed"
            : "set"));
        checks.Add(new("shell-action-key", true, string.IsNullOrEmpty(config["Shell:ActionKey"])
            ? "Shell__ActionKey is not set: every shell action is refused"
            : "set"));
        checks.Add(HttpUrl("shell-public-url", config["Shell:PublicUrl"], "Shell__PublicUrl", "the shell manifest has no public address"));
        checks.Add(Embeddings(config));
        return checks;
    }

    private static Check Journal(string path)
    {
        if (path == ":memory:")
            return new("journal", true, "in memory: nothing is kept after the process stops");
        try
        {
            var full = Path.GetFullPath(path);
            var dir = Path.GetDirectoryName(full) ?? full;
            var existing = dir;
            while (!Directory.Exists(existing))
            {
                if (File.Exists(existing))
                    throw new IOException("a file is where a directory is needed");
                existing = Path.GetDirectoryName(existing) ?? throw new IOException("no existing parent directory");
            }
            var probe = Path.Combine(existing, $".recipes-doctor-{Environment.ProcessId}");
            using (new FileStream(probe, FileMode.CreateNew, FileAccess.Write, FileShare.None, 1, FileOptions.DeleteOnClose))
            {
            }

            if (!File.Exists(full))
                return new("journal", true, $"{full} will be created on first start");

            using var db = new SqliteConnection(new SqliteConnectionStringBuilder { DataSource = full, Mode = SqliteOpenMode.ReadOnly }.ToString());
            db.Open();
            using var cmd = db.CreateCommand();
            cmd.CommandText = "SELECT COUNT(*) FROM entries";
            return new("journal", true, $"{full} opens, {Convert.ToInt64(cmd.ExecuteScalar(), CultureInfo.InvariantCulture)} entries");
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or SqliteException or ArgumentException or NotSupportedException)
        {
            return new("journal", false,
                $"{path} cannot be used ({e.Message}): the directory must be writable by the service user; in the image mount a volume owned by uid 1654 at /data");
        }
    }

    private static Check HttpUrl(string name, string? value, string setting, string whenUnset)
    {
        if (string.IsNullOrEmpty(value))
            return new(name, true, $"{setting} is not set: {whenUnset}");
        return Uri.TryCreate(value, UriKind.Absolute, out var uri) && uri.Scheme is "http" or "https"
            ? new(name, true, "set, an absolute http(s) URL")
            : new(name, false, $"{setting} is set but is not an absolute http(s) URL");
    }

    private static Check Embeddings(IConfiguration config)
    {
        var url = config["Embeddings:Url"];
        if (string.IsNullOrEmpty(url))
            return !string.IsNullOrEmpty(config["Embeddings:Model"]) || !string.IsNullOrEmpty(config["Embeddings:Key"])
                ? new("embeddings", false, "Embeddings__Model or Embeddings__Key is set but Embeddings__Url is not: embeddings are off")
                : new("embeddings", true, "not configured: search answers with text results only");
        return HttpUrl("embeddings", url, "Embeddings__Url", "");
    }
}
