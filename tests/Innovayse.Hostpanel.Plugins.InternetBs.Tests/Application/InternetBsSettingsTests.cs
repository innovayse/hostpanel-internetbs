using Hostpanel.Sdk.Plugins.Enums;
using Hostpanel.Sdk.Plugins.Registrar;
using Innovayse.Hostpanel.Plugins.InternetBs.Tests.Support;

namespace Innovayse.Hostpanel.Plugins.InternetBs.Tests.Application;

/// <summary>The settings of a domain: nameservers, lock, privacy, renewal, authorization code and contacts.</summary>
public sealed class InternetBsSettingsTests
{
    /// <summary>The domain the tests use.</summary>
    private const string Name = "held.example";

    /// <summary>New nameservers are sent as one comma separated list; the same servers in another order are
    /// applied.</summary>
    [Fact]
    public async Task SetNameserversAsync_NewThenSameServers_SendsOnceThenAnswersApplied()
    {
        var harness = new InternetBsHarness();
        harness.Hold(Name);
        var change = new RegistrarNameserversContext(
            InternetBsHarness.Connection(),
            InternetBsHarness.DomainOf(Name),
            ["NS1.Example.Org", "ns2.example.org"]);

        var first = await harness.Plugin.SetNameserversAsync(change, CancellationToken.None);
        var repeat = await harness.Plugin.SetNameserversAsync(
            change with { Nameservers = ["ns2.example.org", "ns1.example.org."] },
            CancellationToken.None);

        Assert.Equal(PanelOperationOutcome.Succeeded, first.Outcome);
        Assert.Equal(PanelOperationOutcome.AlreadyApplied, repeat.Outcome);
        Assert.Equal("ns1.example.org,ns2.example.org", Assert.Single(harness.Server.Changes).Field("Ns_list"));
    }

    /// <summary>A nameserver that is not a host name is refused before anything is sent.</summary>
    [Fact]
    public async Task SetNameserversAsync_InvalidHost_RefusedAsNameserverInvalid()
    {
        var harness = new InternetBsHarness();
        harness.Hold(Name);

        var result = await harness.Plugin.SetNameserversAsync(
            new RegistrarNameserversContext(
                InternetBsHarness.Connection(),
                InternetBsHarness.DomainOf(Name),
                ["ns1&x"]),
            CancellationToken.None);

        Assert.Equal(RegistrarRefusalReason.NameserverInvalid, result.Reason);
        Assert.Empty(harness.Server.Requests);
    }

    /// <summary>The lock is switched with its own command, and a lock already in the wanted state is applied.</summary>
    [Fact]
    public async Task SetRegistrarLockAsync_Off_UsesTheDisableCommandOnce()
    {
        var harness = new InternetBsHarness();
        var domain = harness.Hold(Name);
        var unlock = new RegistrarFlagContext(InternetBsHarness.Connection(), InternetBsHarness.DomainOf(Name), false);

        var first = await harness.Plugin.SetRegistrarLockAsync(unlock, CancellationToken.None);
        var repeat = await harness.Plugin.SetRegistrarLockAsync(unlock, CancellationToken.None);

        Assert.Equal(PanelOperationOutcome.Succeeded, first.Outcome);
        Assert.Equal(PanelOperationOutcome.AlreadyApplied, repeat.Outcome);
        Assert.False(domain.Locked);
        Assert.Equal("Domain/RegistrarLock/Disable", Assert.Single(harness.Server.Changes).Command);
    }

    /// <summary>Preparing an outgoing transfer switches the lock off.</summary>
    [Fact]
    public async Task InitiateOutgoingTransferAsync_LockedDomain_Unlocks()
    {
        var harness = new InternetBsHarness();
        var domain = harness.Hold(Name);

        var result = await harness.Plugin.InitiateOutgoingTransferAsync(
            InternetBsHarness.ContextOf(Name),
            CancellationToken.None);

        Assert.Equal(PanelOperationOutcome.Succeeded, result.Outcome);
        Assert.False(domain.Locked);
    }

