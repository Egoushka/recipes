using System.Text.RegularExpressions;

namespace Recipes.Diagnostics;

/// <summary>
/// Removes what must not leave the machine from a diagnostics report: the home path, anything token-shaped, URL
/// credentials, private and tailnet addresses and private host names. Applied to the whole report before it is printed.
/// </summary>
internal static partial class Redactor
{
    public static string Redact(string text, string? home)
    {
        // Credentials first: a token inside a URL must not survive as "just a path".
        text = UrlCredentials().Replace(text, "$1<redacted>@");
        if (!string.IsNullOrEmpty(home) && home.Length > 1)
            text = text.Replace(home.TrimEnd('/', '\\'), "~", StringComparison.Ordinal);
        text = Bearer().Replace(text, "Bearer <redacted>");
        text = KnownTokenPrefix().Replace(text, "<redacted-token>");
        text = LongOpaqueRun().Replace(text, "<redacted-token>");
        text = LongSeparatedRun().Replace(text, "<redacted-token>");
        text = PrivateAddress().Replace(text, "<private-address>");
        text = PrivateHost().Replace(text, "<private-host>");
        return text;
    }

    [GeneratedRegex(@"([a-zA-Z][a-zA-Z0-9+.\-]*://)[^/\s@]+@")]
    private static partial Regex UrlCredentials();

    [GeneratedRegex(@"Bearer\s+\S+", RegexOptions.IgnoreCase)]
    private static partial Regex Bearer();

    // Prefixes of tokens that major providers issue; the body length is a floor that keeps ordinary words out.
    [GeneratedRegex(@"\b(?:gh[pousr]_|github_pat_|sk-|xox[abp]-|AKIA|glpat-)[A-Za-z0-9_\-]{8,}")]
    private static partial Regex KnownTokenPrefix();

    // A 24-character floor (starting value): shorter runs are words and short ids; hex and base64 secrets are longer.
    // A commit id is printed as 12 characters, so it stays readable. A path separator ends a run, so a deep path is not one.
    [GeneratedRegex(@"(?<![A-Za-z0-9_\-])[A-Za-z0-9]{24,}(?![A-Za-z0-9_\-])")]
    private static partial Regex LongOpaqueRun();

    // URL-safe base64 uses - and _; the digit requirement keeps long kebab-case words and directory names out.
    [GeneratedRegex(@"(?<![A-Za-z0-9_\-])(?=[A-Za-z0-9_\-]*\d)[A-Za-z0-9_\-]{24,}(?![A-Za-z0-9_\-])")]
    private static partial Regex LongSeparatedRun();

    [GeneratedRegex(@"\b(?:10(?:\.\d{1,3}){3}|192\.168(?:\.\d{1,3}){2}|172\.(?:1[6-9]|2\d|3[01])(?:\.\d{1,3}){2}|100\.(?:6[4-9]|[7-9]\d|1[01]\d|12[0-7])(?:\.\d{1,3}){2}|127(?:\.\d{1,3}){3}|169\.254(?:\.\d{1,3}){2})\b|\b(?:fd[0-9a-f]{2}|fe80)(?::[0-9a-f]{0,4}){2,7}\b", RegexOptions.IgnoreCase)]
    private static partial Regex PrivateAddress();

    [GeneratedRegex(@"\b(?:[a-z0-9\-]+\.)+(?:lab|ts\.net|local|internal|lan|home|corp|intranet|localdomain)\b", RegexOptions.IgnoreCase)]
    private static partial Regex PrivateHost();
}
