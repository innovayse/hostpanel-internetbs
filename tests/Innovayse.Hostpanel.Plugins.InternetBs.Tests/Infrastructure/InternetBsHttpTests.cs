using System.Net;
using Innovayse.Hostpanel.Plugins.InternetBs.Domain;
using Innovayse.Hostpanel.Plugins.InternetBs.Domain.Enums;
using Innovayse.Hostpanel.Plugins.InternetBs.Infrastructure;
using Innovayse.Hostpanel.Plugins.InternetBs.Tests.Support;
using Microsoft.Extensions.Time.Testing;

namespace Innovayse.Hostpanel.Plugins.InternetBs.Tests.Infrastructure;

/// <summary>The HTTP layer: the request it builds, the limits it applies and how it fails.</summary>
public sealed class InternetBsHttpTests
{
    /// <summary>A text that stands for a response body; it must never reach an exception message.</summary>
    private const string BodyMarker = "response-body-marker";

    /// <summary>Builds the HTTP layer over a scripted handler.</summary>
    /// <param name="handler">The handler.</param>
    /// <param name="time">The clock, or null for one that stands still.</param>
    /// <returns>The HTTP layer.</returns>
    private static InternetBsHttp Http(ScriptedHandler handler, FakeTimeProvider? time = null)
    {
        return new InternetBsHttp(
            new FakeTransport(handler),
            InternetBsHarness.Deadline,
            time ?? new FakeTimeProvider(InternetBsHarness.Now));
    }

    /// <summary>Builds a call of the domain info.</summary>
    /// <returns>The call.</returns>
    private static InternetBsCall Info()
    {
        return new InternetBsCall("Domain/Info", [new("Domain", "example.com")]);
    }

    /// <summary>The call is a POST to the command path with the credentials and the format in the form body.</summary>
    [Fact]
    public async Task SendAsync_Request_IsAPostWithTheCredentialsInTheBody()
    {
        var handler = ScriptedHandler.Always(HttpStatusCode.OK, "{}");

        await Http(handler).SendAsync(InternetBsHarness.CheckedConnection(), Info(), CancellationToken.None);

        var request = Assert.Single(handler.Requests);
        Assert.Equal(HttpMethod.Post, request.Method);
        Assert.Equal("api.internet.bs", request.Host);
        Assert.Equal("/Domain/Info", request.PathAndQuery);
        Assert.Equal(InternetBsHarness.ApiKey, request.Field("ApiKey"));
        Assert.Equal(InternetBsHarness.Password, request.Field("Password"));
        Assert.Equal("JSON", request.Field("ResponseFormat"));
        Assert.Equal("example.com", request.Field("Domain"));
    }

    /// <summary>Rate limiting throws as unavailable with the status and without the body.</summary>
    [Fact]
    public async Task SendAsync_RateLimited_ThrowsWithoutTheBody()
    {
        var handler = ScriptedHandler.Always(HttpStatusCode.TooManyRequests, BodyMarker);

        var thrown = await Assert.ThrowsAsync<InternetBsUnavailableException>(
            () => Http(handler).SendAsync(InternetBsHarness.CheckedConnection(), Info(), CancellationToken.None));

        Assert.Equal(InternetBsUnavailableKind.RateLimited, thrown.Kind);
        Assert.Contains("HTTP 429", thrown.Message, StringComparison.Ordinal);
        Assert.DoesNotContain(BodyMarker, thrown.Message, StringComparison.Ordinal);
    }

    /// <summary>A server error throws as unavailable with the status and without the body.</summary>
    /// <param name="status">The status.</param>
    [Theory]
    [InlineData(HttpStatusCode.InternalServerError)]
    [InlineData(HttpStatusCode.BadGateway)]
    [InlineData(HttpStatusCode.ServiceUnavailable)]
    public async Task SendAsync_ServerError_ThrowsWithoutTheBody(HttpStatusCode status)
    {
        var handler = ScriptedHandler.Always(status, BodyMarker);

        var thrown = await Assert.ThrowsAsync<InternetBsUnavailableException>(
            () => Http(handler).SendAsync(InternetBsHarness.CheckedConnection(), Info(), CancellationToken.None));

        Assert.Equal(InternetBsUnavailableKind.ServerError, thrown.Kind);
        Assert.DoesNotContain(BodyMarker, thrown.Message, StringComparison.Ordinal);
    }

    /// <summary>A call that does not finish before the deadline throws as unavailable with the timeout kind.</summary>
    [Fact]
    public async Task SendAsync_NoAnswerBeforeTheDeadline_ThrowsTimeout()
    {
        var handler = new ScriptedHandler(async (_, ct) =>
        {
            await Task.Delay(Timeout.Infinite, ct);
            return ScriptedHandler.Reply(HttpStatusCode.OK, "{}");
        });
        var time = new FakeTimeProvider(InternetBsHarness.Now);

        var http = Http(handler, time);

        var pending = http.SendAsync(InternetBsHarness.CheckedConnection(), Info(), CancellationToken.None);
        time.Advance(InternetBsHarness.Deadline);
        var thrown = await Assert.ThrowsAsync<InternetBsUnavailableException>(() => pending);

        Assert.Equal(InternetBsUnavailableKind.Timeout, thrown.Kind);
        Assert.DoesNotContain("HTTP", thrown.Message, StringComparison.Ordinal);
    }

    /// <summary>A connection that breaks throws as unreachable, without the cause, which can quote the
    /// address.</summary>
    [Fact]
    public async Task SendAsync_TransportFailure_ThrowsUnreachableWithoutTheCause()
    {
        var handler = new ScriptedHandler((_, _) => throw new HttpRequestException(InternetBsHarness.Password));

        var thrown = await Assert.ThrowsAsync<InternetBsUnavailableException>(
            () => Http(handler).SendAsync(InternetBsHarness.CheckedConnection(), Info(), CancellationToken.None));

        Assert.Equal(InternetBsUnavailableKind.Unreachable, thrown.Kind);
        Assert.Null(thrown.InnerException);
        Assert.DoesNotContain(InternetBsHarness.Password, thrown.Message, StringComparison.Ordinal);
    }

    /// <summary>An answer that came from another host, as after a redirect, is not trusted.</summary>
    [Fact]
    public async Task SendAsync_AnswerFromAnotherHost_ThrowsUnexpected()
    {
        var handler = new ScriptedHandler((_, _) =>
        {
            var response = ScriptedHandler.Reply(HttpStatusCode.OK, "{}");
            response.RequestMessage = new HttpRequestMessage(HttpMethod.Post, "https://other.example/Domain/Info");
            return Task.FromResult(response);
        });

        await Assert.ThrowsAsync<InternetBsUnexpectedReplyException>(
            () => Http(handler).SendAsync(InternetBsHarness.CheckedConnection(), Info(), CancellationToken.None));
    }

    /// <summary>The printed call shows the command and the number of fields, never their values.</summary>
    [Fact]
    public void Call_Printed_HidesItsFields()
    {
        var call = new InternetBsCall("Domain/Create", [new("Registrant_Email", FakeContacts.RegistrantEmail)]);

        Assert.DoesNotContain(FakeContacts.RegistrantEmail, call.ToString(), StringComparison.Ordinal);
        Assert.Contains("Domain/Create", call.ToString(), StringComparison.Ordinal);
    }
}
