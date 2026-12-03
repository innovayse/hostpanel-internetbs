using System.Net;
using Hostpanel.Sdk.Plugins.Registrar;
using Innovayse.Hostpanel.Plugins.InternetBs.Domain;
using Innovayse.Hostpanel.Plugins.InternetBs.Tests.Support;

namespace Innovayse.Hostpanel.Plugins.InternetBs.Tests.Application;

/// <summary>
/// The key and the password travel in every request, so they must never reach an address, a log line, an exception
/// message or a printed record; neither must an authorization code or the personal data of a contact.
/// </summary>
public sealed class InternetBsSecretHandlingTests
{
    /// <summary>The credentials, the code and the contact never stand in a request address; they go in the form
    /// body.</summary>
    [Fact]
    public async Task EveryRequest_CarriesSecretsOnlyInTheFormBody()
    {
        var harness = new InternetBsHarness();
        harness.Hold("held.example");

        await harness.Plugin.RegisterAsync(InternetBsHarness.Registration("new.example"), CancellationToken.None);
        await harness.Plugin.TransferAsync(
            new RegistrarTransferContext(
                InternetBsHarness.Connection(),
                "incoming.example",
                "Auth-Code-0003",
                false,
                FakeContacts.Registrant),
            CancellationToken.None);
        await harness.Plugin.GetEppCodeAsync(InternetBsHarness.ContextOf("held.example"), CancellationToken.None);

        Assert.All(harness.Server.Requests, request =>
        {
            Assert.Equal(HttpMethod.Post, request.Method);
            Assert.Equal(InternetBsHarness.ApiKey, request.Field("ApiKey"));
            Assert.Equal(InternetBsHarness.Password, request.Field("Password"));
            foreach (var secret in new[]
            {
                InternetBsHarness.ApiKey, InternetBsHarness.Password, "Auth-Code-0003", FakeContacts.RegistrantEmail,
            })
            {
                Assert.DoesNotContain(secret, request.PathAndQuery, StringComparison.Ordinal);
                Assert.DoesNotContain(Uri.EscapeDataString(secret), request.PathAndQuery, StringComparison.Ordinal);
            }
        });
    }

    /// <summary>
    /// A failure that echoes the sent values in its message and details never brings them into a log line or an
    /// exception message.
    /// </summary>
    [Fact]
    public async Task Refusal_EchoingTheSentValues_LeaksNothing()
    {
        var harness = new InternetBsHarness();
        var echo = InternetBsHarness.Password + " " + FakeContacts.RegistrantEmail + " " + FakeContacts.RegistrantPhone;
        harness.Server.Interceptor = request => request.Command switch
        {
            "Domain/Create" => ScriptedHandler.Reply(
                HttpStatusCode.OK,
                InternetBsReplies.Failure(100002, echo, "registrant_email")),
            "Domain/Transfer/Initiate" => ScriptedHandler.Reply(
                HttpStatusCode.OK,
                InternetBsReplies.Failure(999999, echo)),
            _ => null,
        };

        await harness.Plugin.RegisterAsync(InternetBsHarness.Registration("new.example"), CancellationToken.None);
        var thrown = await Assert.ThrowsAsync<InternetBsUnexpectedReplyException>(() => harness.Plugin.TransferAsync(
            new RegistrarTransferContext(
                InternetBsHarness.Connection(),
                "incoming.example",
                "Auth-Code-0004",
                false,
                FakeContacts.Registrant),
            CancellationToken.None));

        foreach (var secret in new[] { InternetBsHarness.Password, FakeContacts.RegistrantEmail, "Auth-Code-0004" })
        {
            Assert.DoesNotContain(secret, thrown.Message, StringComparison.Ordinal);
            Assert.All(
                harness.Logger.Entries,
                entry => Assert.DoesNotContain(secret, entry.Message, StringComparison.Ordinal));
        }
    }

    /// <summary>An exception of an unreachable Internet.bs names the command only, without the request.</summary>
    [Fact]
    public async Task Unavailable_ExceptionMessage_HoldsNoSecret()
    {
        var harness = new InternetBsHarness();
        harness.Server.Interceptor = _ => ScriptedHandler.Reply(
            HttpStatusCode.ServiceUnavailable,
            InternetBsHarness.Password);

        var thrown = await Assert.ThrowsAsync<InternetBsUnavailableException>(
            () => harness.Plugin.GetEppCodeAsync(InternetBsHarness.ContextOf("held.example"), CancellationToken.None));

        Assert.Contains("Domain/Info", thrown.Message, StringComparison.Ordinal);
        Assert.DoesNotContain(InternetBsHarness.Password, thrown.Message, StringComparison.Ordinal);
        Assert.DoesNotContain(InternetBsHarness.ApiKey, thrown.Message, StringComparison.Ordinal);
    }

    /// <summary>The printed results and the checked connection hide the secrets they hold.</summary>
    [Fact]
    public async Task PrintedRecords_HideTheSecrets()
    {
        var harness = new InternetBsHarness();
        harness.Hold("held.example");

        var code = await harness.Plugin.GetEppCodeAsync(
            InternetBsHarness.ContextOf("held.example"),
            CancellationToken.None);
        var contact = await harness.Plugin.GetContactAsync(
            InternetBsHarness.ContextOf("held.example"),
            CancellationToken.None);

        RegistrarContract.AssertHidesSecrets(code, "Fake(Auth)Code-01");
        RegistrarContract.AssertHidesSecrets(contact, FakeContacts.RegistrantEmail, FakeContacts.RegistrantPhone);
        RegistrarContract.AssertHidesSecrets(
            InternetBsHarness.CheckedConnection(),
            InternetBsHarness.ApiKey,
            InternetBsHarness.Password);
    }
}
