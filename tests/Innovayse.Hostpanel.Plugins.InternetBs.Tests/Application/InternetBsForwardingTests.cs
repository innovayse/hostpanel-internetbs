using System.Net;
using Hostpanel.Sdk.Plugins.Enums;
using Hostpanel.Sdk.Plugins.Registrar;
using Innovayse.Hostpanel.Plugins.InternetBs.Tests.Support;

namespace Innovayse.Hostpanel.Plugins.InternetBs.Tests.Application;

/// <summary>The e-mail forwarding rules of a domain.</summary>
public sealed class InternetBsForwardingTests
{
    /// <summary>The domain the tests use.</summary>
    private const string Name = "mail.example";

    /// <summary>Builds the context of a rule.</summary>
    /// <param name="source">The source, an address or a mailbox name.</param>
    /// <param name="destination">The destination.</param>
    /// <returns>The context.</returns>
    private static RegistrarEmailForwardingRuleContext Rule(string source, string destination)
    {
        return new RegistrarEmailForwardingRuleContext(
            InternetBsHarness.Connection(),
            InternetBsHarness.DomainOf(Name),
            new RegistrarEmailForwardingRule(source, destination));
    }

    /// <summary>A rule given by its mailbox name is added with the full source address; the repeat sends
    /// nothing.</summary>
    [Fact]
    public async Task AddEmailForwardingRuleAsync_MailboxName_AddsTheFullAddressOnce()
    {
        var harness = new InternetBsHarness();
        var domain = harness.Hold(Name);

        var first = await harness.Plugin.AddEmailForwardingRuleAsync(
            Rule("Info", "owner@example.org"),
            CancellationToken.None);
        var repeat = await harness.Plugin.AddEmailForwardingRuleAsync(
            Rule("info@" + Name, "owner@example.org"),
            CancellationToken.None);

        Assert.Equal(PanelOperationOutcome.Succeeded, first.Outcome);
        Assert.Equal(PanelOperationOutcome.AlreadyApplied, repeat.Outcome);
        Assert.Equal("owner@example.org", domain.Forwards["info@" + Name]);
        Assert.Single(harness.Server.Changes);
    }

    /// <summary>A source on another domain is refused before anything is sent.</summary>
    [Fact]
    public async Task AddEmailForwardingRuleAsync_SourceOnAnotherDomain_Refused()
    {
        var harness = new InternetBsHarness();
        harness.Hold(Name);

        var result = await harness.Plugin.AddEmailForwardingRuleAsync(
            Rule("info@other.example", "owner@example.org"),
            CancellationToken.None);

        Assert.Equal(RegistrarRefusalReason.Other, result.Reason);
        Assert.Empty(harness.Server.Changes);
    }

    /// <summary>A rule that a DNS record of the zone conflicts with (code 104003) is refused.</summary>
    [Fact]
    public async Task AddEmailForwardingRuleAsync_DnsConflict_Refused()
    {
        var harness = new InternetBsHarness();
        harness.Hold(Name);
        harness.Server.Interceptor = request => request.Command == "Domain/EmailForward/Add"
            ? ScriptedHandler.Reply(HttpStatusCode.OK, InternetBsReplies.Failure(104003, "conflicts with forward rule"))
            : null;

        var result = await harness.Plugin.AddEmailForwardingRuleAsync(
            Rule("info", "owner@example.org"),
            CancellationToken.None);

        Assert.Equal(PanelOperationOutcome.Refused, result.Outcome);
        Assert.Equal(RegistrarRefusalReason.Other, result.Reason);
    }

    /// <summary>A new destination is one update; the repeat finds it and sends nothing.</summary>
    [Fact]
    public async Task UpdateEmailForwardingRuleAsync_NewDestination_UpdatesOnce()
    {
        var harness = new InternetBsHarness();
        var domain = harness.Hold(Name, held => held.Forwards["info@" + Name] = "owner@example.org");

        var first = await harness.Plugin.UpdateEmailForwardingRuleAsync(
            Rule("info", "new.owner@example.org"),
            CancellationToken.None);
        var repeat = await harness.Plugin.UpdateEmailForwardingRuleAsync(
            Rule("info", "new.owner@example.org"),
            CancellationToken.None);

        Assert.Equal(PanelOperationOutcome.Succeeded, first.Outcome);
        Assert.Equal(PanelOperationOutcome.AlreadyApplied, repeat.Outcome);
        Assert.Equal("new.owner@example.org", domain.Forwards["info@" + Name]);
    }

    /// <summary>A rule the domain does not have cannot be updated and is not found.</summary>
    [Fact]
    public async Task UpdateEmailForwardingRuleAsync_MissingRule_AnswersNotFound()
    {
        var harness = new InternetBsHarness();
        harness.Hold(Name);

        var result = await harness.Plugin.UpdateEmailForwardingRuleAsync(
            Rule("info", "owner@example.org"),
            CancellationToken.None);

        Assert.Equal(PanelOperationOutcome.NotFound, result.Outcome);
        Assert.Empty(harness.Server.Changes);
    }

    /// <summary>A rule is removed once; a rule that is gone is applied, never not found.</summary>
    [Fact]
    public async Task DeleteEmailForwardingRuleAsync_ThenRepeat_RemovesOnce()
    {
        var harness = new InternetBsHarness();
        var domain = harness.Hold(Name, held => held.Forwards["info@" + Name] = "owner@example.org");
        var context = new RegistrarEmailForwardingRemovalContext(
            InternetBsHarness.Connection(),
            InternetBsHarness.DomainOf(Name),
            "info");

        var first = await harness.Plugin.DeleteEmailForwardingRuleAsync(context, CancellationToken.None);
        var repeat = await harness.Plugin.DeleteEmailForwardingRuleAsync(context, CancellationToken.None);

        Assert.Equal(PanelOperationOutcome.Succeeded, first.Outcome);
        Assert.Equal(PanelOperationOutcome.AlreadyApplied, repeat.Outcome);
        Assert.Empty(domain.Forwards);
    }

    /// <summary>Internet.bs has no switch for forwarding as a whole, so the switch is not supported and sends
    /// nothing.</summary>
    [Fact]
    public async Task SetEmailForwardingAsync_AnyState_AnswersNotSupported()
    {
        var harness = new InternetBsHarness();
        harness.Hold(Name);

        var result = await harness.Plugin.SetEmailForwardingAsync(
            new RegistrarFlagContext(InternetBsHarness.Connection(), InternetBsHarness.DomainOf(Name), true),
            CancellationToken.None);

        Assert.Equal(PanelOperationOutcome.NotSupported, result.Outcome);
        Assert.Empty(harness.Server.Requests);
    }
}
