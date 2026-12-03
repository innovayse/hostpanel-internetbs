namespace Innovayse.Hostpanel.Plugins.InternetBs.Infrastructure.Configuration;

/// <summary>The names of the form fields the plugin sends, and the fixed values it sends in them.</summary>
internal static class InternetBsParameters
{
    /// <summary>The API key of the account. Secret.</summary>
    public const string ApiKey = "ApiKey";

    /// <summary>The API password of the account. Secret.</summary>
    public const string Password = "Password";

    /// <summary>The format of the answer.</summary>
    public const string ResponseFormat = "ResponseFormat";

    /// <summary>The value of <see cref="ResponseFormat"/>: a JSON answer.</summary>
    public const string Json = "JSON";

    /// <summary>The domain a command acts on.</summary>
    public const string Domain = "Domain";

    /// <summary>The period of a registration or a renewal, written as the years followed by <c>Y</c>.</summary>
    public const string Period = "Period";

    /// <summary>The unit letter of <see cref="Period"/>.</summary>
    public const string YearsUnit = "Y";

    /// <summary>The nameservers, comma separated.</summary>
    public const string NameserverList = "Ns_list";

    /// <summary>The separator of <see cref="NameserverList"/>.</summary>
    public const string NameserverSeparator = ",";

    /// <summary>The WHOIS privacy of a registration or a transfer.</summary>
    public const string PrivateWhois = "privateWhois";

    /// <summary>The kind of privacy <c>Domain/PrivateWhois/Enable</c> switches on.</summary>
    public const string PrivacyType = "type";

    /// <summary>Full WHOIS privacy, the value of <see cref="PrivateWhois"/> and <see cref="PrivacyType"/>.</summary>
    public const string PrivacyFull = "FULL";

    /// <summary>No WHOIS privacy, the value of <see cref="PrivateWhois"/>.</summary>
    public const string PrivacyDisable = "DISABLE";

    /// <summary>The authorization code of a transfer. Secret.</summary>
    public const string TransferAuthInfo = "transferAuthInfo";

    /// <summary>The automatic renewal switch of <c>Domain/Update</c>.</summary>
    public const string AutoRenew = "AutoRenew";

    /// <summary>The value of a switch that is on.</summary>
    public const string Yes = "YES";

    /// <summary>The value of a switch that is off.</summary>
    public const string No = "NO";

    /// <summary>The prefix of the registrant fields.</summary>
    public const string Registrant = "Registrant_";

    /// <summary>The prefix of the administrative contact fields.</summary>
    public const string Admin = "Admin_";

    /// <summary>The prefix of the technical contact fields.</summary>
    public const string Technical = "Technical_";

    /// <summary>The prefix of the billing contact fields.</summary>
    public const string Billing = "Billing_";

    /// <summary>The first name of a contact, after its role prefix.</summary>
    public const string FirstName = "FirstName";

    /// <summary>The last name of a contact, after its role prefix.</summary>
    public const string LastName = "LastName";

    /// <summary>The organization of a contact, after its role prefix.</summary>
    public const string Organization = "Organization";

    /// <summary>The e-mail address of a contact, after its role prefix.</summary>
    public const string Email = "Email";

    /// <summary>The phone number of a contact, in the form <c>+1.5555550100</c>, after its role prefix.</summary>
    public const string PhoneNumber = "PhoneNumber";

    /// <summary>The first street line of a contact, after its role prefix.</summary>
    public const string Street = "Street";

    /// <summary>The second street line of a contact, after its role prefix.</summary>
    public const string Street2 = "Street2";

    /// <summary>The city of a contact, after its role prefix.</summary>
    public const string City = "City";

    /// <summary>The state or province of a contact, after its role prefix.</summary>
    public const string State = "State";

    /// <summary>The two letter country code of a contact, after its role prefix.</summary>
    public const string CountryCode = "CountryCode";

    /// <summary>The postal code of a contact, after its role prefix.</summary>
    public const string PostalCode = "PostalCode";

    /// <summary>The full name of a DNS record, such as <c>www.example.com</c>.</summary>
    public const string FullRecordName = "FullRecordName";

    /// <summary>The type of a DNS record.</summary>
    public const string Type = "Type";

    /// <summary>The value of a DNS record that is added or removed.</summary>
    public const string Value = "Value";

    /// <summary>The time to live of a DNS record that is added, in seconds.</summary>
    public const string Ttl = "Ttl";

    /// <summary>The priority of a mail record that is added.</summary>
    public const string Priority = "Priority";

    /// <summary>The value that names the DNS record an update changes.</summary>
    public const string CurrentValue = "CurrentValue";

    /// <summary>The new value of a DNS record.</summary>
    public const string NewValue = "NewValue";

    /// <summary>The new time to live of a DNS record, in seconds.</summary>
    public const string NewTtl = "NewTtl";

    /// <summary>The new priority of a mail record.</summary>
    public const string NewPriority = "NewPriority";

    /// <summary>The source address of a forwarding rule.</summary>
    public const string Source = "Source";

    /// <summary>The destination address of a forwarding rule.</summary>
    public const string Destination = "Destination";

    /// <summary>The version of the price list.</summary>
    public const string Version = "version";

    /// <summary>The version of the price list the plugin reads: one entry per top level domain and operation.</summary>
    public const string PriceListVersion = "2";
}
