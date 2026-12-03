using System.Globalization;
using System.Net;
using Hostpanel.Sdk.Plugins.Enums;
using Hostpanel.Sdk.Plugins.Registrar;
using Innovayse.Hostpanel.Plugins.InternetBs.Application.Interfaces;
using Innovayse.Hostpanel.Plugins.InternetBs.Domain;
using Innovayse.Hostpanel.Plugins.InternetBs.Domain.Enums;
using Innovayse.Hostpanel.Plugins.InternetBs.Infrastructure.Configuration;
using Innovayse.Hostpanel.Plugins.InternetBs.Infrastructure.Mapping;
using Microsoft.Extensions.Logging;

namespace Innovayse.Hostpanel.Plugins.InternetBs.Infrastructure;

/// <summary>
/// The Internet.bs reseller API, as the plugin calls it: builds the form fields of each command, sends it through
/// <see cref="InternetBsHttp"/> and reads the answer. A refusal with a known error code becomes a failure and is logged
/// with the command and the failure only; nothing else of a request or an answer reaches a log line.
/// </summary>
internal sealed class InternetBsApiClient : IInternetBsApi
{
    /// <summary>The HTTP layer every call goes through.</summary>
    private readonly InternetBsHttp _http;

    /// <summary>Where a refusal is recorded, by command and failure only.</summary>
    private readonly ILogger _logger;

    /// <summary>Initializes a new instance of the <see cref="InternetBsApiClient"/> class.</summary>
    /// <param name="http">The HTTP layer every call goes through.</param>
    /// <param name="logger">Where a refusal is recorded.</param>
    public InternetBsApiClient(InternetBsHttp http, ILogger logger)
    {
        _http = http;
        _logger = logger;
    }

    /// <inheritdoc/>
    public async Task<InternetBsReply<RegistrarAvailability>> CheckAsync(
        InternetBsConnection connection,
        InternetBsDomainName name,
        CancellationToken ct)
    {
        var answer = await SendAsync(connection, InternetBsCommands.Check, DomainField(name), ct);
        if (!answer.IsFailure)
        {
            return InternetBsReply<RegistrarAvailability>.Answered(InternetBsOrderReader.Availability(answer));
        }

        // The test environment answers code 100002 for a name it does not accept, also for a top level domain it does
        // not sell, so both are an invalid name.
        var failure = Classify(answer);
        return failure == InternetBsFailure.InvalidRequest
            ? InternetBsReply<RegistrarAvailability>.Answered(
                new RegistrarAvailability(false) { Reason = RegistrarAvailabilityReason.InvalidName })
            : InternetBsReply<RegistrarAvailability>.Refused(failure);
    }

    /// <inheritdoc/>
    public async Task<InternetBsReply<InternetBsDomainInfo>> GetDomainAsync(
        InternetBsConnection connection,
        InternetBsDomainName name,
        CancellationToken ct)
    {
        var answer = await SendAsync(connection, InternetBsCommands.Info, DomainField(name), ct);
        return Read(answer, accepted => InternetBsDomainReader.Read(accepted, name));
    }

    /// <inheritdoc/>
    public async Task<InternetBsReply<InternetBsReceipt>> RegisterAsync(
        InternetBsConnection connection,
        InternetBsRegistration registration,
        CancellationToken ct)
    {
        var fields = DomainField(registration.Name);
        fields.Add(new(InternetBsParameters.Period, PeriodOf(registration.Years)));
        fields.Add(new(InternetBsParameters.PrivateWhois, PrivacyOf(registration.Private)));
        if (registration.Nameservers.Count > 0)
        {
            fields.Add(new(
                InternetBsParameters.NameserverList,
                string.Join(InternetBsParameters.NameserverSeparator, registration.Nameservers)));
        }

        InternetBsContactFields.Write(fields, registration.Contacts);
        var answer = await SendAsync(connection, InternetBsCommands.Create, fields, ct);
        return Read(answer, accepted => InternetBsOrderReader.Receipt(accepted, InternetBsMembers.Expiration));
    }

