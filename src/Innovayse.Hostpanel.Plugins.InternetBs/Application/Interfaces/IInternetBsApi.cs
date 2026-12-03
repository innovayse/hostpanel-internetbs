using Hostpanel.Sdk.Plugins.Registrar;
using Innovayse.Hostpanel.Plugins.InternetBs.Domain;

namespace Innovayse.Hostpanel.Plugins.InternetBs.Application.Interfaces;

/// <summary>
/// The calls the plugin makes to the Internet.bs reseller API. A refusal Internet.bs states with an error code the
/// plugin knows comes back as the <c>Failure</c> of the reply; every other answer that cannot be acted on throws.
/// </summary>
/// <remarks>
/// Every member throws <see cref="InternetBsUnavailableException"/> when Internet.bs limited the rate, failed, did not
/// answer in time or could not be reached, <see cref="InternetBsUnexpectedReplyException"/> when the answer cannot be
/// acted on, and <see cref="OperationCanceledException"/> when the caller cancelled.
/// </remarks>
internal interface IInternetBsApi
{
    /// <summary>Checks whether a name can be registered (<c>Domain/Check</c>).</summary>
    /// <param name="connection">The account.</param>
    /// <param name="name">The name.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The availability, or the refusal.</returns>
    Task<InternetBsReply<RegistrarAvailability>> CheckAsync(
        InternetBsConnection connection,
        InternetBsDomainName name,
        CancellationToken ct);

    /// <summary>Reads what the account holds for a domain (<c>Domain/Info</c>).</summary>
    /// <param name="connection">The account.</param>
    /// <param name="name">The domain.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The domain, or <c>NotHeld</c> when the account does not hold it.</returns>
    Task<InternetBsReply<InternetBsDomainInfo>> GetDomainAsync(
        InternetBsConnection connection,
        InternetBsDomainName name,
        CancellationToken ct);

    /// <summary>Registers a domain (<c>Domain/Create</c>).</summary>
    /// <param name="connection">The account.</param>
    /// <param name="registration">The registration.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>What Internet.bs confirmed, or the refusal.</returns>
    Task<InternetBsReply<InternetBsReceipt>> RegisterAsync(
        InternetBsConnection connection,
        InternetBsRegistration registration,
        CancellationToken ct);

    /// <summary>Starts an incoming transfer (<c>Domain/Transfer/Initiate</c>).</summary>
    /// <param name="connection">The account.</param>
    /// <param name="transfer">The transfer.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>What Internet.bs confirmed, or the refusal.</returns>
    Task<InternetBsReply<InternetBsReceipt>> TransferAsync(
        InternetBsConnection connection,
        InternetBsTransfer transfer,
        CancellationToken ct);

    /// <summary>Renews a domain (<c>Domain/Renew</c>).</summary>
    /// <param name="connection">The account.</param>
    /// <param name="name">The domain.</param>
    /// <param name="years">The years to add.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>What Internet.bs confirmed, with the new expiry, or the refusal.</returns>
    Task<InternetBsReply<InternetBsReceipt>> RenewAsync(
        InternetBsConnection connection,
        InternetBsDomainName name,
        int years,
        CancellationToken ct);

    /// <summary>Cancels an incoming transfer (<c>Domain/Transfer/Cancel</c>).</summary>
    /// <param name="connection">The account.</param>
    /// <param name="name">The domain.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>Accepted, or the refusal.</returns>
    Task<InternetBsReply> CancelTransferAsync(
        InternetBsConnection connection,
        InternetBsDomainName name,
        CancellationToken ct);

    /// <summary>Replaces the nameservers of a domain (<c>Domain/Update</c> with <c>Ns_list</c>).</summary>
    /// <param name="connection">The account.</param>
    /// <param name="name">The domain.</param>
    /// <param name="nameservers">The checked host names.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>Accepted, or the refusal.</returns>
    Task<InternetBsReply> SetNameserversAsync(
        InternetBsConnection connection,
        InternetBsDomainName name,
        IReadOnlyList<string> nameservers,
        CancellationToken ct);

    /// <summary>Switches automatic renewal (<c>Domain/Update</c> with <c>AutoRenew</c>).</summary>
    /// <param name="connection">The account.</param>
    /// <param name="name">The domain.</param>
    /// <param name="enabled">The wanted state.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>Accepted, or the refusal.</returns>
    Task<InternetBsReply> SetAutoRenewAsync(
        InternetBsConnection connection,
        InternetBsDomainName name,
        bool enabled,
        CancellationToken ct);

    /// <summary>Switches the registrar lock (<c>Domain/RegistrarLock/Enable</c> or <c>Disable</c>).</summary>
    /// <param name="connection">The account.</param>
    /// <param name="name">The domain.</param>
    /// <param name="enabled">The wanted state.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>Accepted, or the refusal.</returns>
    Task<InternetBsReply> SetLockAsync(
        InternetBsConnection connection,
        InternetBsDomainName name,
        bool enabled,
        CancellationToken ct);

    /// <summary>Switches WHOIS privacy (<c>Domain/PrivateWhois/Enable</c> or <c>Disable</c>).</summary>
    /// <param name="connection">The account.</param>
    /// <param name="name">The domain.</param>
    /// <param name="enabled">The wanted state; on means full privacy.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>Accepted, or the refusal.</returns>
    Task<InternetBsReply> SetPrivacyAsync(
        InternetBsConnection connection,
        InternetBsDomainName name,
        bool enabled,
        CancellationToken ct);

