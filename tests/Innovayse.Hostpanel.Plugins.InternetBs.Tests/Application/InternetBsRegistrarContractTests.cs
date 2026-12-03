using Hostpanel.Sdk.Plugins.Enums;
using Hostpanel.Sdk.Plugins.Registrar;
using Innovayse.Hostpanel.Plugins.InternetBs.Tests.Support;

namespace Innovayse.Hostpanel.Plugins.InternetBs.Tests.Application;

/// <summary>The promises of the SDK's <see cref="RegistrarContract"/>, checked against the plugin and a fake
/// Internet.bs.</summary>
public sealed class InternetBsRegistrarContractTests
{
    /// <summary>The domain the account holds.</summary>
    private const string Held = "held.example";

    /// <summary>A domain the account does not hold.</summary>
    private const string Unknown = "unknown.example";

    /// <summary>Repeating a registration answers the first order and registers once.</summary>
    [Fact]
    public async Task Register_Repeated_IsIdempotent()
    {
        var harness = new InternetBsHarness();

        await RegistrarContract.AssertRegisterIsIdempotentAsync(
            harness.Plugin,
            InternetBsHarness.Registration("fresh.example"));

        Assert.Equal(1, harness.Server.Registrations);
    }

    /// <summary>Repeating a transfer starts it once.</summary>
    [Fact]
    public async Task Transfer_Repeated_IsIdempotent()
    {
        var harness = new InternetBsHarness();

        await RegistrarContract.AssertTransferIsIdempotentAsync(
            harness.Plugin,
            new RegistrarTransferContext(
                InternetBsHarness.Connection(),
                "incoming.example",
                "Auth-Code-0002",
                false,
                FakeContacts.Registrant));

        Assert.Single(harness.Server.Changes);
    }

    /// <summary>Repeating a renewal with the expiry the host held renews once.</summary>
    [Fact]
    public async Task Renew_Repeated_IsIdempotent()
    {
        var harness = new InternetBsHarness();
        harness.Hold(Held);

        await RegistrarContract.AssertRenewIsIdempotentAsync(
            harness.Plugin,
            new RegistrarRenewContext(
                InternetBsHarness.Connection(),
                InternetBsHarness.DomainOf(Held),
                1,
                new DateTimeOffset(2027, 11, 12, 0, 0, 0, TimeSpan.Zero)));

        Assert.Single(harness.Server.Changes);
    }

    /// <summary>Every switch and change of a held domain can be repeated without an error.</summary>
    [Fact]
    public async Task Changes_Repeated_AreIdempotent()
    {
        var harness = new InternetBsHarness();
        harness.Hold(Held);
        var connection = InternetBsHarness.Connection();
        var domain = InternetBsHarness.DomainOf(Held);
        var record = new RegistrarDnsRecord(null, RegistrarDnsRecordType.Txt, "@", "v=spf1 -all", 300, null);
        var rule = new RegistrarEmailForwardingRule("sales", "sales.team@example.org");

        await RegistrarContract.AssertSetNameserversIsIdempotentAsync(
            harness.Plugin,
            new RegistrarNameserversContext(connection, domain, ["ns1.example.org", "ns2.example.org"]));
        await RegistrarContract.AssertSetAutoRenewIsIdempotentAsync(
            harness.Plugin,
            new RegistrarFlagContext(connection, domain, true));
        await RegistrarContract.AssertSetWhoisPrivacyIsIdempotentAsync(
            harness.Plugin,
            new RegistrarFlagContext(connection, domain, true));
        await RegistrarContract.AssertSetRegistrarLockIsIdempotentAsync(
            harness.Plugin,
            new RegistrarFlagContext(connection, domain, false));
        await RegistrarContract.AssertSetContactIsIdempotentAsync(
            harness.Plugin,
            new RegistrarContactContext(connection, domain, FakeContacts.Other));
        await RegistrarContract.AssertAddDnsRecordIsIdempotentAsync(
            harness.Plugin,
            new RegistrarDnsRecordContext(connection, domain, record));
        await RegistrarContract.AssertUpdateDnsRecordIsIdempotentAsync(
            harness.Plugin,
            new RegistrarDnsRecordUpdateContext(connection, domain, record, record with { Value = "v=spf1 ~all" }));
        await RegistrarContract.AssertDeleteDnsRecordIsIdempotentAsync(
            harness.Plugin,
            new RegistrarDnsRecordRemovalContext(connection, domain, record with { Value = "v=spf1 ~all" }));
        await RegistrarContract.AssertInitiateOutgoingTransferIsIdempotentAsync(
            harness.Plugin,
            new RegistrarDomainContext(connection, domain));
        await RegistrarContract.AssertAddEmailForwardingRuleIsIdempotentAsync(
            harness.Plugin,
            new RegistrarEmailForwardingRuleContext(connection, domain, rule));
        await RegistrarContract.AssertUpdateEmailForwardingRuleIsIdempotentAsync(
            harness.Plugin,
            new RegistrarEmailForwardingRuleContext(
                connection,
                domain,
                rule with { Destination = "desk@example.org" }));
        await RegistrarContract.AssertDeleteEmailForwardingRuleIsIdempotentAsync(
            harness.Plugin,
            new RegistrarEmailForwardingRemovalContext(connection, domain, "sales"));
    }

    /// <summary>Repeating the cancel of a transfer under way cancels it once.</summary>
    [Fact]
    public async Task CancelTransfer_Repeated_IsIdempotent()
    {
        var harness = new InternetBsHarness();
        harness.Hold(Held, domain => domain.Status = "PENDING TRANSFER");

        await RegistrarContract.AssertCancelTransferIsIdempotentAsync(
            harness.Plugin,
            InternetBsHarness.ContextOf(Held));

        Assert.Single(harness.Server.Changes);
    }

    /// <summary>Every read of a held domain answers a value.</summary>
    [Fact]
    public async Task Reads_HeldDomain_AnswerValues()
    {
        var harness = new InternetBsHarness();
        harness.Hold(Held);

        await RegistrarContract.AssertReadsAnswerValuesAsync(harness.Plugin, InternetBsHarness.ContextOf(Held));
        await RegistrarContract.AssertOptionalReadsAnswerValuesAsync(harness.Plugin, InternetBsHarness.ContextOf(Held));
    }

    /// <summary>Every read and change of a domain the account does not hold answers not found, and none
    /// throws.</summary>
    [Fact]
    public async Task Operations_UnknownDomain_AnswerNotFound()
    {
        var harness = new InternetBsHarness();

        await RegistrarContract.AssertUnknownDomainIsNotFoundAsync(
            harness.Plugin,
            InternetBsHarness.ContextOf(Unknown));

        Assert.Empty(harness.Server.Changes);
    }
}