    /// <inheritdoc/>
    public async Task<InternetBsReply<InternetBsReceipt>> TransferAsync(
        InternetBsConnection connection,
        InternetBsTransfer transfer,
        CancellationToken ct)
    {
        var fields = DomainField(transfer.Name);
        fields.Add(new(InternetBsParameters.TransferAuthInfo, transfer.AuthCode));
        fields.Add(new(InternetBsParameters.PrivateWhois, PrivacyOf(transfer.Private)));
        InternetBsContactFields.Write(fields, transfer.Contacts);
        var answer = await SendAsync(connection, InternetBsCommands.TransferInitiate, fields, ct);

        // A transfer always waits for the losing registrar, so the receipt is pending whatever the answer says.
        return Read(
            answer,
            accepted => InternetBsOrderReader.Receipt(accepted, InternetBsMembers.Expiration) with { Pending = true });
    }

    /// <inheritdoc/>
    public async Task<InternetBsReply<InternetBsReceipt>> RenewAsync(
        InternetBsConnection connection,
        InternetBsDomainName name,
        int years,
        CancellationToken ct)
    {
        var fields = DomainField(name);
        fields.Add(new(InternetBsParameters.Period, PeriodOf(years)));
        var answer = await SendAsync(connection, InternetBsCommands.Renew, fields, ct);
        return Read(answer, accepted => InternetBsOrderReader.Receipt(accepted, InternetBsMembers.NewExpiration));
    }

    /// <inheritdoc/>
    public Task<InternetBsReply> CancelTransferAsync(
        InternetBsConnection connection,
        InternetBsDomainName name,
        CancellationToken ct)
    {
        return ChangeAsync(connection, InternetBsCommands.TransferCancel, DomainField(name), ct);
    }

    /// <inheritdoc/>
    public Task<InternetBsReply> SetNameserversAsync(
        InternetBsConnection connection,
        InternetBsDomainName name,
        IReadOnlyList<string> nameservers,
        CancellationToken ct)
    {
        var fields = DomainField(name);
        fields.Add(new(
            InternetBsParameters.NameserverList,
            string.Join(InternetBsParameters.NameserverSeparator, nameservers)));
        return ChangeAsync(connection, InternetBsCommands.Update, fields, ct);
    }

    /// <inheritdoc/>
    public Task<InternetBsReply> SetAutoRenewAsync(
        InternetBsConnection connection,
        InternetBsDomainName name,
        bool enabled,
        CancellationToken ct)
    {
        var fields = DomainField(name);
        fields.Add(new(InternetBsParameters.AutoRenew, enabled ? InternetBsParameters.Yes : InternetBsParameters.No));
        return ChangeAsync(connection, InternetBsCommands.Update, fields, ct);
    }

    /// <inheritdoc/>
    public Task<InternetBsReply> SetLockAsync(
        InternetBsConnection connection,
        InternetBsDomainName name,
        bool enabled,
        CancellationToken ct)
    {
        var command = enabled ? InternetBsCommands.LockEnable : InternetBsCommands.LockDisable;
        return ChangeAsync(connection, command, DomainField(name), ct);
    }

    /// <inheritdoc/>
    public Task<InternetBsReply> SetPrivacyAsync(
        InternetBsConnection connection,
        InternetBsDomainName name,
        bool enabled,
        CancellationToken ct)
    {
        var fields = DomainField(name);
        if (!enabled)
        {
            return ChangeAsync(connection, InternetBsCommands.PrivacyDisable, fields, ct);
        }

        fields.Add(new(InternetBsParameters.PrivacyType, InternetBsParameters.PrivacyFull));
        return ChangeAsync(connection, InternetBsCommands.PrivacyEnable, fields, ct);
    }

    /// <inheritdoc/>
    public Task<InternetBsReply> SetContactsAsync(
        InternetBsConnection connection,
        InternetBsDomainName name,
        InternetBsRoleContacts contacts,
        CancellationToken ct)
    {
        var fields = DomainField(name);
        InternetBsContactFields.Write(fields, contacts);
        return ChangeAsync(connection, InternetBsCommands.Update, fields, ct);
    }

