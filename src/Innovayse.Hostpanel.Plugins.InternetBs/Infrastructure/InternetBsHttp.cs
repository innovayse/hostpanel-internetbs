using System.Net;
using System.Net.Http.Headers;
using System.Text;
using Hostpanel.Sdk.Plugins.Enums;
using Hostpanel.Sdk.Plugins.Http;
using Hostpanel.Sdk.Plugins.Provisioning;
using Innovayse.Hostpanel.Plugins.InternetBs.Domain;
using Innovayse.Hostpanel.Plugins.InternetBs.Domain.Enums;
using Innovayse.Hostpanel.Plugins.InternetBs.Infrastructure.Configuration;

namespace Innovayse.Hostpanel.Plugins.InternetBs.Infrastructure;

/// <summary>
/// Sends a call over the host's transport and reads the answer within limits. Every request is built here, so the key
/// and the password go in the form body of a POST and nowhere else, and the address is the environment's own.
/// </summary>
/// <remarks>
/// <para>
/// Internet.bs takes its credentials as request parameters. The API accepts GET and POST; the plugin always sends a
/// POST with a form body, so the key, the password and the personal data of a contact never stand in a request address,
/// which proxies, the host's own diagnostics and the server keep in their logs.
/// </para>
/// <para>
/// The whole call, from the first byte sent to the last byte read, runs under one deadline, and an answer longer than
/// <see cref="InternetBsLimits.MaxResponseBytes"/>, announced or read, is not read to the end. An answer that did not
/// come from the host, scheme and port of the environment, for example after a redirect, is not trusted. Rate limiting
/// (429), a server error (5xx), a missed deadline and a transport failure leave the result unknown, so they throw;
/// nothing here retries, because the host retries an operation and every operation reads the state first.
/// </para>
/// </remarks>
internal sealed class InternetBsHttp
{
    /// <summary>The media type of the answer the plugin asks for.</summary>
    private const string JsonMediaType = "application/json";

    /// <summary>The host's transport, the only way the plugin reaches Internet.bs.</summary>
    private readonly IPanelTransport _transport;

    /// <summary>The bounded send and read the SDK provides, on the clock the deadline runs on.</summary>
    private readonly PluginHttp _http;

    /// <summary>The longest a whole call may take.</summary>
    private readonly TimeSpan _deadline;

    /// <summary>The clock the deadline runs on, so a test can move it.</summary>
    private readonly TimeProvider _time;

    /// <summary>Initializes a new instance of the <see cref="InternetBsHttp"/> class.</summary>
    /// <param name="transport">The host's transport.</param>
    /// <param name="deadline">The longest a whole call may take.</param>
    /// <param name="time">The clock the deadline runs on.</param>
    public InternetBsHttp(IPanelTransport transport, TimeSpan deadline, TimeProvider time)
    {
        _transport = transport;
        _http = new PluginHttp(time);
        _deadline = deadline;
        _time = time;
    }

    /// <summary>Sends a call and reads the answer.</summary>
    /// <param name="connection">The account; its key and password go in the form body.</param>
    /// <param name="call">The call.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The status and the body of an answer that is not rate limiting and not a server error.</returns>
    /// <exception cref="InternetBsUnavailableException"> Internet.bs limited the rate, failed, could not be reached,
    /// broke off the answer, or did not finish the answer before the deadline. The cause of a transport failure is not
    /// kept. </exception>
    /// <exception cref="InternetBsUnexpectedReplyException"> The answer is longer than the limit, or did not come from
    /// the host, scheme and port of the environment. </exception>
    /// <exception cref="OperationCanceledException">The caller cancelled.</exception>
    public async Task<InternetBsHttpReply> SendAsync(
        InternetBsConnection connection,
        InternetBsCall call,
        CancellationToken ct)
    {
        var started = _time.GetTimestamp();
        try
        {
            // The client is not disposed: the host owns the connection pool behind it.
            var client = _transport.CreateClient();
            using var request = Build(connection, call);
            using var response = await _http.SendAsync(client, request, Remaining(started), ct);
            PluginHttp.EnsureFinalHost(response, connection.BaseUri);
            if (response.StatusCode == HttpStatusCode.TooManyRequests)
            {
                throw new InternetBsUnavailableException(
                    call.Command,
                    InternetBsUnavailableKind.RateLimited,
                    (int)response.StatusCode);
            }

            if ((int)response.StatusCode >= (int)HttpStatusCode.InternalServerError)
            {
                throw new InternetBsUnavailableException(
                    call.Command,
                    InternetBsUnavailableKind.ServerError,
                    (int)response.StatusCode);
            }

            var bytes = await _http.ReadBoundedAsync(
                response,
                InternetBsLimits.MaxResponseBytes,
                Remaining(started),
                ct);
            return new InternetBsHttpReply(response.StatusCode, Encoding.UTF8.GetString(bytes));
        }
        catch (PluginHttpException exception)
        {
            throw Translate(exception, call.Command);
        }
    }

    /// <summary>Works out how much of the deadline of the call is left.</summary>
    /// <param name="started">The timestamp of the clock when the call began.</param>
    /// <returns>The time left, at least one tick, so a spent deadline fails the next step as a timeout.</returns>
    private TimeSpan Remaining(long started)
    {
        var left = _deadline - _time.GetElapsedTime(started);
        return left > TimeSpan.Zero ? left : TimeSpan.FromTicks(1);
    }

    /// <summary>Maps the fault of the SDK's HTTP helper to the plugin's own error, in this one place.</summary>
    /// <param name="exception">The fault; its message has no address, query or header.</param>
    /// <param name="command">The command path.</param>
    /// <returns>The exception to throw, without the fault as its cause.</returns>
    private static Exception Translate(PluginHttpException exception, string command)
    {
        return exception.Fault switch
        {
            PluginHttpFault.TooLarge => new InternetBsUnexpectedReplyException(
                command,
                "the answer is longer than the limit"),
            PluginHttpFault.UnexpectedHost => new InternetBsUnexpectedReplyException(
                command,
                "the answer did not come from the API host"),
            PluginHttpFault.TimedOut => new InternetBsUnavailableException(
                command,
                InternetBsUnavailableKind.Timeout,
                null),
            _ => new InternetBsUnavailableException(command, InternetBsUnavailableKind.Unreachable, null),
        };
    }

    /// <summary>Builds the request of a call: a POST to the command path with the credentials in the form
    /// body.</summary>
    /// <param name="connection">The account.</param>
    /// <param name="call">The call.</param>
    /// <returns>The request, which the caller disposes.</returns>
    private static HttpRequestMessage Build(InternetBsConnection connection, InternetBsCall call)
    {
        var fields = new List<KeyValuePair<string, string>>
        {
            new(InternetBsParameters.ApiKey, connection.ApiKey),
            new(InternetBsParameters.Password, connection.Password),
            new(InternetBsParameters.ResponseFormat, InternetBsParameters.Json),
        };
        fields.AddRange(call.Parameters);
        var request = new HttpRequestMessage(HttpMethod.Post, new Uri(connection.BaseUri, call.Command))
        {
            Content = new FormUrlEncodedContent(fields),
        };
        request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue(JsonMediaType));
        return request;
    }
}
