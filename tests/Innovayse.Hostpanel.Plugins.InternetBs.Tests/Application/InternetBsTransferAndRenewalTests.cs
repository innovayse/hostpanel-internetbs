using System.Net;
using Hostpanel.Sdk.Plugins.Enums;
using Hostpanel.Sdk.Plugins.Registrar;
using Innovayse.Hostpanel.Plugins.InternetBs.Domain;
using Innovayse.Hostpanel.Plugins.InternetBs.Tests.Support;

namespace Innovayse.Hostpanel.Plugins.InternetBs.Tests.Application;

/// <summary>The transfer in, its cancel, the renewal and the check on an order under way.</summary>
public sealed class InternetBsTransferAndRenewalTests
{
    /// <summary>The domain the tests use.</summary>
    private const string Name = "moving.example";

    /// <summary>The authorization code the tests send. Made up.</summary>
    private const string AuthCode = "Auth-Code-0001";

    /// <summary>Builds a transfer of the test domain.</summary>
    /// <returns>The context.</returns>
    private static RegistrarTransferContext Transfer()
    {
        return new RegistrarTransferContext(
            InternetBsHarness.Connection(),
            Name,
            AuthCode,
            false,
            FakeContacts.Registrant);
    }

    /// <summary>A transfer is started with the code and the contacts, and answered as an order to poll.</summary>
    [Fact]
    public async Task TransferAsync_NewDomain_StartsTheTransferAndPolls()
    {
        var harness = new InternetBsHarness();

        var result = await harness.Plugin.TransferAsync(Transfer(), CancellationToken.None);

        Assert.Equal(PanelOperationOutcome.Succeeded, result.Outcome);
        Assert.True(result.Value?.RequiresPolling);
        var initiate = Assert.Single(harness.Server.Changes);
        Assert.Equal("Domain/Transfer/Initiate", initiate.Command);
        Assert.Equal(AuthCode, initiate.Field("transferAuthInfo"));
        Assert.Equal(FakeContacts.RegistrantEmail, initiate.Field("Billing_Email"));
    }

    /// <summary>A repeat finds the transfer under way and answers it without starting a second one.</summary>
    [Fact]
    public async Task TransferAsync_Repeat_FindsTheTransferUnderWay()
    {
        var harness = new InternetBsHarness();
        await harness.Plugin.TransferAsync(Transfer(), CancellationToken.None);

        var repeat = await harness.Plugin.TransferAsync(Transfer(), CancellationToken.None);

        Assert.Equal(PanelOperationOutcome.AlreadyApplied, repeat.Outcome);
        Assert.True(repeat.Value?.RequiresPolling);
        Assert.Single(harness.Server.Changes);
    }

    /// <summary>A domain that is not open for a transfer (code 106003) is refused as not transferable.</summary>
    [Fact]
    public async Task TransferAsync_VendorRefusesTheTransfer_AnswersTransferNotAllowed()
    {
        var harness = new InternetBsHarness();
        harness.Server.LockedElsewhere.Add(Name);

        var result = await harness.Plugin.TransferAsync(Transfer(), CancellationToken.None);

        Assert.Equal(RegistrarRefusalReason.TransferNotAllowed, result.Reason);
    }

    /// <summary>The transfer command takes no period, so a transfer for more than one year is refused unsent.</summary>
    [Fact]
    public async Task TransferAsync_MoreThanOneYear_RefusedBeforeAnythingIsSent()
    {
        var harness = new InternetBsHarness();

        var result = await harness.Plugin.TransferAsync(Transfer() with { Years = 2 }, CancellationToken.None);

        Assert.Equal(RegistrarRefusalReason.Other, result.Reason);
        Assert.Empty(harness.Server.Requests);
    }

    /// <summary>A transfer without a code is refused as an invalid code before anything is sent.</summary>
    [Fact]
    public async Task TransferAsync_EmptyCode_RefusedAsEppCodeInvalid()
    {
        var harness = new InternetBsHarness();

        var result = await harness.Plugin.TransferAsync(Transfer() with { EppCode = " " }, CancellationToken.None);

        Assert.Equal(RegistrarRefusalReason.EppCodeInvalid, result.Reason);
        Assert.Empty(harness.Server.Requests);
    }

    /// <summary>A transfer under way is polled, and an active domain ends the polling with its expiry.</summary>
    [Fact]
    public async Task CheckDomainActiveAsync_PendingThenActive_PollsUntilActive()
    {
        var harness = new InternetBsHarness();
        var domain = harness.Hold(Name, held => held.Status = "PENDING TRANSFER");

        var pending = await harness.Plugin.CheckDomainActiveAsync(
            InternetBsHarness.ContextOf(Name),
            CancellationToken.None);
        domain.Status = "REGISTRAR LOCKED";
        var active = await harness.Plugin.CheckDomainActiveAsync(
            InternetBsHarness.ContextOf(Name),
            CancellationToken.None);

        Assert.True(pending.Value?.RequiresPolling);
        Assert.False(active.Value?.RequiresPolling);
        Assert.Equal(new DateTimeOffset(2027, 11, 12, 0, 0, 0, TimeSpan.Zero), active.Value?.ExpiresAt);
    }

