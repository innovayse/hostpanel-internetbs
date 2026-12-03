namespace Innovayse.Hostpanel.Plugins.InternetBs.Domain;

/// <summary>A domain or host name in the form the plugin sends: lower case ASCII, no trailing dot.</summary>
/// <param name="Name">The whole name, for example <c>example.com</c>.</param>
internal sealed record InternetBsDomainName(string Name)
{
    /// <summary>
    /// Reads a name. Only ASCII letters, digits and hyphens are accepted in a label (an international name arrives in
    /// its <c>xn--</c> form), so nothing that could change the meaning of a form field is ever sent.
    /// </summary>
    /// <param name="text">The name as the host gives it; case and one trailing dot do not matter.</param>
    /// <returns>
    /// The name, or null when it has fewer than two labels, a label that is empty, too long, starts or ends with a
    /// hyphen or holds another character, or is longer than <see cref="InternetBsLimits.MaxNameLength"/>.
    /// </returns>
    public static InternetBsDomainName? TryParse(string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return null;
        }

        var name = text.Trim().ToLowerInvariant();
        if (name.EndsWith('.'))
        {
            name = name[..^1];
        }

        if (name.Length > InternetBsLimits.MaxNameLength)
        {
            return null;
        }

        var labels = name.Split('.');
        return labels.Length >= 2 && labels.All(IsLabel) ? new InternetBsDomainName(name) : null;
    }

    /// <summary>Tells whether a text is one label of a host name.</summary>
    /// <param name="label">The label, in lower case.</param>
    /// <returns>True for 1 to 63 letters, digits and inner hyphens.</returns>
    private static bool IsLabel(string label)
    {
        return label.Length is >= 1 and <= InternetBsLimits.MaxLabelLength
            && label[0] != '-'
            && label[^1] != '-'
            && label.All(IsLabelCharacter);
    }

    /// <summary>Tells whether a character may stand in a label.</summary>
    /// <param name="character">The character.</param>
    /// <returns>True for a lower case ASCII letter, a digit or a hyphen.</returns>
    private static bool IsLabelCharacter(char character)
    {
        return char.IsAsciiLetterLower(character) || char.IsAsciiDigit(character) || character == '-';
    }
}
