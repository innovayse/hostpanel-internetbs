using System.Text;

namespace Innovayse.Hostpanel.Plugins.InternetBs.Infrastructure;

/// <summary>One call to Internet.bs, ready to be sent.</summary>
/// <param name="Command">The command path, one of the command constants.</param>
/// <param name="Parameters"> The form fields of the command, without the credentials and the answer format, which the
/// HTTP layer adds. They can carry personal data and an authorization code. </param>
internal sealed record InternetBsCall(string Command, IReadOnlyList<KeyValuePair<string, string>> Parameters)
{
    /// <summary>Prints the record without its parameters, which carry a domain, personal data and secrets.</summary>
    /// <param name="builder">The builder the generated ToString is assembling.</param>
    /// <returns>Always true: members are written.</returns>
    private bool PrintMembers(StringBuilder builder)
    {
        builder.Append("Command = ").Append(Command);
        builder.Append(", Parameters = ").Append(Parameters.Count);
        return true;
    }
}
