using System.Globalization;
using System.Text.Json.Nodes;
using Hostpanel.Sdk.Plugins.Registrar;

namespace Innovayse.Hostpanel.Plugins.InternetBs.Tests.Support;

/// <summary>
/// The answers of Internet.bs, in the shape the test environment answered them on 2026-12-02 (members, nesting, words
/// and codes copied; every value synthetic). The comments name the command whose answer each one copies.
/// </summary>
internal static class InternetBsReplies
{
    /// <summary>The format of a date in an answer.</summary>
    private const string DateFormat = "yyyy/MM/dd";

    /// <summary>A made-up transaction id; every answer carries one.</summary>
    private const string TransactionId = "0123456789abcdef0123456789abcdef";

    /// <summary>A refusal: <c>{"transactid":..,"status":"FAILURE","message":..,"code":..}</c>.</summary>
    /// <param name="code">The error code.</param>
    /// <param name="message">The message; the plugin must never read it.</param>
    /// <param name="fields">The rejected fields, as the <c>details</c> list names them, or none.</param>
    /// <returns>The body.</returns>
    public static string Failure(int code, string message, params string[] fields)
    {
        var answer = new JsonObject
        {
            ["transactid"] = TransactionId,
            ["status"] = "FAILURE",
            ["message"] = message,
            ["code"] = code,
        };
        if (fields.Length > 0)
        {
            var details = new JsonArray();
            foreach (var field in fields)
            {
                details.Add(new JsonObject { ["field"] = field, ["val"] = message, ["error"] = message });
            }

            answer["details"] = details;
        }

        return answer.ToJsonString();
    }

    /// <summary>An accepted change: <c>{"transactid":..,"status":"SUCCESS"}</c>.</summary>
    /// <returns>The body.</returns>
    public static string Success()
    {
        return new JsonObject { ["transactid"] = TransactionId, ["status"] = "SUCCESS" }.ToJsonString();
    }

    /// <summary>The answer of <c>Domain/Check</c>.</summary>
    /// <param name="domain">The name.</param>
    /// <param name="available">Whether it can be registered.</param>
    /// <param name="premium">Whether it is sold at a premium price.</param>
    /// <returns>The body.</returns>
    public static string Check(string domain, bool available, bool premium)
    {
        return new JsonObject
        {
            ["transactid"] = TransactionId,
            ["status"] = available ? "AVAILABLE" : "UNAVAILABLE",
            ["domain"] = domain,
            ["minregperiod"] = "1Y",
            ["maxregperiod"] = "10Y",
            ["registrarlockallowed"] = "YES",
            ["privatewhoisallowed"] = "YES",
            ["realtimeregistration"] = "YES",
            ["price"] = new JsonObject { ["ispremium"] = premium ? "YES" : "NO" },
        }.ToJsonString();
    }

    /// <summary>The answer of <c>Domain/Info</c> for a domain of the account.</summary>
    /// <param name="name">The domain name.</param>
    /// <param name="domain">The domain.</param>
    /// <returns>The body.</returns>
    public static string Info(string name, FakeDomain domain)
    {
        var expiry = domain.Expiration is { } date ? Date(date) : "n/a";
        var answer = new JsonObject
        {
            ["transactid"] = TransactionId,
            ["status"] = "SUCCESS",
            ["domain"] = name,
            ["expirationdate"] = expiry,
            ["registrationdate"] = "2026/11/12",
            ["paiduntil"] = expiry,
            ["registrarlock"] = domain.Locked ? "ENABLED" : "DISABLED",
            ["autorenew"] = domain.AutoRenew ? "YES" : "NO",
            ["privatewhois"] = domain.Privacy,
            ["whoisprivacy"] = domain.Privacy == "DISABLED" ? "off" : "on",
            ["domainstatus"] = domain.Status,
        };
        if (domain.Contacts is { } contacts)
        {
            answer["contacts"] = new JsonObject
            {
                ["billing"] = Contact(contacts[3]),
                ["technical"] = Contact(contacts[2]),
                ["admin"] = Contact(contacts[1]),
                ["registrant"] = Contact(contacts[0]),
                ["privatewhois"] = domain.Privacy == "DISABLED" ? 0 : 1,
            };
            answer["nameserver"] = new JsonArray(domain.Nameservers.Select(server => (JsonNode?)server).ToArray());
        }

        if (domain.AuthCode is { } code)
        {
            answer["transferauthinfo"] = code;
        }

        answer["dnssec"] = "disabled";
        answer["price"] = new JsonObject { ["ispremium"] = "NO" };
        return answer.ToJsonString();
    }

    /// <summary>The answer of <c>Domain/Create</c>.</summary>
    /// <param name="domain">The domain.</param>
    /// <param name="expiration">The expiry.</param>
    /// <returns>The body.</returns>
    public static string Created(string domain, DateOnly expiration)
    {
        return Order("expiration", domain, expiration, "REGISTRAR LOCKED");
    }

    /// <summary>The answer of <c>Domain/Renew</c>.</summary>
    /// <param name="domain">The domain.</param>
    /// <param name="expiration">The new expiry.</param>
    /// <returns>The body.</returns>
    public static string Renewed(string domain, DateOnly expiration)
    {
        return Order("newexpiration", domain, expiration, null);
    }