    /// <inheritdoc/>
    public async Task<InternetBsReply<IReadOnlyList<RegistrarDnsRecord>>> GetRecordsAsync(
        InternetBsConnection connection,
        InternetBsDomainName name,
        CancellationToken ct)
    {
        var answer = await SendAsync(connection, InternetBsCommands.RecordList, DomainField(name), ct);
        return Read(answer, accepted => InternetBsRecordMapper.Read(accepted, name));
    }

    /// <inheritdoc/>
    public Task<InternetBsReply> AddRecordAsync(
        InternetBsConnection connection,
        InternetBsDomainName name,
        RegistrarDnsRecord record,
        CancellationToken ct)
    {
        var fields = new List<KeyValuePair<string, string>>();
        InternetBsRecordMapper.WriteNew(fields, record, name);
        return ChangeAsync(connection, InternetBsCommands.RecordAdd, fields, ct);
    }

    /// <inheritdoc/>
    public Task<InternetBsReply> UpdateRecordAsync(
        InternetBsConnection connection,
        InternetBsDomainName name,
        RegistrarDnsRecord current,
        RegistrarDnsRecord updated,
        CancellationToken ct)
    {
        var fields = new List<KeyValuePair<string, string>>();
        InternetBsRecordMapper.WriteUpdate(fields, current, updated, name);
        return ChangeAsync(connection, InternetBsCommands.RecordUpdate, fields, ct);
    }

    /// <inheritdoc/>
    public Task<InternetBsReply> RemoveRecordAsync(
        InternetBsConnection connection,
        InternetBsDomainName name,
        RegistrarDnsRecord record,
        CancellationToken ct)
    {
        var fields = new List<KeyValuePair<string, string>>();
        InternetBsRecordMapper.WriteExisting(fields, record, name);
        return ChangeAsync(connection, InternetBsCommands.RecordRemove, fields, ct);
    }

    /// <inheritdoc/>
    public async Task<InternetBsReply<IReadOnlyList<RegistrarEmailForwardingRule>>> GetForwardsAsync(
        InternetBsConnection connection,
        InternetBsDomainName name,
        CancellationToken ct)
    {
        var answer = await SendAsync(connection, InternetBsCommands.ForwardList, DomainField(name), ct);
        return Read(answer, InternetBsForwardingReader.Read);
    }

    /// <inheritdoc/>
    public Task<InternetBsReply> AddForwardAsync(
        InternetBsConnection connection,
        string source,
        string destination,
        CancellationToken ct)
    {
        return ChangeAsync(connection, InternetBsCommands.ForwardAdd, RuleFields(source, destination), ct);
    }

    /// <inheritdoc/>
    public Task<InternetBsReply> UpdateForwardAsync(
        InternetBsConnection connection,
        string source,
        string destination,
        CancellationToken ct)
    {
        return ChangeAsync(connection, InternetBsCommands.ForwardUpdate, RuleFields(source, destination), ct);
    }

    /// <inheritdoc/>
    public Task<InternetBsReply> RemoveForwardAsync(
        InternetBsConnection connection,
        string source,
        CancellationToken ct)
    {
        var fields = new List<KeyValuePair<string, string>> { new(InternetBsParameters.Source, source) };
        return ChangeAsync(connection, InternetBsCommands.ForwardRemove, fields, ct);
    }

    /// <inheritdoc/>
    public async Task<InternetBsReply<IReadOnlyList<RegistrarTldPricing>>> GetPriceListAsync(
        InternetBsConnection connection,
        CancellationToken ct)
    {
        var fields = new List<KeyValuePair<string, string>>
        {
            new(InternetBsParameters.Version, InternetBsParameters.PriceListVersion),
        };
        var answer = await SendAsync(connection, InternetBsCommands.PriceList, fields, ct);
        return Read(answer, InternetBsPriceListReader.Read);
    }

    /// <inheritdoc/>
    public Task<InternetBsReply> ProbeAsync(InternetBsConnection connection, CancellationToken ct)
    {
        return ChangeAsync(connection, InternetBsCommands.Balance, [], ct);
    }

