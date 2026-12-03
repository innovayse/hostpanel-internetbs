using Innovayse.Hostpanel.Plugins.InternetBs.Domain.Enums;

namespace Innovayse.Hostpanel.Plugins.InternetBs.Domain;

/// <summary>
/// Internet.bs did not give an answer the plugin can act on: it limited the rate (429), failed (5xx), did not answer in
/// time or could not be reached. Whether the call took effect is not known, so the plugin throws and the host retries;
/// every operation reads the state first, so the retry is safe. The message names the command and the status, never the
/// request, which carries the key and the password, and never the response body.
/// </summary>
internal sealed class InternetBsUnavailableException : Exception
{
    /// <summary>Initializes a new instance of the <see cref="InternetBsUnavailableException"/> class.</summary>
    /// <param name="command">The command path, one of the command constants.</param>
    /// <param name="kind">Why no answer came.</param>
    /// <param name="status">The HTTP status, or null when no answer arrived.</param>
    public InternetBsUnavailableException(string command, InternetBsUnavailableKind kind, int? status)
        : base(Describe(command, status))
    {
        Kind = kind;
    }

    /// <summary>Gets why no answer came.</summary>
    public InternetBsUnavailableKind Kind { get; }

    /// <summary>Writes the message.</summary>
    /// <param name="command">The command path.</param>
    /// <param name="status">The status, or null.</param>
    /// <returns>The message.</returns>
    private static string Describe(string command, int? status)
    {
        return status is { } code
            ? $"Internet.bs answered {command} with HTTP {code} and the result is not known."
            : $"Internet.bs gave no answer to {command} and the result is not known.";
    }
}
