namespace Innovayse.Hostpanel.Plugins.InternetBs.Domain;

/// <summary>
/// The answer is not one the plugin can act on: too long, not JSON, from another host, an error code the plugin does
/// not know, or a confirmation without the member that proves the work was done. What happened is not known, so the
/// plugin throws and the host retries. The message names the command and a fixed reason (and an error code, which is a
/// number), never the request or the response body, which carry the credentials and personal data.
/// </summary>
internal sealed class InternetBsUnexpectedReplyException : Exception
{
    /// <summary>Initializes a new instance of the <see cref="InternetBsUnexpectedReplyException"/> class.</summary>
    /// <param name="command">The command path, one of the command constants.</param>
    /// <param name="reason">A fixed phrase of the plugin that says what was wrong.</param>
    public InternetBsUnexpectedReplyException(string command, string reason)
        : base($"Internet.bs' answer to {command} cannot be acted on: {reason}.")
    {
    }
}
