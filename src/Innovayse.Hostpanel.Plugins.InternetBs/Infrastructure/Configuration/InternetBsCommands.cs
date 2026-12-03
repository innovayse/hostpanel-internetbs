namespace Innovayse.Hostpanel.Plugins.InternetBs.Infrastructure.Configuration;

/// <summary>
/// The command paths of the Internet.bs reseller API the plugin calls, relative to the address of the environment. Each
/// was called in the test environment and answered as the README describes.
/// </summary>
internal static class InternetBsCommands
{
    /// <summary>Checks whether a name can be registered.</summary>
    public const string Check = "Domain/Check";

    /// <summary>Reads a domain of the account: state, expiry, lock, renewal, privacy, nameservers, contacts,
    /// code.</summary>
    public const string Info = "Domain/Info";

    /// <summary>Registers a domain.</summary>
    public const string Create = "Domain/Create";

    /// <summary>Starts an incoming transfer.</summary>
    public const string TransferInitiate = "Domain/Transfer/Initiate";

    /// <summary>Cancels an incoming transfer.</summary>
    public const string TransferCancel = "Domain/Transfer/Cancel";

    /// <summary>Renews a domain.</summary>
    public const string Renew = "Domain/Renew";

    /// <summary>Changes the nameservers, the automatic renewal or the contacts of a domain.</summary>
    public const string Update = "Domain/Update";

    /// <summary>Switches the registrar lock on.</summary>
    public const string LockEnable = "Domain/RegistrarLock/Enable";

    /// <summary>Switches the registrar lock off.</summary>
    public const string LockDisable = "Domain/RegistrarLock/Disable";

    /// <summary>Switches WHOIS privacy on.</summary>
    public const string PrivacyEnable = "Domain/PrivateWhois/Enable";

    /// <summary>Switches WHOIS privacy off.</summary>
    public const string PrivacyDisable = "Domain/PrivateWhois/Disable";

    /// <summary>Lists the DNS records of a domain.</summary>
    public const string RecordList = "Domain/DnsRecord/List";

    /// <summary>Adds a DNS record.</summary>
    public const string RecordAdd = "Domain/DnsRecord/Add";

    /// <summary>Changes the value, time to live and priority of a DNS record.</summary>
    public const string RecordUpdate = "Domain/DnsRecord/Update";

    /// <summary>Removes a DNS record.</summary>
    public const string RecordRemove = "Domain/DnsRecord/Remove";

    /// <summary>Lists the e-mail forwarding rules of a domain.</summary>
    public const string ForwardList = "Domain/EmailForward/List";

    /// <summary>Adds an e-mail forwarding rule.</summary>
    public const string ForwardAdd = "Domain/EmailForward/Add";

    /// <summary>Changes the destination of an e-mail forwarding rule.</summary>
    public const string ForwardUpdate = "Domain/EmailForward/Update";

    /// <summary>Removes an e-mail forwarding rule.</summary>
    public const string ForwardRemove = "Domain/EmailForward/Remove";

    /// <summary>Reads the price list of the account.</summary>
    public const string PriceList = "Account/PriceList/Get";

    /// <summary>Reads the balance of the account; the connection test.</summary>
    public const string Balance = "Account/Balance/Get";
}
