using Hostpanel.Sdk.Plugins.Enums;
using Hostpanel.Sdk.Plugins.Lifecycle;
using Hostpanel.Sdk.Plugins.Provisioning;

namespace Innovayse.Hostpanel.Plugins.InternetBs.Application;

/// <summary>
/// Turns the answer of the connection test into the report the admin sees on the Integrations page. A detail never
/// carries the key, the password or a word Internet.bs wrote.
/// </summary>
internal static class InternetBsStatusReports
{
    /// <summary>Says the production account works.</summary>
    public const string Live = "Connected to the Internet.bs production API.";

    /// <summary>Says the test account works.</summary>
    public const string TestEnvironment =
        "Connected to the Internet.bs test environment, where no real domain is registered and the account is shared "
        + "with every other tester. Switch test mode off to sell domains.";

    /// <summary>Says the key or the password is missing or unusable.</summary>
    public const string NotConfigured = "The API key or the API password is not saved, or it is not usable.";

    /// <summary>Says Internet.bs refused the credentials.</summary>
    public const string AccessDenied =
        "Internet.bs refused the API key and password. Check that they belong to the environment the test mode "
        + "selects.";

    /// <summary>Says Internet.bs gave no usable answer.</summary>
    public const string Unreachable = "Internet.bs could not be reached or gave an answer the plugin cannot read.";

    /// <summary>Builds the report of a connection test.</summary>
    /// <param name="test">The answer of the connection test.</param>
    /// <param name="testMode">Whether the test ran against the test environment.</param>
    /// <returns>Healthy for a production account that works, degraded for the test environment, otherwise
    /// unavailable.</returns>
    public static PluginStatusReport From(PanelConnectionTestResult test, bool testMode)
    {
        return test.Outcome switch
        {
            PanelConnectionOutcome.Connected => testMode
                ? new PluginStatusReport(PluginHealth.Degraded, TestEnvironment)
                : new PluginStatusReport(PluginHealth.Healthy, Live),
            PanelConnectionOutcome.NotConfigured => new PluginStatusReport(PluginHealth.Unavailable, NotConfigured),
            PanelConnectionOutcome.AuthenticationFailed =>
                new PluginStatusReport(PluginHealth.Unavailable, AccessDenied),
            _ => new PluginStatusReport(PluginHealth.Unavailable, Unreachable),
        };
    }
}
