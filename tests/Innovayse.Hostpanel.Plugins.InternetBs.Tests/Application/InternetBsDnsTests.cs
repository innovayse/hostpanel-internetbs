using Hostpanel.Sdk.Plugins.Enums;
using Hostpanel.Sdk.Plugins.Registrar;
using Innovayse.Hostpanel.Plugins.InternetBs.Tests.Support;

namespace Innovayse.Hostpanel.Plugins.InternetBs.Tests.Application;

/// <summary>The DNS records of a zone Internet.bs hosts.</summary>
public sealed class InternetBsDnsTests
{
    /// <summary>The zone the tests use.</summary>
    private const string Name = "zone.example";

    /// <summary>A web address record of the zone.</summary>
    private static readonly RegistrarDnsRecord Www = new(
        null,
        RegistrarDnsRecordType.A,
        "www",
        "192.0.2.10",
        600,
        null);

    /// <summary>Builds a harness that holds the zone with one mail record and one record of an unsupported
    /// type.</summary>
    /// <returns>The harness.</returns>
    private static InternetBsHarness WithZone()
    {
        var harness = new InternetBsHarness();
        harness.Hold(Name, domain =>
        {
            domain.Records.Add(new FakeRecord(Name, "MX", "mail." + Name, 600, 10));
            domain.Records.Add(new FakeRecord(Name, "NAPTR", "1 0 \"\" \"\" \"\" .", 3600, null));
        });
        return harness;
    }

    /// <summary>The records are read with the host relative to the zone; an unsupported type is left out.</summary>
    [Fact]
    public async Task GetDnsRecordsAsync_Zone_AnswersTheSupportedRecords()
    {
        var harness = WithZone();

        var result = await harness.Plugin.GetDnsRecordsAsync(InternetBsHarness.ContextOf(Name), CancellationToken.None);

        var record = Assert.Single(result.Value ?? []);
        Assert.Equal(new RegistrarDnsRecord(null, RegistrarDnsRecordType.Mx, "@", "mail." + Name, 600, 10), record);
    }

    /// <summary>A record is added with its full name; the repeat finds it and sends nothing.</summary>
    [Fact]
    public async Task AddDnsRecordAsync_NewThenRepeat_AddsOnce()
    {
        var harness = WithZone();
        var context = new RegistrarDnsRecordContext(
            InternetBsHarness.Connection(),
            InternetBsHarness.DomainOf(Name),
            Www);

        var first = await harness.Plugin.AddDnsRecordAsync(context, CancellationToken.None);
        var repeat = await harness.Plugin.AddDnsRecordAsync(context, CancellationToken.None);

        Assert.Equal(PanelOperationOutcome.Succeeded, first.Outcome);
        Assert.Equal(PanelOperationOutcome.AlreadyApplied, repeat.Outcome);
        var add = Assert.Single(harness.Server.Changes);
        Assert.Equal("www." + Name, add.Field("FullRecordName"));
        Assert.Equal("A", add.Field("Type"));
        Assert.Equal("600", add.Field("Ttl"));
        Assert.Null(add.Field("Priority"));
    }

    /// <summary>A record of a type the plugin does not write is refused before anything is sent.</summary>
    [Fact]
    public async Task AddDnsRecordAsync_UnsupportedType_RefusedAsDnsRecordInvalid()
    {
        var harness = WithZone();
        var record = new RegistrarDnsRecord(null, RegistrarDnsRecordType.Caa, "@", "0 issue \"ca.example\"", 600, null);

        var result = await harness.Plugin.AddDnsRecordAsync(
            new RegistrarDnsRecordContext(InternetBsHarness.Connection(), InternetBsHarness.DomainOf(Name), record),
            CancellationToken.None);

        Assert.Equal(RegistrarRefusalReason.DnsRecordInvalid, result.Reason);
        Assert.Empty(harness.Server.Requests);
    }

    /// <summary>A new value of the same record is one update; the repeat finds the new value and sends
    /// nothing.</summary>
    [Fact]
    public async Task UpdateDnsRecordAsync_NewValue_UpdatesOnce()
    {
        var harness = WithZone();
        var current = new RegistrarDnsRecord(null, RegistrarDnsRecordType.Mx, "@", "mail." + Name, 600, 10);
        var context = new RegistrarDnsRecordUpdateContext(
            InternetBsHarness.Connection(),
            InternetBsHarness.DomainOf(Name),
            current,
            current with { Value = "mx2." + Name, Ttl = 700, Priority = 20 });

        var first = await harness.Plugin.UpdateDnsRecordAsync(context, CancellationToken.None);
        var repeat = await harness.Plugin.UpdateDnsRecordAsync(context, CancellationToken.None);

        Assert.Equal(PanelOperationOutcome.Succeeded, first.Outcome);
        Assert.Equal(PanelOperationOutcome.AlreadyApplied, repeat.Outcome);
        var update = Assert.Single(harness.Server.Changes);
        Assert.Equal("Domain/DnsRecord/Update", update.Command);
        Assert.Equal("mail." + Name, update.Field("CurrentValue"));
        Assert.Equal("mx2." + Name, update.Field("NewValue"));
        Assert.Equal("700", update.Field("NewTtl"));
        Assert.Equal("20", update.Field("NewPriority"));
    }

    /// <summary>A record that moves to another host is added there first and removed from the old host after.</summary>
    [Fact]
    public async Task UpdateDnsRecordAsync_NewHost_AddsBeforeItRemoves()
    {
        var harness = WithZone();
        harness.Server.DomainOf(Name).Records.Add(new FakeRecord("www." + Name, "A", "192.0.2.10", 600, null));

        var result = await harness.Plugin.UpdateDnsRecordAsync(
            new RegistrarDnsRecordUpdateContext(
                InternetBsHarness.Connection(),
                InternetBsHarness.DomainOf(Name),
                Www,
                Www with { Host = "web" }),
            CancellationToken.None);

        Assert.Equal(PanelOperationOutcome.Succeeded, result.Outcome);
        Assert.Equal(
            new[] { "Domain/DnsRecord/Add", "Domain/DnsRecord/Remove" },
            harness.Server.Changes.Select(request => request.Command).ToArray());
        Assert.Contains(harness.Server.DomainOf(Name).Records, record => record.Name == "web." + Name);
    }

    /// <summary>A record is removed once; a record that is gone is applied.</summary>
    [Fact]
    public async Task DeleteDnsRecordAsync_ThenRepeat_RemovesOnce()
    {
        var harness = WithZone();
        var mail = new RegistrarDnsRecord(null, RegistrarDnsRecordType.Mx, "@", "mail." + Name, 600, 10);
        var context = new RegistrarDnsRecordRemovalContext(
            InternetBsHarness.Connection(),
            InternetBsHarness.DomainOf(Name),
            mail);

        var first = await harness.Plugin.DeleteDnsRecordAsync(context, CancellationToken.None);
        var repeat = await harness.Plugin.DeleteDnsRecordAsync(context, CancellationToken.None);

        Assert.Equal(PanelOperationOutcome.Succeeded, first.Outcome);
        Assert.Equal(PanelOperationOutcome.AlreadyApplied, repeat.Outcome);
        Assert.Equal(Name, Assert.Single(harness.Server.Changes).Field("FullRecordName"));
    }
}
