using System.Text.Json;
using Hostpanel.Sdk.Plugins.Registrar;
using Innovayse.Hostpanel.Plugins.InternetBs.Domain;
using Innovayse.Hostpanel.Plugins.InternetBs.Infrastructure.Configuration;

namespace Innovayse.Hostpanel.Plugins.InternetBs.Infrastructure.Mapping;

/// <summary>Writes the contacts of a domain as form fields, and reads them back from the domain info.</summary>
internal static class InternetBsContactFields
{
    /// <summary>Adds the fields of the four contacts, each role with its own prefix.</summary>
    /// <param name="fields">The form fields of the call.</param>
    /// <param name="contacts">The four contacts.</param>
    public static void Write(List<KeyValuePair<string, string>> fields, InternetBsRoleContacts contacts)
    {
        Write(fields, InternetBsParameters.Registrant, contacts.Registrant);
        Write(fields, InternetBsParameters.Admin, contacts.Admin);
        Write(fields, InternetBsParameters.Technical, contacts.Technical);
        Write(fields, InternetBsParameters.Billing, contacts.Billing);
    }

    /// <summary>Reads the four contacts of the domain info.</summary>
    /// <param name="contacts">The <c>contacts</c> object of the answer.</param>
    /// <returns>The four contacts, or null when a role is missing.</returns>
    public static InternetBsRoleContacts? Read(JsonElement contacts)
    {
        var registrant = ReadOne(contacts, InternetBsMembers.Registrant);
        var admin = ReadOne(contacts, InternetBsMembers.Admin);
        var technical = ReadOne(contacts, InternetBsMembers.Technical);
        var billing = ReadOne(contacts, InternetBsMembers.Billing);
        return registrant is null || admin is null || technical is null || billing is null
            ? null
            : new InternetBsRoleContacts(registrant, admin, technical, billing);
    }

    /// <summary>Adds the fields of one contact. An empty organization or second street line is not sent.</summary>
    /// <param name="fields">The form fields of the call.</param>
    /// <param name="prefix">The prefix of the role, such as <c>Registrant_</c>.</param>
    /// <param name="contact">The contact.</param>
    private static void Write(List<KeyValuePair<string, string>> fields, string prefix, RegistrarContact contact)
    {
        Add(fields, prefix + InternetBsParameters.FirstName, contact.FirstName);
        Add(fields, prefix + InternetBsParameters.LastName, contact.LastName);
        Add(fields, prefix + InternetBsParameters.Organization, contact.Organization);
        Add(fields, prefix + InternetBsParameters.Email, contact.Email);
        Add(fields, prefix + InternetBsParameters.PhoneNumber, InternetBsPhone.Format(contact));
        Add(fields, prefix + InternetBsParameters.Street, contact.Address1);
        Add(fields, prefix + InternetBsParameters.Street2, contact.Address2);
        Add(fields, prefix + InternetBsParameters.City, contact.City);
        Add(fields, prefix + InternetBsParameters.State, contact.State);
        Add(fields, prefix + InternetBsParameters.CountryCode, contact.Country.Trim().ToUpperInvariant());
        Add(fields, prefix + InternetBsParameters.PostalCode, contact.PostalCode);
    }

    /// <summary>Adds one field, trimmed, when it holds text.</summary>
    /// <param name="fields">The form fields of the call.</param>
    /// <param name="name">The field name.</param>
    /// <param name="value">The value, or null.</param>
    private static void Add(List<KeyValuePair<string, string>> fields, string name, string? value)
    {
        if (!string.IsNullOrWhiteSpace(value))
        {
            fields.Add(new KeyValuePair<string, string>(name, value.Trim()));
        }
    }

    /// <summary>Reads the contact of one role.</summary>
    /// <param name="contacts">The <c>contacts</c> object.</param>
    /// <param name="role">The role member, such as <c>registrant</c>.</param>
    /// <returns>The contact, or null when the role is missing.</returns>
    private static RegistrarContact? ReadOne(JsonElement contacts, string role)
    {
        if (InternetBsAnswer.Member(contacts, role, JsonValueKind.Object) is not { } contact)
        {
            return null;
        }

        return new RegistrarContact(
            Text(contact, InternetBsMembers.FirstName),
            Text(contact, InternetBsMembers.LastName),
            Optional(contact, InternetBsMembers.Organization),
            Text(contact, InternetBsMembers.Email),
            Text(contact, InternetBsMembers.PhoneNumber),
            Text(contact, InternetBsMembers.Street),
            Optional(contact, InternetBsMembers.Street2),
            Text(contact, InternetBsMembers.City),
            Text(contact, InternetBsMembers.State),
            Text(contact, InternetBsMembers.PostalCode),
            Text(contact, InternetBsMembers.CountryCode));
    }

    /// <summary>Reads a text member, empty when it is missing.</summary>
    /// <param name="contact">The contact object.</param>
    /// <param name="name">The member name.</param>
    /// <returns>The text.</returns>
    private static string Text(JsonElement contact, string name)
    {
        return InternetBsAnswer.Text(contact, name) ?? string.Empty;
    }

    /// <summary>Reads a text member that may be empty, which means none.</summary>
    /// <param name="contact">The contact object.</param>
    /// <param name="name">The member name.</param>
    /// <returns>The text, or null when it is missing or empty.</returns>
    private static string? Optional(JsonElement contact, string name)
    {
        return InternetBsAnswer.Text(contact, name) is { Length: > 0 } text ? text : null;
    }
}
