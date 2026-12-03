using Hostpanel.Sdk.Plugins.Registrar;
using Innovayse.Hostpanel.Plugins.InternetBs.Application;
using Innovayse.Hostpanel.Plugins.InternetBs.Domain;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Time.Testing;

namespace Innovayse.Hostpanel.Plugins.InternetBs.Tests.Support;

/// <summary>
/// The plugin wired to a fake Internet.bs exactly as the host wires it, with a clock the test moves, and the
/// connection, domains and contexts the tests need. Nothing here is mocked: the plugin and its client are real.
/// </summary>
internal sealed class InternetBsHarness
{
    /// <summary>The API key of the account the fake accepts. Made up.</summary>
    public const string ApiKey = "FakeApiKey0001";

    /// <summary>The API password of the account the fake accepts. Made up, with characters a form must
    /// encode.</summary>
    public const string Password = "Fake&Pass=word+01";

    /// <summary>The moment the clock of the plugin shows.</summary>
    public static readonly DateTimeOffset Now = new(2026, 11, 12, 10, 0, 0, TimeSpan.Zero);

    /// <summary>The longest a call may take in the harness; the clock must be advanced past it to miss it.</summary>
    public static readonly TimeSpan Deadline = TimeSpan.FromSeconds(60);

    /// <summary>Initializes a new instance of the <see cref="InternetBsHarness"/> class.</summary>
    /// <param name="settings">The saved settings the configuration carries, or null for none.</param>
    public InternetBsHarness(IReadOnlyDictionary<string, string?>? settings = null)
    {
        Time = new FakeTimeProvider(Now);
        Server = new FakeInternetBsServer(ApiKey, Password);
        Logger = new RecordingLogger<InternetBsRegistrarPlugin>();
        Plugin = new InternetBsRegistrarPlugin(
            new ConfigurationBuilder().AddInMemoryCollection(Saved(settings)).Build(),
            Logger,
            new FakeTransport(Server),
            Deadline,
            Time);
    }

    /// <summary>Keys the saved settings the way the host stores them, <c>integration:{plugin id}:{key}</c>.</summary>
    /// <param name="settings">The settings by their field keys, or null for none.</param>
    /// <returns>The settings by their configuration keys.</returns>
    private static Dictionary<string, string?> Saved(IReadOnlyDictionary<string, string?>? settings)
    {
        return (settings ?? new Dictionary<string, string?>())
            .ToDictionary(
                pair => "integration:" + InternetBsRegistrarPlugin.PluginId + ":" + pair.Key,
                pair => pair.Value);
    }

    /// <summary>Gets the clock of the plugin, which shows <see cref="Now"/> until a test advances it.</summary>
    public FakeTimeProvider Time { get; }

    /// <summary>Gets the fake Internet.bs.</summary>
    public FakeInternetBsServer Server { get; }

    /// <summary>Gets the logger the plugin writes to.</summary>
    public RecordingLogger<InternetBsRegistrarPlugin> Logger { get; }

    /// <summary>Gets the plugin under test.</summary>
    public InternetBsRegistrarPlugin Plugin { get; }

    /// <summary>Builds the account the way the host hands it over.</summary>
    /// <param name="testMode">Whether the test environment was asked for.</param>
    /// <returns>The connection.</returns>
    public static RegistrarConnection Connection(bool testMode = false)
    {
        return new RegistrarConnection(ApiKey, Password, null, null, testMode);
    }

    /// <summary>Builds the account in the checked form the client works with.</summary>
    /// <param name="testMode">Whether the test environment was asked for.</param>
    /// <returns>The checked connection.</returns>
    /// <exception cref="InvalidOperationException">The test account is not usable, which would be a fault of the
    /// test.</exception>
    public static InternetBsConnection CheckedConnection(bool testMode = false)
    {
        return InternetBsConnection.TryCreate(Connection(testMode))
            ?? throw new InvalidOperationException("The test account is not usable.");
    }

    /// <summary>Builds a domain the way the host names it.</summary>
    /// <param name="name">The domain name.</param>
    /// <returns>The domain, with the name as its reference.</returns>
    public static RegistrarDomain DomainOf(string name)
    {
        return new RegistrarDomain(name, name);
    }

    /// <summary>Builds the context of an operation on one domain.</summary>
    /// <param name="name">The domain name.</param>
    /// <returns>The context.</returns>
    public static RegistrarDomainContext ContextOf(string name)
    {
        return new RegistrarDomainContext(Connection(), DomainOf(name));
    }

    /// <summary>Builds a registration of one year, with the registrant for every role.</summary>
    /// <param name="name">The domain name.</param>
    /// <returns>The context.</returns>
    public static RegistrarRegisterContext Registration(string name)
    {
        return new RegistrarRegisterContext(
            Connection(),
            name,
            1,
            false,
            false,
            ["ns1.example.net", "ns2.example.net"],
            FakeContacts.Registrant);
    }

    /// <summary>Puts a domain in the account.</summary>
    /// <param name="name">The domain name.</param>
    /// <param name="setup">Changes the domain before it is stored, or null.</param>
    /// <returns>The domain, which the test may change further.</returns>
    public FakeDomain Hold(string name, Action<FakeDomain>? setup = null)
    {
        var domain = new FakeDomain();
        setup?.Invoke(domain);
        Server.AddDomain(name, domain);
        return domain;
    }
}
