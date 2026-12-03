using System.Globalization;
using System.Text.Json;
using Hostpanel.Sdk.Plugins.Enums;
using Hostpanel.Sdk.Plugins.Registrar;
using Innovayse.Hostpanel.Plugins.InternetBs.Domain;
using Innovayse.Hostpanel.Plugins.InternetBs.Infrastructure.Configuration;

namespace Innovayse.Hostpanel.Plugins.InternetBs.Infrastructure.Mapping;

/// <summary>Reads the DNS records of a zone and writes the fields of a record.</summary>
internal static class InternetBsRecordMapper
{
    /// <summary>The type words Internet.bs uses, for the supported types, read and written by exact name.</summary>
    private static readonly IReadOnlyDictionary<string, RegistrarDnsRecordType> Types =
        new Dictionary<string, RegistrarDnsRecordType>(StringComparer.Ordinal)
        {
            ["A"] = RegistrarDnsRecordType.A,
            ["AAAA"] = RegistrarDnsRecordType.Aaaa,
            ["CNAME"] = RegistrarDnsRecordType.Cname,
            ["MX"] = RegistrarDnsRecordType.Mx,
            ["TXT"] = RegistrarDnsRecordType.Txt,
            ["NS"] = RegistrarDnsRecordType.Ns,
        };

    /// <summary>Gets the type word of a supported type.</summary>
    /// <param name="type">The type.</param>
    /// <returns>The word.</returns>
    /// <exception cref="ArgumentOutOfRangeException">The type is not supported.</exception>
    public static string WordOf(RegistrarDnsRecordType type)
    {
        return Types.FirstOrDefault(pair => pair.Value == type).Key
            ?? throw new ArgumentOutOfRangeException(nameof(type), type, "Not a supported record type.");
    }

    /// <summary>
    /// Reads the records of a zone. A record of a type the plugin does not support, a record without a name (the test
    /// environment showed one) and a record whose name is outside the zone are left out. A zone with no record answers
    /// no <c>records</c> member at all.
    /// </summary>
    /// <param name="answer">The accepted answer.</param>
    /// <param name="domain">The zone.</param>
    /// <returns>The records, with their host relative to the zone and no id, because Internet.bs has none.</returns>
    public static IReadOnlyList<RegistrarDnsRecord> Read(InternetBsAnswer answer, InternetBsDomainName domain)
    {
        if (InternetBsAnswer.Member(answer.Root, InternetBsMembers.Records, JsonValueKind.Array) is not { } records)
        {
            return [];
        }

        var result = new List<RegistrarDnsRecord>();
        foreach (var record in records.EnumerateArray())
        {
            if (ReadOne(record, domain) is { } read)
            {
                result.Add(read);
            }
        }

        return result;
    }

    /// <summary>Adds the fields that name a record and describe it, for an add.</summary>
    /// <param name="fields">The form fields of the call.</param>
    /// <param name="record">The checked record.</param>
    /// <param name="domain">The zone.</param>
    public static void WriteNew(
        List<KeyValuePair<string, string>> fields,
        RegistrarDnsRecord record,
        InternetBsDomainName domain)
    {
        WriteName(fields, record, domain);
        fields.Add(new(InternetBsParameters.Value, record.Value.Trim()));
        fields.Add(new(InternetBsParameters.Ttl, record.Ttl.ToString(CultureInfo.InvariantCulture)));
        if (record.Priority is { } priority)
        {
            fields.Add(new(InternetBsParameters.Priority, priority.ToString(CultureInfo.InvariantCulture)));
        }
    }

    /// <summary>Adds the fields that name a record by type, full name and value, for a removal.</summary>
    /// <param name="fields">The form fields of the call.</param>
    /// <param name="record">The record.</param>
    /// <param name="domain">The zone.</param>
    public static void WriteExisting(
        List<KeyValuePair<string, string>> fields,
        RegistrarDnsRecord record,
        InternetBsDomainName domain)
    {
        WriteName(fields, record, domain);
        fields.Add(new(InternetBsParameters.Value, record.Value.Trim()));
    }

    /// <summary>Adds the fields of an update: the record by its current value, and its new value, TTL and
    /// priority.</summary>
    /// <param name="fields">The form fields of the call.</param>
    /// <param name="current">The record as it is.</param>
    /// <param name="updated">The record as it should be, of the same type and host.</param>
    /// <param name="domain">The zone.</param>
    public static void WriteUpdate(
        List<KeyValuePair<string, string>> fields,
        RegistrarDnsRecord current,
        RegistrarDnsRecord updated,
        InternetBsDomainName domain)
    {
        WriteName(fields, current, domain);
        fields.Add(new(InternetBsParameters.CurrentValue, current.Value.Trim()));
        fields.Add(new(InternetBsParameters.NewValue, updated.Value.Trim()));
        fields.Add(new(InternetBsParameters.NewTtl, updated.Ttl.ToString(CultureInfo.InvariantCulture)));
        if (updated.Priority is { } priority)
        {
            fields.Add(new(InternetBsParameters.NewPriority, priority.ToString(CultureInfo.InvariantCulture)));
        }
    }

    /// <summary>Adds the full name and the type of a record.</summary>
    /// <param name="fields">The form fields of the call.</param>
    /// <param name="record">The record.</param>
    /// <param name="domain">The zone.</param>
    /// <exception cref="ArgumentException">The host is not a host name below the zone, which the caller
    /// checked.</exception>
    private static void WriteName(
        List<KeyValuePair<string, string>> fields,
        RegistrarDnsRecord record,
        InternetBsDomainName domain)
    {
        var fullName = InternetBsDnsRecords.FullName(record.Host, domain)
            ?? throw new ArgumentException("The host of the record is not below the zone.", nameof(record));
        fields.Add(new(InternetBsParameters.FullRecordName, fullName));
        fields.Add(new(InternetBsParameters.Type, WordOf(record.Type)));
    }

    /// <summary>Reads one record.</summary>
    /// <param name="record">The record object.</param>
    /// <param name="domain">The zone.</param>
    /// <returns>The record, or null when it is left out.</returns>
    private static RegistrarDnsRecord? ReadOne(JsonElement record, InternetBsDomainName domain)
    {
        var word = InternetBsAnswer.Text(record, InternetBsMembers.Type);
        var name = InternetBsAnswer.Text(record, InternetBsMembers.Name);
        var value = InternetBsAnswer.Text(record, InternetBsMembers.Value);
        if (word is null || !Types.TryGetValue(word, out var type) || name is null || value is null)
        {
            return null;
        }

        if (InternetBsDnsRecords.HostOf(name, domain) is not { } host)
        {
            return null;
        }

        var ttl = InternetBsAnswer.Number(record, InternetBsMembers.Ttl) ?? 0;
        var priority = type == RegistrarDnsRecordType.Mx
            ? InternetBsAnswer.Number(record, InternetBsMembers.Priority)
            : null;
        return new RegistrarDnsRecord(null, type, host, value, ttl, priority);
    }
}