    /// <summary>Sends a call whose accepted answer carries nothing the plugin reads.</summary>
    /// <param name="connection">The account.</param>
    /// <param name="command">The command path.</param>
    /// <param name="fields">The form fields of the command.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>Accepted, or the failure.</returns>
    /// <exception cref="InternetBsUnexpectedReplyException">The answer is neither a success nor a known
    /// refusal.</exception>
    private async Task<InternetBsReply> ChangeAsync(
        InternetBsConnection connection,
        string command,
        List<KeyValuePair<string, string>> fields,
        CancellationToken ct)
    {
        var answer = await SendAsync(connection, command, fields, ct);
        if (answer.IsFailure)
        {
            return InternetBsReply.Refused(Classify(answer));
        }

        return answer.Status == InternetBsMembers.Success
            ? InternetBsReply.Accepted
            : throw answer.Unexpected("the status is neither success nor failure");
    }

    /// <summary>Reads the value of an answer, or the failure of a refused one.</summary>
    /// <typeparam name="T">The value.</typeparam>
    /// <param name="answer">The answer.</param>
    /// <param name="read">Reads the value of an accepted answer.</param>
    /// <returns>The value, or the failure.</returns>
    private InternetBsReply<T> Read<T>(InternetBsAnswer answer, Func<InternetBsAnswer, T> read)
        where T : class
    {
        return answer.IsFailure
            ? InternetBsReply<T>.Refused(Classify(answer))
            : InternetBsReply<T>.Answered(read(answer));
    }

    /// <summary>Classifies a refusal and logs it with the command and the failure only.</summary>
    /// <param name="answer">The refused answer.</param>
    /// <returns>The failure.</returns>
    private InternetBsFailure Classify(InternetBsAnswer answer)
    {
        var failure = InternetBsErrors.Classify(answer);

        // A domain the account does not hold is how every read and change learns of its absence, not a fault.
        if (failure != InternetBsFailure.NotHeld)
        {
            _logger.LogWarning("Internet.bs refused {Command}: {Failure}.", answer.Command, failure);
        }

        return failure;
    }

    /// <summary>Sends a call and parses the answer.</summary>
    /// <param name="connection">The account.</param>
    /// <param name="command">The command path.</param>
    /// <param name="fields">The form fields of the command.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The parsed answer.</returns>
    /// <exception cref="InternetBsUnexpectedReplyException">The status of the answer is not 200, or the body is not an
    /// answer.</exception>
    private async Task<InternetBsAnswer> SendAsync(
        InternetBsConnection connection,
        string command,
        List<KeyValuePair<string, string>> fields,
        CancellationToken ct)
    {
        var reply = await _http.SendAsync(connection, new InternetBsCall(command, fields), ct);

        // Internet.bs answers a refusal with 200 and a FAILURE status, so any other status is not understood.
        if (reply.Status != HttpStatusCode.OK)
        {
            throw new InternetBsUnexpectedReplyException(command, $"the HTTP status is {(int)reply.Status}");
        }

        return InternetBsAnswer.Parse(command, reply.Body);
    }

    /// <summary>Builds the form fields that name a domain.</summary>
    /// <param name="name">The domain.</param>
    /// <returns>A new list holding the field.</returns>
    private static List<KeyValuePair<string, string>> DomainField(InternetBsDomainName name)
    {
        return [new(InternetBsParameters.Domain, name.Name)];
    }

    /// <summary>Builds the form fields of a forwarding rule.</summary>
    /// <param name="source">The full source address.</param>
    /// <param name="destination">The destination address.</param>
    /// <returns>A new list holding the fields.</returns>
    private static List<KeyValuePair<string, string>> RuleFields(string source, string destination)
    {
        return [new(InternetBsParameters.Source, source), new(InternetBsParameters.Destination, destination)];
    }

    /// <summary>Writes a period of years as Internet.bs reads it.</summary>
    /// <param name="years">The years.</param>
    /// <returns>The period, such as <c>2Y</c>.</returns>
    private static string PeriodOf(int years)
    {
        return years.ToString(CultureInfo.InvariantCulture) + InternetBsParameters.YearsUnit;
    }

    /// <summary>Writes the WHOIS privacy of an order.</summary>
    /// <param name="enabled">Whether privacy is wanted.</param>
    /// <returns>Full privacy or none.</returns>
    private static string PrivacyOf(bool enabled)
    {
        return enabled ? InternetBsParameters.PrivacyFull : InternetBsParameters.PrivacyDisable;
    }
}
