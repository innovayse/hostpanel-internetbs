namespace Innovayse.Hostpanel.Plugins.InternetBs.Domain;

/// <summary>The rules for the nameservers of a domain.</summary>
internal static class InternetBsNameservers
{
    /// <summary>Checks and normalizes the nameservers the host asks for.</summary>
    /// <param name="servers">The host names, in any case.</param>
    /// <returns>
    /// The names in lower case, in the order given, none twice; or null when one is not a host name or there are more
    /// than <see cref="InternetBsLimits.MaxNameservers"/>. An empty list stays empty.
    /// </returns>
    public static IReadOnlyList<string>? Normalize(IReadOnlyList<string> servers)
    {
        var names = new List<string>();
        foreach (var server in servers)
        {
            if (InternetBsDomainName.TryParse(server) is not { } name)
            {
                return null;
            }

            if (!names.Contains(name.Name, StringComparer.Ordinal))
            {
                names.Add(name.Name);
            }
        }

        return names.Count > InternetBsLimits.MaxNameservers ? null : names;
    }

    /// <summary>Tells whether two lists name the same servers, in any order and case.</summary>
    /// <param name="left">One list.</param>
    /// <param name="right">The other list.</param>
    /// <returns>True when both hold the same names.</returns>
    public static bool SameSet(IReadOnlyList<string> left, IReadOnlyList<string> right)
    {
        var first = new HashSet<string>(left.Select(Trimmed), StringComparer.OrdinalIgnoreCase);
        var second = new HashSet<string>(right.Select(Trimmed), StringComparer.OrdinalIgnoreCase);
        return first.SetEquals(second);
    }

    /// <summary>Drops the white space and a trailing dot of a name, which do not change the server it names.</summary>
    /// <param name="name">The name.</param>
    /// <returns>The trimmed name.</returns>
    private static string Trimmed(string name)
    {
        return name.Trim().TrimEnd('.');
    }
}
