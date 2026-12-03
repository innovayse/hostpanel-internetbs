using System.Globalization;
using System.Net;
using Hostpanel.Sdk.Plugins.Registrar;

namespace Innovayse.Hostpanel.Plugins.InternetBs.Tests.Support;

/// <summary>
/// An Internet.bs reseller API kept in memory behind an HTTP message handler. It holds a few domains with their DNS
/// records and forwarding rules, checks the key and the password, applies the changes it is sent and records every
/// request, so a test can ask both what the plugin answered and what it sent. Its answers and error codes are the ones
/// the test environment gave (see <see cref="InternetBsReplies"/>).
/// </summary>
internal sealed class FakeInternetBsServer : HttpMessageHandler
{
    /// <summary>The commands that change something; the reads are left out.</summary>
    private static readonly HashSet<string> ChangingCommands = new(StringComparer.Ordinal)
    {
        "Domain/Create", "Domain/Transfer/Initiate", "Domain/Transfer/Cancel", "Domain/Renew", "Domain/Update",
        "Domain/RegistrarLock/Enable", "Domain/RegistrarLock/Disable", "Domain/PrivateWhois/Enable",
        "Domain/PrivateWhois/Disable", "Domain/DnsRecord/Add", "Domain/DnsRecord/Update", "Domain/DnsRecord/Remove",
        "Domain/EmailForward/Add", "Domain/EmailForward/Update", "Domain/EmailForward/Remove",
    };

    /// <summary>The API key the fake accepts.</summary>
    private readonly string _apiKey;

    /// <summary>The API password the fake accepts.</summary>
    private readonly string _password;

    /// <summary>The domains of the account, by name.</summary>
    private readonly Dictionary<string, FakeDomain> _domains = new(StringComparer.Ordinal);

    /// <summary>Initializes a new instance of the <see cref="FakeInternetBsServer"/> class.</summary>
    /// <param name="apiKey">The API key the fake accepts.</param>
    /// <param name="password">The API password the fake accepts.</param>
    public FakeInternetBsServer(string apiKey, string password)
    {
        _apiKey = apiKey;
        _password = password;
    }

    /// <summary>Gets every request received, in order.</summary>
    public List<RecordedRequest> Requests { get; } = [];

    /// <summary>Gets the requests that change something, in order.</summary>
    public IReadOnlyList<RecordedRequest> Changes =>
        Requests.Where(request => ChangingCommands.Contains(request.Command)).ToList();

    /// <summary>Gets the names registered elsewhere: the check answers unavailable and a registration code
    /// 100017.</summary>
    public HashSet<string> TakenNames { get; } = new(StringComparer.Ordinal);

    /// <summary>Gets the names sold at a premium price.</summary>
    public HashSet<string> PremiumNames { get; } = new(StringComparer.Ordinal);

    /// <summary>Gets the names a transfer is refused for with code 106003.</summary>
    public HashSet<string> LockedElsewhere { get; } = new(StringComparer.Ordinal);

    /// <summary>Gets or sets a function that may answer a request itself; it returns null to let the fake
    /// answer.</summary>
    public Func<RecordedRequest, HttpResponseMessage?>? Interceptor { get; set; }

    /// <summary>
    /// Gets or sets a test that picks the requests whose answer is lost: the fake applies the request and then breaks
    /// the connection, as a network that drops the answer would.
    /// </summary>
    public Func<RecordedRequest, bool>? LoseAnswerWhen { get; set; }

    /// <summary>Gets the number of registrations the fake carried out.</summary>
    public int Registrations { get; private set; }

    /// <summary>Puts a domain in the account.</summary>
    /// <param name="name">The domain name.</param>
    /// <param name="domain">The domain.</param>
    public void AddDomain(string name, FakeDomain domain)
    {
        _domains[name] = domain;
    }

    /// <summary>Gets a domain of the account.</summary>
    /// <param name="name">The domain name.</param>
    /// <returns>The domain.</returns>
    public FakeDomain DomainOf(string name)
    {
        return _domains[name];
    }

    /// <summary>Tells whether the account holds a domain.</summary>
    /// <param name="name">The domain name.</param>
    /// <returns>True when it does.</returns>
    public bool Holds(string name)
    {
        return _domains.ContainsKey(name);
    }