    /// <summary>Replaces the four contacts of a domain (<c>Domain/Update</c> with every role).</summary>
    /// <param name="connection">The account.</param>
    /// <param name="name">The domain.</param>
    /// <param name="contacts">The four contacts.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>Accepted, or the refusal.</returns>
    Task<InternetBsReply> SetContactsAsync(
        InternetBsConnection connection,
        InternetBsDomainName name,
        InternetBsRoleContacts contacts,
        CancellationToken ct);

    /// <summary>Reads the DNS records of a domain (<c>Domain/DnsRecord/List</c>).</summary>
    /// <param name="connection">The account.</param>
    /// <param name="name">The domain.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The records of the supported types, with their host relative to the zone, or the refusal.</returns>
    Task<InternetBsReply<IReadOnlyList<RegistrarDnsRecord>>> GetRecordsAsync(
        InternetBsConnection connection,
        InternetBsDomainName name,
        CancellationToken ct);

    /// <summary>Adds a DNS record (<c>Domain/DnsRecord/Add</c>).</summary>
    /// <param name="connection">The account.</param>
    /// <param name="name">The domain.</param>
    /// <param name="record">The checked record.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>Accepted, or the refusal.</returns>
    Task<InternetBsReply> AddRecordAsync(
        InternetBsConnection connection,
        InternetBsDomainName name,
        RegistrarDnsRecord record,
        CancellationToken ct);

    /// <summary>Changes the value, time to live and priority of a record (<c>Domain/DnsRecord/Update</c>).</summary>
    /// <param name="connection">The account.</param>
    /// <param name="name">The domain.</param>
    /// <param name="current">The record as it is; it names the record by type, host and value.</param>
    /// <param name="updated">The record as it should be, of the same type and host.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>Accepted, or the refusal.</returns>
    Task<InternetBsReply> UpdateRecordAsync(
        InternetBsConnection connection,
        InternetBsDomainName name,
        RegistrarDnsRecord current,
        RegistrarDnsRecord updated,
        CancellationToken ct);

    /// <summary>Removes a DNS record (<c>Domain/DnsRecord/Remove</c>).</summary>
    /// <param name="connection">The account.</param>
    /// <param name="name">The domain.</param>
    /// <param name="record">The record, named by type, host and value.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>Accepted, or the refusal; <c>Missing</c> when the record is not there.</returns>
    Task<InternetBsReply> RemoveRecordAsync(
        InternetBsConnection connection,
        InternetBsDomainName name,
        RegistrarDnsRecord record,
        CancellationToken ct);

    /// <summary>Reads the e-mail forwarding rules of a domain (<c>Domain/EmailForward/List</c>).</summary>
    /// <param name="connection">The account.</param>
    /// <param name="name">The domain.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The rules, with full source addresses in lower case, or the refusal.</returns>
    Task<InternetBsReply<IReadOnlyList<RegistrarEmailForwardingRule>>> GetForwardsAsync(
        InternetBsConnection connection,
        InternetBsDomainName name,
        CancellationToken ct);

    /// <summary>Adds an e-mail forwarding rule (<c>Domain/EmailForward/Add</c>).</summary>
    /// <param name="connection">The account.</param>
    /// <param name="source">The full source address.</param>
    /// <param name="destination">The checked destination address.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>Accepted, or the refusal.</returns>
    Task<InternetBsReply> AddForwardAsync(
        InternetBsConnection connection,
        string source,
        string destination,
        CancellationToken ct);

    /// <summary>Changes the destination of an e-mail forwarding rule (<c>Domain/EmailForward/Update</c>).</summary>
    /// <param name="connection">The account.</param>
    /// <param name="source">The full source address.</param>
    /// <param name="destination">The checked new destination address.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>Accepted, or the refusal.</returns>
    Task<InternetBsReply> UpdateForwardAsync(
        InternetBsConnection connection,
        string source,
        string destination,
        CancellationToken ct);

    /// <summary>Removes an e-mail forwarding rule (<c>Domain/EmailForward/Remove</c>).</summary>
    /// <param name="connection">The account.</param>
    /// <param name="source">The full source address.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>Accepted, or the refusal; <c>Missing</c> when the rule is not there.</returns>
    Task<InternetBsReply> RemoveForwardAsync(
        InternetBsConnection connection,
        string source,
        CancellationToken ct);

    /// <summary>Reads the price list of the account (<c>Account/PriceList/Get</c>, version 2).</summary>
    /// <param name="connection">The account.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The prices of every top level domain the list names, or the refusal.</returns>
    Task<InternetBsReply<IReadOnlyList<RegistrarTldPricing>>> GetPriceListAsync(
        InternetBsConnection connection,
        CancellationToken ct);

    /// <summary>Reads the balance of the account (<c>Account/Balance/Get</c>), to prove the credentials work.</summary>
    /// <param name="connection">The account.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>Accepted, or the refusal.</returns>
    Task<InternetBsReply> ProbeAsync(InternetBsConnection connection, CancellationToken ct);
}
