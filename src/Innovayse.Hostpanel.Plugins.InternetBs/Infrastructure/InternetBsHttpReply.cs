using System.Net;
using System.Text;

namespace Innovayse.Hostpanel.Plugins.InternetBs.Infrastructure;

/// <summary>What Internet.bs answered to a call, read completely and within the limits.</summary>
/// <param name="Status">The HTTP status. 429 and 5xx never get this far: they throw.</param>
/// <param name="Body">The body as text. It can carry personal data and secrets and is never logged.</param>
internal sealed record InternetBsHttpReply(HttpStatusCode Status, string Body)
{
    /// <summary>Prints the record without its body.</summary>
    /// <param name="builder">The builder the generated ToString is assembling.</param>
    /// <returns>Always true: members are written.</returns>
    private bool PrintMembers(StringBuilder builder)
    {
        builder.Append("Status = ").Append((int)Status);
        builder.Append(", Body = ").Append(Body.Length).Append(" characters");
        return true;
    }
}