    /// <inheritdoc/>
    protected override async Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request,
        CancellationToken cancellationToken)
    {
        var recorded = await RecordedRequest.ReadAsync(request, cancellationToken);
        Requests.Add(recorded);
        var response = Interceptor?.Invoke(recorded) ?? Reply(Answer(recorded));
        if (LoseAnswerWhen?.Invoke(recorded) == true)
        {
            throw new HttpRequestException("The connection was reset after the request was applied.");
        }

        response.RequestMessage = request;
        return response;
    }

    /// <summary>Builds an answer with status 200, as Internet.bs answers both a success and a refusal.</summary>
    /// <param name="body">The JSON body.</param>
    /// <returns>The response.</returns>
    private static HttpResponseMessage Reply(string body)
    {
        return ScriptedHandler.Reply(HttpStatusCode.OK, body);
    }

    /// <summary>Answers one request.</summary>
    /// <param name="request">The request.</param>
    /// <returns>The JSON body.</returns>
    private string Answer(RecordedRequest request)
    {
        if (request.Method != HttpMethod.Post
            || request.Field("ApiKey") != _apiKey
            || request.Field("Password") != _password)
        {
            return InternetBsReplies.Failure(107002, "Invalid API key and/or Password");
        }

        return request.Command switch
        {
            "Domain/Check" => Check(request),
            "Domain/Create" => Create(request),
            "Domain/Transfer/Initiate" => Transfer(request),
            "Account/PriceList/Get" => InternetBsReplies.PriceList(),
            "Account/Balance/Get" => InternetBsReplies.Balance(),
            _ => WithDomain(request),
        };
    }

    /// <summary>Answers a command on a domain of the account, or refuses it with code 100005.</summary>
    /// <param name="request">The request.</param>
    /// <returns>The JSON body.</returns>
    private string WithDomain(RecordedRequest request)
    {
        var name = DomainNameOf(request);
        if (name is null || !_domains.TryGetValue(name, out var domain))
        {
            return InternetBsReplies.Failure(100005, "Permission denied! permission is not granted.");
        }

        switch (request.Command)
        {
            case "Domain/Info":
                return InternetBsReplies.Info(name, domain);
            case "Domain/Renew":
                var years = YearsOf(request);
                domain.Expiration = (domain.Expiration ?? new DateOnly(2026, 11, 12)).AddYears(years);
                return InternetBsReplies.Renewed(name, domain.Expiration.Value);
            case "Domain/Transfer/Cancel":
                // The answer of Info after a cancel is not known from the test environment; the fake shows a word the
                // plugin reads as neither active nor under way.
                domain.Status = "TRANSFER CANCELLED";
                return InternetBsReplies.Success();
            case "Domain/Update":
                return Update(request, domain);
            case "Domain/RegistrarLock/Enable":
            case "Domain/RegistrarLock/Disable":
                domain.Locked = request.Command.EndsWith("Enable", StringComparison.Ordinal);
                return InternetBsReplies.Success();
            case "Domain/PrivateWhois/Enable":
                domain.Privacy = request.Field("type") ?? "FULL";
                return InternetBsReplies.Success();
            case "Domain/PrivateWhois/Disable":
                domain.Privacy = "DISABLED";
                return InternetBsReplies.Success();
            case "Domain/DnsRecord/List":
                return InternetBsReplies.Records(domain.Records);
            case "Domain/DnsRecord/Add":
                return AddRecord(request, domain);
            case "Domain/DnsRecord/Update":
                return UpdateRecord(request, domain);
            case "Domain/DnsRecord/Remove":
                return RemoveRecord(request, domain);
            case "Domain/EmailForward/List":
                return InternetBsReplies.Forwards(domain.Forwards);
            case "Domain/EmailForward/Add":
                return AddForward(request, domain);
            case "Domain/EmailForward/Update":
            case "Domain/EmailForward/Remove":
                return ChangeForward(request, domain);
            default:
                return InternetBsReplies.Failure(107013, "API command does not exist!");
        }
    }

    /// <summary>Finds the domain a request names, directly or through a record name or a forwarding source.</summary>
    /// <param name="request">The request.</param>
    /// <returns>The domain name, or null when the request names none.</returns>
    private string? DomainNameOf(RecordedRequest request)
    {
        if (request.Field("Domain") is { } domain)
        {
            return domain;
        }

        if (request.Field("Source") is { } source && source.Contains('@', StringComparison.Ordinal))
        {
            return source[(source.IndexOf('@', StringComparison.Ordinal) + 1)..];
        }

        var recordName = request.Field("FullRecordName");
        return recordName is null
            ? null
            : _domains.Keys.FirstOrDefault(
                name => recordName == name || recordName.EndsWith("." + name, StringComparison.Ordinal));
    }

    /// <summary>Answers <c>Domain/Check</c>.</summary>
    /// <param name="request">The request.</param>
    /// <returns>The JSON body.</returns>
    private string Check(RecordedRequest request)
    {
        var name = request.Field("Domain") ?? string.Empty;
        if (name.EndsWith(".invalid", StringComparison.Ordinal))
        {
            return InternetBsReplies.Failure(100002, "Invalid value for parameter \"domain\"!");
        }

        var taken = TakenNames.Contains(name) || _domains.ContainsKey(name);
        return InternetBsReplies.Check(name, !taken, PremiumNames.Contains(name));
    }

    /// <summary>Answers <c>Domain/Create</c>, as the test environment did, also for a name the account holds.</summary>
    /// <param name="request">The request.</param>
    /// <returns>The JSON body.</returns>
    private string Create(RecordedRequest request)
    {
        var name = request.Field("Domain") ?? string.Empty;
        if (TakenNames.Contains(name) || _domains.ContainsKey(name))
        {
            return InternetBsReplies.Failure(100017, "Domain is not available for registration");
        }

        if (request.Field("Registrant_Email") is null)
        {
            return InternetBsReplies.Failure(100003, "Required parameter missing!", "registrant_email");
        }

        var years = YearsOf(request);
        var domain = new FakeDomain
        {
            Expiration = new DateOnly(2026, 11, 12).AddYears(years),
            Privacy = request.Field("privateWhois") == "FULL" ? "FULL" : "DISABLED",
            Contacts = ContactsOf(request),
        };
        if (request.Field("Ns_list") is { } servers)
        {
            domain.Nameservers.Clear();
            domain.Nameservers.AddRange(servers.Split(','));
        }

        _domains[name] = domain;
        Registrations++;
        return InternetBsReplies.Created(name, domain.Expiration.Value);
    }

    /// <summary>Answers <c>Domain/Transfer/Initiate</c>: the domain enters the account as a transfer under
    /// way.</summary>
    /// <param name="request">The request.</param>
    /// <returns>The JSON body.</returns>
    private string Transfer(RecordedRequest request)
    {
        var name = request.Field("Domain") ?? string.Empty;
        if (LockedElsewhere.Contains(name))
        {
            return InternetBsReplies.Failure(106003, "Transfer operation not available for this domain!");
        }

        _domains[name] = new FakeDomain
        {
            Status = "PENDING TRANSFER",
            Expiration = null,
            Contacts = null,
            AuthCode = null,
            Locked = false,
        };
        return InternetBsReplies.Success();
    }

    /// <summary>Answers <c>Domain/Update</c>: nameservers, automatic renewal or contacts.</summary>
    /// <param name="request">The request.</param>
    /// <param name="domain">The domain.</param>
    /// <returns>The JSON body.</returns>
    private static string Update(RecordedRequest request, FakeDomain domain)
    {
        if (request.Field("Ns_list") is { } servers)
        {
            domain.Nameservers.Clear();
            domain.Nameservers.AddRange(servers.Split(','));
        }

        if (request.Field("AutoRenew") is { } autoRenew)
        {
            domain.AutoRenew = autoRenew == "YES";
        }

        if (request.Field("Registrant_Email") is not null)
        {
            domain.Contacts = ContactsOf(request);
        }

        return InternetBsReplies.Success();
    }

    /// <summary>Answers <c>Domain/DnsRecord/Add</c>.</summary>
    /// <param name="request">The request.</param>
    /// <param name="domain">The domain.</param>
    /// <returns>The JSON body.</returns>
    private static string AddRecord(RecordedRequest request, FakeDomain domain)
    {
        var record = new FakeRecord(
            request.Field("FullRecordName") ?? string.Empty,
            request.Field("Type") ?? string.Empty,
            request.Field("Value") ?? string.Empty,
            int.Parse(request.Field("Ttl") ?? "3600", CultureInfo.InvariantCulture),
            request.Field("Priority") is { } priority
                ? int.Parse(priority, CultureInfo.InvariantCulture)
                : null);
        if (domain.Records.Any(held => held.Name == record.Name && held.Type == record.Type
            && held.Value == record.Value))
        {
            return InternetBsReplies.Failure(100022, "already exists!");
        }

        domain.Records.Add(record);
        return InternetBsReplies.Success();
    }

    /// <summary>Answers <c>Domain/DnsRecord/Update</c>.</summary>
    /// <param name="request">The request.</param>
    /// <param name="domain">The domain.</param>
    /// <returns>The JSON body.</returns>
    private static string UpdateRecord(RecordedRequest request, FakeDomain domain)
    {
        var index = domain.Records.FindIndex(held => held.Name == request.Field("FullRecordName")
            && held.Type == request.Field("Type") && held.Value == request.Field("CurrentValue"));
        if (index < 0)
        {
            return InternetBsReplies.Failure(104002, "DNS record not found");
        }

        var held = domain.Records[index];
        domain.Records[index] = held with
        {
            Value = request.Field("NewValue") ?? held.Value,
            Ttl = request.Field("NewTtl") is { } ttl
                ? int.Parse(ttl, CultureInfo.InvariantCulture)
                : held.Ttl,
            Priority = request.Field("NewPriority") is { } priority
                ? int.Parse(priority, CultureInfo.InvariantCulture)
                : held.Priority,
        };
        return InternetBsReplies.Success();
    }

    /// <summary>Answers <c>Domain/DnsRecord/Remove</c>.</summary>
    /// <param name="request">The request.</param>
    /// <param name="domain">The domain.</param>
    /// <returns>The JSON body.</returns>
    private static string RemoveRecord(RecordedRequest request, FakeDomain domain)
    {
        var removed = domain.Records.RemoveAll(held => held.Name == request.Field("FullRecordName")
            && held.Type == request.Field("Type") && held.Value == request.Field("Value"));
        return removed == 0 ? InternetBsReplies.Failure(104002, "DNS record not found") : InternetBsReplies.Success();
    }

    /// <summary>Answers <c>Domain/EmailForward/Add</c>.</summary>
    /// <param name="request">The request.</param>
    /// <param name="domain">The domain.</param>
    /// <returns>The JSON body.</returns>
    private static string AddForward(RecordedRequest request, FakeDomain domain)
    {
        var source = request.Field("Source") ?? string.Empty;
        if (domain.Forwards.ContainsKey(source))
        {
            return InternetBsReplies.Failure(100022, "already exists!");
        }

        domain.Forwards[source] = request.Field("Destination") ?? string.Empty;
        return InternetBsReplies.Success();
    }

    /// <summary>Answers <c>Domain/EmailForward/Update</c> and <c>Domain/EmailForward/Remove</c>.</summary>
    /// <param name="request">The request.</param>
    /// <param name="domain">The domain.</param>
    /// <returns>The JSON body.</returns>
    private static string ChangeForward(RecordedRequest request, FakeDomain domain)
    {
        var source = request.Field("Source") ?? string.Empty;
        if (!domain.Forwards.ContainsKey(source))
        {
            return InternetBsReplies.Failure(100023, "does not exist!");
        }

        if (request.Command.EndsWith("Remove", StringComparison.Ordinal))
        {
            domain.Forwards.Remove(source);
        }
        else
        {
            domain.Forwards[source] = request.Field("Destination") ?? string.Empty;
        }

        return InternetBsReplies.Success();
    }

    /// <summary>Reads the period of a registration or a renewal, such as <c>2Y</c>.</summary>
    /// <param name="request">The request.</param>
    /// <returns>The years; one when the period is missing.</returns>
    private static int YearsOf(RecordedRequest request)
    {
        return int.Parse(request.Field("Period")?.TrimEnd('Y') ?? "1", CultureInfo.InvariantCulture);
    }

    /// <summary>Reads the four contacts of a registration or an update.</summary>
    /// <param name="request">The request.</param>
    /// <returns>The contacts, registrant first.</returns>
    private static RegistrarContact[] ContactsOf(RecordedRequest request)
    {
        return new[] { "Registrant_", "Admin_", "Technical_", "Billing_" }.Select(prefix => new RegistrarContact(
            request.Field(prefix + "FirstName") ?? string.Empty,
            request.Field(prefix + "LastName") ?? string.Empty,
            request.Field(prefix + "Organization"),
            request.Field(prefix + "Email") ?? string.Empty,
            request.Field(prefix + "PhoneNumber") ?? string.Empty,
            request.Field(prefix + "Street") ?? string.Empty,
            request.Field(prefix + "Street2"),
            request.Field(prefix + "City") ?? string.Empty,
            request.Field(prefix + "State") ?? string.Empty,
            request.Field(prefix + "PostalCode") ?? string.Empty,
            request.Field(prefix + "CountryCode") ?? string.Empty)).ToArray();
    }
}
