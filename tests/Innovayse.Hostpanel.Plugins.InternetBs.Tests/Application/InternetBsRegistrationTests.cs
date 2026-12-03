using System.Net;
using Hostpanel.Sdk.Plugins.Enums;
using Hostpanel.Sdk.Plugins.Registrar;
using Innovayse.Hostpanel.Plugins.InternetBs.Application;
using Innovayse.Hostpanel.Plugins.InternetBs.Domain;
using Innovayse.Hostpanel.Plugins.InternetBs.Domain.Enums;
using Innovayse.Hostpanel.Plugins.InternetBs.Tests.Support;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Time.Testing;

namespace Innovayse.Hostpanel.Plugins.InternetBs.Tests.Application;

/// <summary>
/// The registration of a domain: success, a vendor error code, a timeout and a retry after a lost answer, which must
/// never register twice. Internet.bs has no idempotency key, so the plugin reads the account before it orders.
/// </summary>
public sealed class InternetBsRegistrationTests
{
    /// <summary>The name the tests register.</summary>
    private const string Name = "new-name.example";

    /// <summary>A new name is registered with one create call and answered with its reference and expiry.</summary>
    [Fact]
    public async Task RegisterAsync_NewName_RegistersOnceAndAnswersTheOrder()
    {
        var harness = new InternetBsHarness();

        var result = await harness.Plugin.RegisterAsync(InternetBsHarness.Registration(Name), CancellationToken.None);

        Assert.Equal(PanelOperationOutcome.Succeeded, result.Outcome);
        Assert.NotNull(result.Value);
        Assert.Equal(Name, result.Value.RegistrarRef);
        Assert.Equal(new DateTimeOffset(2027, 11, 12, 0, 0, 0, TimeSpan.Zero), result.Value.ExpiresAt);
        Assert.False(result.Value.RequiresPolling);
        Assert.Equal(1, harness.Server.Registrations);
    }

    /// <summary>The registration sends the period, the nameservers, the privacy and every contact role by
    /// name.</summary>
    [Fact]
    public async Task RegisterAsync_NewName_SendsTheFieldsTheApiNames()
    {
        var harness = new InternetBsHarness();
        var context = InternetBsHarness.Registration(Name) with { Years = 2, WhoisPrivacy = true };

        await harness.Plugin.RegisterAsync(context, CancellationToken.None);

        var create = Assert.Single(harness.Server.Requests, request => request.Command == "Domain/Create");
        Assert.Equal("2Y", create.Field("Period"));
        Assert.Equal("ns1.example.net,ns2.example.net", create.Field("Ns_list"));
        Assert.Equal("FULL", create.Field("privateWhois"));
        Assert.Equal("JSON", create.Field("ResponseFormat"));
        foreach (var prefix in new[] { "Registrant_", "Admin_", "Technical_", "Billing_" })
        {
            Assert.Equal(FakeContacts.RegistrantEmail, create.Field(prefix + "Email"));
            Assert.Equal("US", create.Field(prefix + "CountryCode"));
            Assert.Equal("00001", create.Field(prefix + "PostalCode"));
        }
    }

    /// <summary>A name registered elsewhere is refused with the vendor code 100017 and answered as
    /// unavailable.</summary>
    [Fact]
    public async Task RegisterAsync_VendorAnswersNotAvailable_AnswersDomainUnavailable()
    {
        var harness = new InternetBsHarness();
        harness.Server.TakenNames.Add(Name);

        var result = await harness.Plugin.RegisterAsync(InternetBsHarness.Registration(Name), CancellationToken.None);

        Assert.Equal(PanelOperationOutcome.Refused, result.Outcome);
        Assert.Equal(RegistrarRefusalReason.DomainUnavailable, result.Reason);
        Assert.Equal(0, harness.Server.Registrations);
    }

    /// <summary>A refusal that names a contact field (code 100002 with <c>registrant_email</c>) is a contact
    /// refusal.</summary>
    [Fact]
    public async Task RegisterAsync_VendorRejectsAContactField_AnswersContactInvalid()
    {
        var harness = new InternetBsHarness();
        harness.Server.Interceptor = request => request.Command == "Domain/Create"
            ? ScriptedHandler.Reply(
                HttpStatusCode.OK,
                InternetBsReplies.Failure(100002, "Invalid value!", "registrant_email", "admin_email"))
            : null;

        var result = await harness.Plugin.RegisterAsync(InternetBsHarness.Registration(Name), CancellationToken.None);

        Assert.Equal(PanelOperationOutcome.Refused, result.Outcome);
        Assert.Equal(RegistrarRefusalReason.ContactInvalid, result.Reason);
    }