    /// <summary>A transfer under way is cancelled once; the repeat is applied without a second cancel.</summary>
    [Fact]
    public async Task CancelTransferAsync_TransferUnderWay_CancelsOnce()
    {
        var harness = new InternetBsHarness();
        harness.Hold(Name, held => held.Status = "PENDING TRANSFER");

        var first = await harness.Plugin.CancelTransferAsync(InternetBsHarness.ContextOf(Name), CancellationToken.None);
        var repeat = await harness.Plugin.CancelTransferAsync(
            InternetBsHarness.ContextOf(Name),
            CancellationToken.None);

        Assert.Equal(PanelOperationOutcome.Succeeded, first.Outcome);
        Assert.Equal(PanelOperationOutcome.AlreadyApplied, repeat.Outcome);
        Assert.Single(harness.Server.Changes);
    }

    /// <summary>An active domain has no transfer to cancel, and the cancel is refused as not transferable.</summary>
    [Fact]
    public async Task CancelTransferAsync_ActiveDomain_RefusedAsTransferNotAllowed()
    {
        var harness = new InternetBsHarness();
        harness.Hold(Name);

        var result = await harness.Plugin.CancelTransferAsync(
            InternetBsHarness.ContextOf(Name),
            CancellationToken.None);

        Assert.Equal(RegistrarRefusalReason.TransferNotAllowed, result.Reason);
        Assert.Empty(harness.Server.Changes);
    }

    /// <summary>A renewal adds the years and answers the new expiry Internet.bs confirms.</summary>
    [Fact]
    public async Task RenewAsync_HeldDomain_RenewsAndAnswersTheNewExpiry()
    {
        var harness = new InternetBsHarness();
        harness.Hold(Name);
        var held = new DateTimeOffset(2027, 11, 12, 0, 0, 0, TimeSpan.Zero);

        var result = await harness.Plugin.RenewAsync(
            new RegistrarRenewContext(InternetBsHarness.Connection(), InternetBsHarness.DomainOf(Name), 2, held),
            CancellationToken.None);

        Assert.Equal(PanelOperationOutcome.Succeeded, result.Outcome);
        Assert.Equal(held.AddYears(2), result.Value?.ExpiresAt);
        Assert.Equal("2Y", Assert.Single(harness.Server.Changes).Field("Period"));
    }

    /// <summary>
    /// The answer of a renewal is lost: the retry sees the expiry already moved past the one the host held, answers
    /// <c>AlreadyApplied</c> and does not renew a second time.
    /// </summary>
    [Fact]
    public async Task RenewAsync_RetryAfterALostAnswer_NeverRenewsTwice()
    {
        var harness = new InternetBsHarness();
        harness.Hold(Name);
        harness.Server.LoseAnswerWhen = request => request.Command == "Domain/Renew";
        var context = new RegistrarRenewContext(
            InternetBsHarness.Connection(),
            InternetBsHarness.DomainOf(Name),
            1,
            new DateTimeOffset(2027, 11, 12, 15, 30, 0, TimeSpan.Zero));

        await Assert.ThrowsAsync<InternetBsUnavailableException>(
            () => harness.Plugin.RenewAsync(context, CancellationToken.None));
        harness.Server.LoseAnswerWhen = null;
        var retry = await harness.Plugin.RenewAsync(context, CancellationToken.None);

        Assert.Equal(PanelOperationOutcome.AlreadyApplied, retry.Outcome);
        Assert.Single(harness.Server.Changes);
        Assert.Equal(new DateOnly(2028, 11, 12), harness.Server.DomainOf(Name).Expiration);
    }

    /// <summary>A domain the account does not hold is not found, and nothing is renewed.</summary>
    [Fact]
    public async Task RenewAsync_UnknownDomain_AnswersNotFound()
    {
        var harness = new InternetBsHarness();

        var result = await harness.Plugin.RenewAsync(
            new RegistrarRenewContext(InternetBsHarness.Connection(), InternetBsHarness.DomainOf(Name), 1, null),
            CancellationToken.None);

        Assert.Equal(PanelOperationOutcome.NotFound, result.Outcome);
        Assert.Empty(harness.Server.Changes);
    }

    /// <summary>The initiate call answers that the domain exists after the read said it did not: the account is read
    /// again and the transfer is answered as already under way.</summary>
    [Fact]
    public async Task TransferAsync_InitiateSaysAlreadyExists_AnswersTheHeldDomain()
    {
        var harness = new InternetBsHarness();
        harness.Server.Interceptor = request =>
        {
            if (request.Command != "Domain/Transfer/Initiate")
            {
                return null;
            }

            harness.Hold(Name);
            return ScriptedHandler.Reply(HttpStatusCode.OK, InternetBsReplies.Failure(100022, "Already exists"));
        };

        var result = await harness.Plugin.TransferAsync(Transfer(), CancellationToken.None);

        Assert.Equal(PanelOperationOutcome.AlreadyApplied, result.Outcome);
    }

    /// <summary>The authorization code travels only in the form body, trimmed, and never in the address or a
    /// log line.</summary>
    [Fact]
    public async Task TransferAsync_AuthCode_IsTrimmedAndNeverInTheAddressOrTheLog()
    {
        var harness = new InternetBsHarness();
        var context = Transfer() with { EppCode = "  " + AuthCode + "  " };

        await harness.Plugin.TransferAsync(context, CancellationToken.None);

        var initiate = Assert.Single(harness.Server.Changes);
        Assert.Equal(AuthCode, initiate.Field("transferAuthInfo"));
        Assert.All(
            harness.Server.Requests,
            request => Assert.DoesNotContain(AuthCode, request.PathAndQuery, StringComparison.Ordinal));
        Assert.All(
            harness.Logger.Entries,
            entry => Assert.DoesNotContain(AuthCode, entry.Message, StringComparison.Ordinal));
    }
}