    /// <summary>Privacy is switched on in full, and partial privacy already counts as on.</summary>
    [Fact]
    public async Task SetWhoisPrivacyAsync_On_SwitchesFullPrivacyOn()
    {
        var harness = new InternetBsHarness();
        var domain = harness.Hold(Name);
        harness.Hold("partial.example", held => held.Privacy = "PARTIAL");

        var first = await harness.Plugin.SetWhoisPrivacyAsync(
            new RegistrarFlagContext(InternetBsHarness.Connection(), InternetBsHarness.DomainOf(Name), true),
            CancellationToken.None);
        var partial = await harness.Plugin.SetWhoisPrivacyAsync(
            new RegistrarFlagContext(
                InternetBsHarness.Connection(),
                InternetBsHarness.DomainOf("partial.example"),
                true),
            CancellationToken.None);

        Assert.Equal(PanelOperationOutcome.Succeeded, first.Outcome);
        Assert.Equal(PanelOperationOutcome.AlreadyApplied, partial.Outcome);
        Assert.Equal("FULL", domain.Privacy);
        Assert.Equal("FULL", Assert.Single(harness.Server.Changes).Field("type"));
    }

    /// <summary>Automatic renewal is switched with an update that carries <c>AutoRenew=YES</c>.</summary>
    [Fact]
    public async Task SetAutoRenewAsync_On_SendsTheUpdate()
    {
        var harness = new InternetBsHarness();
        var domain = harness.Hold(Name);

        var result = await harness.Plugin.SetAutoRenewAsync(
            new RegistrarFlagContext(InternetBsHarness.Connection(), InternetBsHarness.DomainOf(Name), true),
            CancellationToken.None);

        Assert.Equal(PanelOperationOutcome.Succeeded, result.Outcome);
        Assert.True(domain.AutoRenew);
        Assert.Equal("YES", Assert.Single(harness.Server.Changes).Field("AutoRenew"));
    }

    /// <summary>The authorization code is read from the domain info.</summary>
    [Fact]
    public async Task GetEppCodeAsync_HeldDomain_AnswersTheCode()
    {
        var harness = new InternetBsHarness();
        harness.Hold(Name);

        var result = await harness.Plugin.GetEppCodeAsync(InternetBsHarness.ContextOf(Name), CancellationToken.None);

        Assert.Equal("Fake(Auth)Code-01", result.Value?.Code);
    }

    /// <summary>A domain that shows no code is refused as not transferable.</summary>
    [Fact]
    public async Task GetEppCodeAsync_NoCode_RefusedAsTransferNotAllowed()
    {
        var harness = new InternetBsHarness();
        harness.Hold(Name, held => held.AuthCode = null);

        var result = await harness.Plugin.GetEppCodeAsync(InternetBsHarness.ContextOf(Name), CancellationToken.None);

        Assert.Equal(RegistrarRefusalReason.TransferNotAllowed, result.Reason);
    }

    /// <summary>The registrant is read back from the domain info.</summary>
    [Fact]
    public async Task GetContactAsync_HeldDomain_AnswersTheRegistrant()
    {
        var harness = new InternetBsHarness();
        harness.Hold(Name);

        var result = await harness.Plugin.GetContactAsync(InternetBsHarness.ContextOf(Name), CancellationToken.None);

        Assert.Equal(FakeContacts.RegistrantEmail, result.Value?.Email);
        Assert.Equal("Registrant", result.Value?.FirstName);
    }

    /// <summary>
    /// A change of contacts sends the four roles; a repeat is applied, also when Internet.bs wrote the state in its own
    /// form, as the test environment does.
    /// </summary>
    [Fact]
    public async Task SetContactAsync_ChangeThenRepeat_SendsOnceThenAnswersApplied()
    {
        var harness = new InternetBsHarness();
        var domain = harness.Hold(Name);
        var change = new RegistrarContactContext(
            InternetBsHarness.Connection(),
            InternetBsHarness.DomainOf(Name),
            FakeContacts.Other);

        var first = await harness.Plugin.SetContactAsync(change, CancellationToken.None);
        domain.Contacts = domain.Contacts?.Select(contact => contact with { State = "Written Out" }).ToArray();
        var repeat = await harness.Plugin.SetContactAsync(change, CancellationToken.None);

        Assert.Equal(PanelOperationOutcome.Succeeded, first.Outcome);
        Assert.Equal(PanelOperationOutcome.AlreadyApplied, repeat.Outcome);
        var update = Assert.Single(harness.Server.Changes);
        Assert.Equal("Example Organization", update.Field("Technical_Organization"));
        Assert.Equal("Suite 3", update.Field("Admin_Street2"));
    }
}
