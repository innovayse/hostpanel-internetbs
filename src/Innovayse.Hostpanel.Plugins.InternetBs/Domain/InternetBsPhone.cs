using System.Text.RegularExpressions;
using Hostpanel.Sdk.Plugins.Registrar;

namespace Innovayse.Hostpanel.Plugins.InternetBs.Domain;

/// <summary>Writes the phone number of a contact in the form Internet.bs takes: <c>+CC.NNNN</c>.</summary>
internal static partial class InternetBsPhone
{
    /// <summary>Formats the phone number of a contact.</summary>
    /// <param name="contact">The contact.</param>
    /// <returns>
    /// The number from the structured <see cref="RegistrarContact.PhoneNumber"/> in EPP form when the host parsed it;
    /// otherwise the free text <see cref="RegistrarContact.Phone"/> when it is already in that form; otherwise null,
    /// because a number the plugin cannot format is not guessed at and not sent.
    /// </returns>
    public static string? Format(RegistrarContact contact)
    {
        if (contact.PhoneNumber is { } parsed)
        {
            return parsed.ToEpp();
        }

        var text = contact.Phone?.Trim();
        return text is not null && EppForm().IsMatch(text) ? text : null;
    }

    /// <summary>Matches <c>+CC.NNNN</c>: a plus sign, one to three digits, a dot and the national digits.</summary>
    /// <returns>The pattern.</returns>
    [GeneratedRegex(@"^\+[0-9]{1,3}\.[0-9]{1,14}$", RegexOptions.CultureInvariant)]
    private static partial Regex EppForm();
}
