using Hostpanel.Sdk.Plugins.Enums;
using Innovayse.Hostpanel.Plugins.InternetBs.Domain;
using Innovayse.Hostpanel.Plugins.InternetBs.Domain.Enums;
using Innovayse.Hostpanel.Plugins.InternetBs.Infrastructure.Mapping;
using Innovayse.Hostpanel.Plugins.InternetBs.Tests.Support;

namespace Innovayse.Hostpanel.Plugins.InternetBs.Tests.Infrastructure;

/// <summary>The reading of the Internet.bs answers: error codes, the domain info, the records and the rules.</summary>
public sealed class InternetBsMappingTests
{
    /// <summary>The zone the tests read.</summary>
    private static readonly InternetBsDomainName Zone = new("zone.example");

    /// <summary>Each error code the test environment answered maps to its failure.</summary>
    /// <param name="code">The code.</param>
    /// <param name="failure">The name of the expected failure.</param>
    [Theory]
    [InlineData(107002, nameof(InternetBsFailure.AccessDenied))]
    [InlineData(100005, nameof(InternetBsFailure.NotHeld))]
    [InlineData(100017, nameof(InternetBsFailure.DomainUnavailable))]
    [InlineData(100002, nameof(InternetBsFailure.InvalidRequest))]
    [InlineData(100003, nameof(InternetBsFailure.InvalidRequest))]
    [InlineData(106003, nameof(InternetBsFailure.TransferNotAllowed))]
    [InlineData(100022, nameof(InternetBsFailure.AlreadyExists))]
    [InlineData(100023, nameof(InternetBsFailure.Missing))]
    [InlineData(104002, nameof(InternetBsFailure.Missing))]
    [InlineData(104003, nameof(InternetBsFailure.Conflict))]
    public void Classify_KnownCode_MapsToItsFailure(int code, string failure)
    {
        var answer = InternetBsAnswer.Parse("Domain/Info", InternetBsReplies.Failure(code, "text"));

        Assert.Equal(failure, InternetBsErrors.Classify(answer).ToString());
    }

    /// <summary>A rejected field of a contact role makes a parameter refusal a contact refusal.</summary>
    [Fact]
    public void Classify_ContactField_IsContactInvalid()
    {
        var answer = InternetBsAnswer.Parse(
            "Domain/Create",
            InternetBsReplies.Failure(100002, "text", "technical_countrycode"));

        Assert.Equal(InternetBsFailure.ContactInvalid, InternetBsErrors.Classify(answer));
    }

    /// <summary>An unknown code, and a refusal without a code, leave the result unknown and throw.</summary>
    [Fact]
    public void Classify_UnknownOrMissingCode_Throws()
    {
        var unknown = InternetBsAnswer.Parse("Domain/Create", InternetBsReplies.Failure(107015, "text"));
        var missing = InternetBsAnswer.Parse(
            "Domain/Update",
            """{"status":"FAILURE","message":"Unexpected error occurred!"}""");

        Assert.Throws<InternetBsUnexpectedReplyException>(() => InternetBsErrors.Classify(unknown));
        Assert.Throws<InternetBsUnexpectedReplyException>(() => InternetBsErrors.Classify(missing));
    }

    /// <summary>A body that is not JSON, or JSON without a status, is not an answer.</summary>
    /// <param name="body">The body.</param>
    [Theory]
    [InlineData("<html>gateway</html>")]
    [InlineData("""{"transactid":"x"}""")]
    [InlineData("[]")]
    [InlineData("")]
    public void Parse_NotAnAnswer_Throws(string body)
    {
        Assert.Throws<InternetBsUnexpectedReplyException>(() => InternetBsAnswer.Parse("Domain/Info", body));
    }

    /// <summary>The domain info of a transfer under way has no expiry (<c>n/a</c>) and no contacts.</summary>
    [Fact]
    public void ReadDomain_TransferUnderWay_HasNoExpiryAndNoContacts()
    {
        var body = InternetBsReplies.Info(
            Zone.Name,
            new FakeDomain { Status = "PENDING TRANSFER", Expiration = null, Contacts = null, AuthCode = null });

        var info = InternetBsDomainReader.Read(InternetBsAnswer.Parse("Domain/Info", body), Zone);

        Assert.Equal(InternetBsDomainState.PendingTransfer, info.State);
        Assert.Null(info.ExpiresAt);
        Assert.Null(info.Contacts);
        Assert.Null(info.AuthCode);
    }

