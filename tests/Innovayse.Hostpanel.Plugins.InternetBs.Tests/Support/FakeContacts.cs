using Hostpanel.Sdk.Plugins.Registrar;

namespace Innovayse.Hostpanel.Plugins.InternetBs.Tests.Support;

/// <summary>Synthetic contacts. No real person, address or number.</summary>
internal static class FakeContacts
{
    /// <summary>The e-mail address of the registrant; a test asserts it never leaks.</summary>
    public const string RegistrantEmail = "registrant.person@example.com";

    /// <summary>The phone number of the registrant; a test asserts it never leaks.</summary>
    public const string RegistrantPhone = "+1.5550100";

    /// <summary>A complete registrant.</summary>
    public static readonly RegistrarContact Registrant = new(
        "Registrant",
        "Person",
        null,
        RegistrantEmail,
        RegistrantPhone,
        "1 Example Street",
        null,
        "Example City",
        "Example State",
        "00001",
        "US");

    /// <summary>Another complete contact, for a change of contacts.</summary>
    public static readonly RegistrarContact Other = new(
        "Other",
        "Owner",
        "Example Organization",
        "other.owner@example.org",
        "+1.5550199",
        "2 Example Road",
        "Suite 3",
        "Other City",
        "Other State",
        "00002",
        "US");

    /// <summary>A contact without a postal code, which the plugin refuses before anything is sent.</summary>
    public static readonly RegistrarContact Incomplete = Registrant with { PostalCode = string.Empty };
}
