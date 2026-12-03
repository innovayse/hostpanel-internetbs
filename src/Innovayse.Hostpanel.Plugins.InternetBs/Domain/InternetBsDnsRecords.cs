using Hostpanel.Sdk.Plugins.Enums;
using Hostpanel.Sdk.Plugins.Registrar;

namespace Innovayse.Hostpanel.Plugins.InternetBs.Domain;

/// <summary>
/// The rules for the DNS records of a zone Internet.bs hosts. Internet.bs names a record by its full name
/// (<c>www.example.com</c>, or <c>example.com</c> for the zone itself) and has no id for it, so a record is found by
/// its type, its name and its value.
/// </summary>
internal static class InternetBsDnsRecords
{
    /// <summary>The host the contract uses for the zone itself.</summary>
    public const string ZoneHost = "@";

    /// <summary>
    /// Tells whether the plugin reads and writes a type. A, AAAA, CNAME, MX, TXT and NS were added, read, changed and
    /// removed in the test environment. A service record needs a weight and a port the contract has no member for, and
    /// an authority record (CAA) sent to the test environment got an empty answer, so both are left out.
    /// </summary>
    /// <param name="type">The type.</param>
    /// <returns>True for the supported types.</returns>
    public static bool IsSupported(RegistrarDnsRecordType type)
    {
        return type is RegistrarDnsRecordType.A
            or RegistrarDnsRecordType.Aaaa
            or RegistrarDnsRecordType.Cname
            or RegistrarDnsRecordType.Mx
            or RegistrarDnsRecordType.Txt
            or RegistrarDnsRecordType.Ns;
    }

    /// <summary>Checks a record before it is written.</summary>
    /// <param name="record">The record the host wants.</param>
    /// <returns>True when the type is supported, the value holds text, the time to live is not negative and the
    /// priority is set for a mail record and only for it.</returns>
    public static bool CanWrite(RegistrarDnsRecord record)
    {
        var priorityFits = record.Type == RegistrarDnsRecordType.Mx
            ? record.Priority is >= 0
            : record.Priority is null;
        return IsSupported(record.Type)
            && !string.IsNullOrWhiteSpace(record.Value)
            && record.Ttl >= 0
            && priorityFits;
    }

    /// <summary>Builds the full name Internet.bs uses for the host of a record.</summary>
    /// <param name="host">The host relative to the zone, <c>@</c> for the zone itself.</param>
    /// <param name="domain">The zone.</param>
    /// <returns>The full name, or null when the host is not a host name below the zone.</returns>
    public static string? FullName(string host, InternetBsDomainName domain)
    {
        var relative = host.Trim().TrimEnd('.').ToLowerInvariant();
        if (relative.Length == 0 || relative == ZoneHost || relative == domain.Name)
        {
            return domain.Name;
        }

        var full = relative.EndsWith("." + domain.Name, StringComparison.Ordinal)
            ? relative
            : relative + "." + domain.Name;

        // A wildcard is the one label that is not a host name label; the rest must be one.
        var checkedName = full.StartsWith("*.", StringComparison.Ordinal) ? full[2..] : full;
        return InternetBsDomainName.TryParse(checkedName) is null ? null : full;
    }

    /// <summary>Turns the full name Internet.bs shows into the host relative to the zone.</summary>
    /// <param name="fullName">The full name.</param>
    /// <param name="domain">The zone.</param>
    /// <returns>The relative host, <c>@</c> for the zone itself, or null for a name outside the zone.</returns>
    public static string? HostOf(string fullName, InternetBsDomainName domain)
    {
        var name = fullName.Trim().TrimEnd('.').ToLowerInvariant();
        if (name == domain.Name)
        {
            return ZoneHost;
        }

        var suffix = "." + domain.Name;
        return name.EndsWith(suffix, StringComparison.Ordinal) && name.Length > suffix.Length
            ? name[..^suffix.Length]
            : null;
    }

    /// <summary>Tells whether two records are the same record: the same type, host and value.</summary>
    /// <param name="left">One record.</param>
    /// <param name="right">The other record.</param>
    /// <param name="domain">The zone, so <c>@</c> and the zone name compare equal.</param>
    /// <returns>True when they name the same record; the value of a text record is compared exactly.</returns>
    public static bool Same(RegistrarDnsRecord left, RegistrarDnsRecord right, InternetBsDomainName domain)
    {
        var comparison = left.Type == RegistrarDnsRecordType.Txt
            ? StringComparison.Ordinal
            : StringComparison.OrdinalIgnoreCase;
        return left.Type == right.Type
            && string.Equals(FullName(left.Host, domain), FullName(right.Host, domain), StringComparison.Ordinal)
            && string.Equals(left.Value.Trim().TrimEnd('.'), right.Value.Trim().TrimEnd('.'), comparison);
    }

    /// <summary>Tells whether two records are the same record with the same time to live and priority.</summary>
    /// <param name="left">One record.</param>
    /// <param name="right">The other record.</param>
    /// <param name="domain">The zone.</param>
    /// <returns>True when nothing that Internet.bs stores differs.</returns>
    public static bool Exact(RegistrarDnsRecord left, RegistrarDnsRecord right, InternetBsDomainName domain)
    {
        return Same(left, right, domain) && left.Ttl == right.Ttl && left.Priority == right.Priority;
    }

    /// <summary>Tells whether two records belong to the same set: the same type and host.</summary>
    /// <param name="left">One record.</param>
    /// <param name="right">The other record.</param>
    /// <param name="domain">The zone.</param>
    /// <returns>True when only the value, the time to live or the priority can differ.</returns>
    public static bool SameSet(RegistrarDnsRecord left, RegistrarDnsRecord right, InternetBsDomainName domain)
    {
        return left.Type == right.Type
            && string.Equals(FullName(left.Host, domain), FullName(right.Host, domain), StringComparison.Ordinal);
    }
}