    /// <summary>
    /// An error code the plugin does not know leaves the result unknown: the call throws, so the host keeps the order
    /// pending and never records it as registered or refused.
    /// </summary>
    [Fact]
    public async Task RegisterAsync_UnknownVendorErrorCode_ThrowsWithoutTheVendorText()
    {
        var harness = new InternetBsHarness();
        harness.Server.Interceptor = request => request.Command == "Domain/Create"
            ? ScriptedHandler.Reply(HttpStatusCode.OK, InternetBsReplies.Failure(107015, "Secret vendor sentence"))
            : null;

        var thrown = await Assert.ThrowsAsync<InternetBsUnexpectedReplyException>(
            () => harness.Plugin.RegisterAsync(InternetBsHarness.Registration(Name), CancellationToken.None));

        Assert.Contains("107015", thrown.Message, StringComparison.Ordinal);
        Assert.DoesNotContain("Secret vendor sentence", thrown.Message, StringComparison.Ordinal);
    }

    /// <summary>
    /// A registration that gets no answer before the deadline throws as unavailable with the timeout kind, so the host
    /// keeps the order pending and never reports it as registered.
    /// </summary>
    [Fact]
    public async Task RegisterAsync_NoAnswerBeforeTheDeadline_ThrowsTimeout()
    {
        var handler = new ScriptedHandler(async (request, ct) =>
        {
            if (request.RequestUri?.AbsolutePath == "/Domain/Info")
            {
                return ScriptedHandler.Reply(
                    HttpStatusCode.OK,
                    InternetBsReplies.Failure(100005, "Permission denied!"));
            }

            await Task.Delay(Timeout.Infinite, ct);
            return ScriptedHandler.Reply(HttpStatusCode.OK, InternetBsReplies.Success());
        });
        var time = new FakeTimeProvider(InternetBsHarness.Now);
        var plugin = new InternetBsRegistrarPlugin(
            new ConfigurationBuilder().Build(),
            new RecordingLogger<InternetBsRegistrarPlugin>(),
            new FakeTransport(handler),
            InternetBsHarness.Deadline,
            time);

        var pending = plugin.RegisterAsync(InternetBsHarness.Registration(Name), CancellationToken.None);
        while (handler.Requests.Count < 2)
        {
            await Task.Yield();
        }

        time.Advance(InternetBsHarness.Deadline);
        var thrown = await Assert.ThrowsAsync<InternetBsUnavailableException>(() => pending);

        Assert.Equal(InternetBsUnavailableKind.Timeout, thrown.Kind);
    }

    /// <summary>
    /// The answer of a registration Internet.bs carried out is lost: the first call throws, the retry reads the
    /// account, finds the domain and answers <c>AlreadyApplied</c>, and the domain is registered exactly once.
    /// </summary>
    [Fact]
    public async Task RegisterAsync_RetryAfterALostAnswer_FindsTheDomainAndNeverRegistersTwice()
    {
        var harness = new InternetBsHarness();
        harness.Server.LoseAnswerWhen = request => request.Command == "Domain/Create";
        var context = InternetBsHarness.Registration(Name);

        var lost = await Assert.ThrowsAsync<InternetBsUnavailableException>(
            () => harness.Plugin.RegisterAsync(context, CancellationToken.None));
        harness.Server.LoseAnswerWhen = null;
        var retry = await harness.Plugin.RegisterAsync(context, CancellationToken.None);

        Assert.Equal(InternetBsUnavailableKind.Unreachable, lost.Kind);
        Assert.Equal(PanelOperationOutcome.AlreadyApplied, retry.Outcome);
        Assert.Equal(Name, retry.Value?.RegistrarRef);
        Assert.Equal(1, harness.Server.Registrations);
        Assert.Single(harness.Server.Requests, request => request.Command == "Domain/Create");
    }

    /// <summary>A name the account holds already is answered from the account, and no create call is sent.</summary>
    [Fact]
    public async Task RegisterAsync_DomainAlreadyHeld_AnswersAlreadyAppliedWithoutOrdering()
    {
        var harness = new InternetBsHarness();
        harness.Hold(Name);

        var result = await harness.Plugin.RegisterAsync(InternetBsHarness.Registration(Name), CancellationToken.None);

        Assert.Equal(PanelOperationOutcome.AlreadyApplied, result.Outcome);
        Assert.Empty(harness.Server.Changes);
    }

    /// <summary>A contact without a postal code is refused before anything is sent.</summary>
    [Fact]
    public async Task RegisterAsync_IncompleteContact_RefusedBeforeAnythingIsSent()
    {
        var harness = new InternetBsHarness();
        var context = InternetBsHarness.Registration(Name) with { Contact = FakeContacts.Incomplete };

        var result = await harness.Plugin.RegisterAsync(context, CancellationToken.None);

        Assert.Equal(RegistrarRefusalReason.ContactInvalid, result.Reason);
        Assert.Empty(harness.Server.Requests);
    }

