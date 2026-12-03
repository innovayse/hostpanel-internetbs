namespace Innovayse.Hostpanel.Plugins.InternetBs.Application;

/// <summary>
/// The keys of the settings declared in <c>plugin.json</c>, written once. The host builds the connection of every call
/// from them; the plugin reads them itself only for the status check, which has no connection to take them from.
/// </summary>
internal static class InternetBsConfigKeys
{
    /// <summary>The API key. It arrives in the connection as the account name. Secret.</summary>
    public const string ApiKey = "api_key";

    /// <summary>The API password. It arrives in the connection as the API key. Secret.</summary>
    public const string ApiPassword = "api_password";

    /// <summary>The switch that sends every call to the test environment.</summary>
    public const string TestMode = "test_mode";

    /// <summary>The test mode switch while the admin has not saved one, as <c>plugin.json</c> declares it.</summary>
    public const bool TestModeDefault = false;
}
