using Innovayse.Hostpanel.Plugins.InternetBs.Domain.Enums;

namespace Innovayse.Hostpanel.Plugins.InternetBs.Domain;

/// <summary>The hosts of the two Internet.bs environments, written once.</summary>
internal static class InternetBsEndpoints
{
    /// <summary>The host of the live API.</summary>
    public const string ProductionHost = "api.internet.bs";

    /// <summary>The host of the test API, which registers no real domain.</summary>
    public const string TestHost = "testapi.internet.bs";

    /// <summary>Gets the host of an environment.</summary>
    /// <param name="environment">The environment.</param>
    /// <returns>The host name.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="environment"/> is not a defined value.</exception>
    public static string HostOf(InternetBsEnvironment environment)
    {
        return environment switch
        {
            InternetBsEnvironment.Production => ProductionHost,
            InternetBsEnvironment.Test => TestHost,
            _ => throw new ArgumentOutOfRangeException(nameof(environment), environment, "Not an environment."),
        };
    }
}
