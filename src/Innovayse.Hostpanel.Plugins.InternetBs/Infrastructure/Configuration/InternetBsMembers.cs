namespace Innovayse.Hostpanel.Plugins.InternetBs.Infrastructure.Configuration;

/// <summary>The names of the members of an Internet.bs answer the plugin reads, and the words it compares them
/// with.</summary>
internal static class InternetBsMembers
{
    /// <summary>The outcome word of every answer.</summary>
    public const string Status = "status";

    /// <summary>The numeric error code of a refused call.</summary>
    public const string Code = "code";

    /// <summary>The list of rejected fields of a refused call; only their <see cref="Field"/> is read.</summary>
    public const string Details = "details";

    /// <summary>The name of a rejected field, such as <c>registrant_email</c>.</summary>
    public const string Field = "field";

    /// <summary>The outcome of a call that was accepted.</summary>
    public const string Success = "SUCCESS";

    /// <summary>The outcome of a call that was refused.</summary>
    public const string Failure = "FAILURE";

    /// <summary>The outcome of an order that Internet.bs is still working on.</summary>
    public const string Pending = "PENDING";

    /// <summary>The availability check outcome of a name that can be registered.</summary>
    public const string Available = "AVAILABLE";

    /// <summary>The availability check outcome of a name that cannot be registered.</summary>
    public const string Unavailable = "UNAVAILABLE";

    /// <summary>The price block of an availability check.</summary>
    public const string Price = "price";

    /// <summary>Whether a name is sold at a premium price, <c>YES</c> or <c>NO</c>.</summary>
    public const string IsPremium = "ispremium";

    /// <summary>The value of a switch that is on.</summary>
    public const string Yes = "YES";

    /// <summary>The state word of a domain, such as <c>REGISTERED</c>.</summary>
    public const string DomainStatus = "domainstatus";

    /// <summary>The state word of a registered domain.</summary>
    public const string Registered = "REGISTERED";

    /// <summary>The state word of a registered domain whose registrar lock is on.</summary>
    public const string RegistrarLocked = "REGISTRAR LOCKED";

    /// <summary>The state word of a domain whose incoming transfer is under way.</summary>
    public const string PendingTransfer = "PENDING TRANSFER";

    /// <summary>The expiry of a domain, written <c>yyyy/MM/dd</c> or <c>n/a</c>.</summary>
    public const string ExpirationDate = "expirationdate";

    /// <summary>The registrar lock of a domain, <c>ENABLED</c> or <c>DISABLED</c>.</summary>
    public const string RegistrarLock = "registrarlock";

    /// <summary>The value of a lock that is on.</summary>
    public const string Enabled = "ENABLED";

    /// <summary>The automatic renewal of a domain, <c>YES</c> or <c>NO</c>.</summary>
    public const string AutoRenew = "autorenew";

    /// <summary>The WHOIS privacy of a domain, <c>FULL</c>, <c>PARTIAL</c> or <c>DISABLED</c>.</summary>
    public const string PrivateWhois = "privatewhois";

    /// <summary>The value of <see cref="PrivateWhois"/> with privacy off.</summary>
    public const string PrivacyDisabled = "DISABLED";

    /// <summary>The nameservers of a domain.</summary>
    public const string Nameserver = "nameserver";

    /// <summary>The contacts of a domain, by role.</summary>
    public const string Contacts = "contacts";

    /// <summary>The registrant role of <see cref="Contacts"/>.</summary>
    public const string Registrant = "registrant";

    /// <summary>The administrative role of <see cref="Contacts"/>.</summary>
    public const string Admin = "admin";

    /// <summary>The technical role of <see cref="Contacts"/>.</summary>
    public const string Technical = "technical";

    /// <summary>The billing role of <see cref="Contacts"/>.</summary>
    public const string Billing = "billing";

    /// <summary>The first name of a contact.</summary>
    public const string FirstName = "firstname";

    /// <summary>The last name of a contact.</summary>
    public const string LastName = "lastname";

    /// <summary>The organization of a contact.</summary>
    public const string Organization = "organization";

    /// <summary>The e-mail address of a contact.</summary>
    public const string Email = "email";

    /// <summary>The phone number of a contact.</summary>
    public const string PhoneNumber = "phonenumber";

    /// <summary>The first street line of a contact.</summary>
    public const string Street = "street";

    /// <summary>The second street line of a contact.</summary>
    public const string Street2 = "street2";

    /// <summary>The city of a contact.</summary>
    public const string City = "city";

    /// <summary>The state of a contact.</summary>
    public const string State = "state";

    /// <summary>The postal code of a contact.</summary>
    public const string PostalCode = "postalcode";

    /// <summary>The two letter country code of a contact.</summary>
    public const string CountryCode = "countrycode";

    /// <summary>The authorization code of a domain. Secret.</summary>
    public const string TransferAuthInfo = "transferauthinfo";

    /// <summary>The products of an order; the first one is the domain.</summary>
    public const string Product = "product";

    /// <summary>The expiry of a registration, in <see cref="Product"/>.</summary>
    public const string Expiration = "expiration";

    /// <summary>The expiry after a renewal, in <see cref="Product"/>.</summary>
    public const string NewExpiration = "newexpiration";

    /// <summary>The DNS records of a domain.</summary>
    public const string Records = "records";

    /// <summary>The full name of a DNS record; null for a record without one.</summary>
    public const string Name = "name";

    /// <summary>The value of a DNS record.</summary>
    public const string Value = "value";

    /// <summary>The time to live of a DNS record, a number.</summary>
    public const string Ttl = "ttl";

    /// <summary>The priority of a DNS record, a number.</summary>
    public const string Priority = "priority";

    /// <summary>The type of a DNS record.</summary>
    public const string Type = "type";

    /// <summary>The forwarding rules of a domain, an object keyed by a position number.</summary>
    public const string Rule = "rule";

    /// <summary>The source address of a forwarding rule.</summary>
    public const string Source = "source";

    /// <summary>The destination address of a forwarding rule.</summary>
    public const string Destination = "destination";

    /// <summary>The currency of the price list.</summary>
    public const string Currency = "currency";

    /// <summary>The operation of a price list entry.</summary>
    public const string Operation = "operation";

    /// <summary>The prices of a price list entry, by number of years.</summary>
    public const string Period = "period";

    /// <summary>The price list operation of a registration.</summary>
    public const string Registration = "registration";

    /// <summary>The price list operation of a renewal.</summary>
    public const string Renewal = "renewal";

    /// <summary>The price list operation of a transfer.</summary>
    public const string Transfer = "transfer";
}