    /// <summary>The domain info of a registered domain answers every member the plugin reads.</summary>
    [Fact]
    public void ReadDomain_RegisteredDomain_ReadsEveryMember()
    {
        var body = InternetBsReplies.Info(Zone.Name, new FakeDomain { AutoRenew = true, Privacy = "PARTIAL" });

        var info = InternetBsDomainReader.Read(InternetBsAnswer.Parse("Domain/Info", body), Zone);

        Assert.Equal(InternetBsDomainState.Active, info.State);
        Assert.Equal(new DateTimeOffset(2027, 11, 12, 0, 0, 0, TimeSpan.Zero), info.ExpiresAt);
        Assert.True(info.Locked);
        Assert.True(info.AutoRenew);
        Assert.True(info.Private);
        Assert.Equal(new[] { "ns1.example.net", "ns2.example.net" }, info.Nameservers);
        Assert.Equal(FakeContacts.RegistrantEmail, info.Contacts?.Billing.Email);
        Assert.DoesNotContain("Fake(Auth)Code-01", info.ToString(), StringComparison.Ordinal);
    }

    /// <summary>A state word the plugin does not know is read as pending, never as active or failed.</summary>
    /// <param name="word">The word.</param>
    /// <param name="state">The name of the expected state.</param>
    [Theory]
    [InlineData("REGISTERED", nameof(InternetBsDomainState.Active))]
    [InlineData("REGISTRAR LOCKED", nameof(InternetBsDomainState.Active))]
    [InlineData("PENDING TRANSFER", nameof(InternetBsDomainState.PendingTransfer))]
    [InlineData("registered", nameof(InternetBsDomainState.Pending))]
    [InlineData("SOMETHING NEW", nameof(InternetBsDomainState.Pending))]
    public void StateOf_Word_IsReadByExactName(string word, string state)
    {
        Assert.Equal(state, InternetBsDomainReader.StateOf(word).ToString());
    }

    /// <summary>A record without a name or of an unknown type is left out; a zone without records answers
    /// none.</summary>
    [Fact]
    public void ReadRecords_OddRecords_AreLeftOut()
    {
        const string body = """
            {"transactid":"x","status":"SUCCESS","total_records":3,"records":[
            {"name":null,"value":"1 0 \"\" \"\" \"\" .","ttl":3600,"type":"NAPTR"},
            {"name":"www.zone.example","value":"192.0.2.10","ttl":600,"type":"A"},
            {"name":"zone.example","value":"x","ttl":600,"type":"SRV"}]}
            """;

        var records = InternetBsRecordMapper.Read(InternetBsAnswer.Parse("Domain/DnsRecord/List", body), Zone);
        var none = InternetBsRecordMapper.Read(
            InternetBsAnswer.Parse("Domain/DnsRecord/List", InternetBsReplies.Records([])),
            Zone);

        var record = Assert.Single(records);
        Assert.Equal(("www", RegistrarDnsRecordType.A, 600), (record.Host, record.Type, record.Ttl));
        Assert.Empty(none);
    }

    /// <summary>The rules are read from the object keyed by position; no <c>rule</c> member means none.</summary>
    [Fact]
    public void ReadForwards_KeyedObject_ReadsEveryRule()
    {
        var body = InternetBsReplies.Forwards(new Dictionary<string, string>
        {
            ["Info@Zone.Example"] = "owner@example.org",
            ["sales@zone.example"] = "desk@example.org",
        });

        var rules = InternetBsForwardingReader.Read(InternetBsAnswer.Parse("Domain/EmailForward/List", body));
        var none = InternetBsForwardingReader.Read(
            InternetBsAnswer.Parse(
                "Domain/EmailForward/List",
                InternetBsReplies.Forwards(new Dictionary<string, string>())));

        Assert.Equal(new[] { "info@zone.example", "sales@zone.example" }, rules.Select(rule => rule.Source).ToArray());
        Assert.Empty(none);
    }

    /// <summary>A price that is not a number is not read as a guess; the whole list is refused.</summary>
    [Fact]
    public void ReadPriceList_PriceNotANumber_Throws()
    {
        const string body = """
            {"status":"SUCCESS","currency":"USD","product":[
            {"type":".example","operation":"registration","period":{"1":"call us"}}]}
            """;

        Assert.Throws<InternetBsUnexpectedReplyException>(
            () => InternetBsPriceListReader.Read(InternetBsAnswer.Parse("Account/PriceList/Get", body)));
    }
}