    /// <summary>The answer of <c>Domain/DnsRecord/List</c>; a zone with no record answers no <c>records</c>
    /// member.</summary>
    /// <param name="records">The records.</param>
    /// <returns>The body.</returns>
    public static string Records(IReadOnlyList<FakeRecord> records)
    {
        var answer = new JsonObject
        {
            ["transactid"] = TransactionId,
            ["status"] = "SUCCESS",
            ["total_records"] = records.Count,
        };
        if (records.Count > 0)
        {
            var list = new JsonArray();
            foreach (var record in records)
            {
                var item = new JsonObject { ["name"] = record.Name, ["value"] = record.Value, ["ttl"] = record.Ttl };
                if (record.Priority is { } priority)
                {
                    item["priority"] = priority;
                }

                item["type"] = record.Type;
                list.Add(item);
            }

            answer["records"] = list;
        }

        return answer.ToJsonString();
    }

    /// <summary>
    /// The answer of <c>Domain/EmailForward/List</c>: the rules as an object keyed by a position number, and no
    /// <c>rule</c> member at all for none.
    /// </summary>
    /// <param name="rules">The rules, source to destination.</param>
    /// <returns>The body.</returns>
    public static string Forwards(IReadOnlyDictionary<string, string> rules)
    {
        var answer = new JsonObject { ["transactid"] = TransactionId, ["total_rules"] = rules.Count };
        if (rules.Count > 0)
        {
            var list = new JsonObject();
            var position = 1;
            foreach (var (source, destination) in rules)
            {
                list[position.ToString(CultureInfo.InvariantCulture)] =
                    new JsonObject { ["source"] = source, ["destination"] = destination };
                position++;
            }

            answer["rule"] = list;
        }

        answer["status"] = "SUCCESS";
        return answer.ToJsonString();
    }

    /// <summary>
    /// The answer of <c>Account/PriceList/Get</c> with <c>version=2</c>: an entry without prices, two top level domains
    /// and a product that is not a domain.
    /// </summary>
    /// <returns>The body.</returns>
    public static string PriceList()
    {
        return """
            {"transactid":"0123456789abcdef0123456789abcdef","status":"SUCCESS","currency":"USD","pricelevel":"Level",
            "product":[{"type":".0","operation":"renewal"},
            {"type":".example","operation":"registration","period":{"1":"13.43","2":"13.43"}},
            {"type":".example","operation":"renewal","period":{"1":"15.11","2":"15.11"}},
            {"type":".example","operation":"transfer","period":{"1":"15.11"}},
            {"type":".example","operation":"restore","period":{"1":"48.73"}},
            {"type":"Second Factor","operation":"Second Factor","period":{"1":"0.00"}},
            {"type":".Test","operation":"registration","period":{"1":"29.65"}}]}
            """;
    }

    /// <summary>The answer of <c>Account/Balance/Get</c>.</summary>
    /// <returns>The body.</returns>
    public static string Balance()
    {
        return """
            {"transactid":"0123456789abcdef0123456789abcdef","status":"SUCCESS",
            "balance":[{"currency":"USD","amount":1000.019999980926513671875}]}
            """;
    }

    /// <summary>Builds the answer of an order.</summary>
    /// <param name="expiryMember">The member of the product that holds the expiry.</param>
    /// <param name="domain">The domain.</param>
    /// <param name="expiration">The expiry.</param>
    /// <param name="domainStatus">The state word of the product, or null for none.</param>
    /// <returns>The body.</returns>
    private static string Order(string expiryMember, string domain, DateOnly expiration, string? domainStatus)
    {
        var product = new JsonObject { ["price"] = "11.30", ["status"] = "SUCCESS", ["domain"] = domain };
        if (domainStatus is not null)
        {
            product["domainstatus"] = domainStatus;
        }

        product[expiryMember] = Date(expiration);
        product["paiduntil"] = Date(expiration);
        return new JsonObject
        {
            ["transactid"] = TransactionId,
            ["status"] = "SUCCESS",
            ["currency"] = "USD",
            ["price"] = "11.30",
            ["product"] = new JsonArray(product),
        }.ToJsonString();
    }

    /// <summary>Builds the object of one contact.</summary>
    /// <param name="contact">The contact.</param>
    /// <returns>The object.</returns>
    private static JsonObject Contact(RegistrarContact contact)
    {
        return new JsonObject
        {
            ["firstname"] = contact.FirstName,
            ["lastname"] = contact.LastName,
            ["organization"] = contact.Organization ?? string.Empty,
            ["email"] = contact.Email,
            ["phonenumber"] = contact.Phone,
            ["countrycode"] = contact.Country,
            ["state"] = contact.State,
            ["city"] = contact.City,
            ["street"] = contact.Address1,
            ["street2"] = contact.Address2 ?? string.Empty,
            ["postalcode"] = contact.PostalCode,
            ["gdpr-name-disclose"] = "N",
        };
    }

    /// <summary>Writes a date as an answer does.</summary>
    /// <param name="date">The date.</param>
    /// <returns>The text.</returns>
    private static string Date(DateOnly date)
    {
        return date.ToString(DateFormat, CultureInfo.InvariantCulture);
    }
}