    /// <summary>A registration that carries attributes of the registry is refused, because they cannot be
    /// sent.</summary>
    [Fact]
    public async Task RegisterAsync_ExtendedAttributes_RefusedAsTldNotSupported()
    {
        var harness = new InternetBsHarness();
        var context = InternetBsHarness.Registration(Name) with
        {
            ExtendedAttributes = new Dictionary<string, string> { ["x-registry-field"] = "value" },
        };

        var result = await harness.Plugin.RegisterAsync(context, CancellationToken.None);

        Assert.Equal(RegistrarRefusalReason.TldNotSupported, result.Reason);
        Assert.Empty(harness.Server.Requests);
    }

    /// <summary>A registration with automatic renewal switches it on with an update after the create call.</summary>
    [Fact]
    public async Task RegisterAsync_AutoRenewWanted_SwitchesItOnAfterTheRegistration()
    {
        var harness = new InternetBsHarness();
        var context = InternetBsHarness.Registration(Name) with { AutoRenew = true };

        await harness.Plugin.RegisterAsync(context, CancellationToken.None);

        Assert.True(harness.Server.DomainOf(Name).AutoRenew);
        Assert.Equal(
            new[] { "Domain/Create", "Domain/Update" },
            harness.Server.Changes.Select(request => request.Command).ToArray());
    }

    /// <summary>A period outside 1 to 10 years is refused before anything is sent.</summary>
    /// <param name="years">The period.</param>
    [Theory]
    [InlineData(0)]
    [InlineData(11)]
    public async Task RegisterAsync_PeriodOutOfRange_RefusedBeforeAnythingIsSent(int years)
    {
        var harness = new InternetBsHarness();

        var result = await harness.Plugin.RegisterAsync(
            InternetBsHarness.Registration(Name) with { Years = years },
            CancellationToken.None);

        Assert.Equal(RegistrarRefusalReason.Other, result.Reason);
        Assert.Empty(harness.Server.Requests);
    }

    /// <summary>A connection without the password is refused as access denied before anything is sent.</summary>
    [Fact]
    public async Task RegisterAsync_MissingPassword_RefusedAsAccessDenied()
    {
        var harness = new InternetBsHarness();
        var context = InternetBsHarness.Registration(Name) with
        {
            Connection = new RegistrarConnection(InternetBsHarness.ApiKey, null, null, null, false),
        };

        var result = await harness.Plugin.RegisterAsync(context, CancellationToken.None);

        Assert.Equal(RegistrarRefusalReason.AccessDenied, result.Reason);
        Assert.Empty(harness.Server.Requests);
    }

    /// <summary>The structured phone number of the host is sent in the <c>+CC.NNNN</c> form to every role.</summary>
    [Fact]
    public async Task RegisterAsync_StructuredPhone_SendsItInEppForm()
    {
        var harness = new InternetBsHarness();
        var contact = FakeContacts.Registrant with { PhoneNumber = RegistrarPhone.Create(374, "10123456") };
        var context = InternetBsHarness.Registration(Name) with { Contact = contact };

        await harness.Plugin.RegisterAsync(context, CancellationToken.None);

        var create = Assert.Single(harness.Server.Requests, request => request.Command == "Domain/Create");
        foreach (var prefix in new[] { "Registrant_", "Admin_", "Technical_", "Billing_" })
        {
            Assert.Equal("+374.10123456", create.Field(prefix + "PhoneNumber"));
        }
    }

    /// <summary>A phone text that is not in the <c>+CC.NNNN</c> form, with no structured number, is refused before
    /// anything is sent.</summary>
    [Theory]
    [InlineData("5550100")]
    [InlineData("+15550100")]
    [InlineData("+1 555 0100")]
    public async Task RegisterAsync_UnformattablePhone_RefusedBeforeAnythingIsSent(string phone)
    {
        var harness = new InternetBsHarness();
        var context = InternetBsHarness.Registration(Name)
            with { Contact = FakeContacts.Registrant with { Phone = phone } };

        var result = await harness.Plugin.RegisterAsync(context, CancellationToken.None);

        Assert.Equal(PanelOperationOutcome.Refused, result.Outcome);
        Assert.Equal(RegistrarRefusalReason.ContactInvalid, result.Reason);
        Assert.Empty(harness.Server.Requests);
    }

    /// <summary>The create call answers that the domain exists after the read said it did not: the account is read
    /// again and the domain is answered as already held, not refused.</summary>
    [Fact]
    public async Task RegisterAsync_CreateSaysAlreadyExists_AnswersTheHeldDomain()
    {
        var harness = new InternetBsHarness();
        harness.Server.Interceptor = request =>
        {
            if (request.Command != "Domain/Create")
            {
                return null;
            }

            harness.Hold(Name);
            return ScriptedHandler.Reply(HttpStatusCode.OK, InternetBsReplies.Failure(100022, "Already registered"));
        };

        var result = await harness.Plugin.RegisterAsync(InternetBsHarness.Registration(Name), CancellationToken.None);

        Assert.Equal(PanelOperationOutcome.AlreadyApplied, result.Outcome);
        Assert.Equal(Name, result.Value?.RegistrarRef);
    }
}
