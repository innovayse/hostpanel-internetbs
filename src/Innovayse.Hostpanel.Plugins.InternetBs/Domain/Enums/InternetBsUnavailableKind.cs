namespace Innovayse.Hostpanel.Plugins.InternetBs.Domain.Enums;

/// <summary>Why Internet.bs gave no answer the plugin can act on.</summary>
internal enum InternetBsUnavailableKind
{
    /// <summary>Internet.bs limited the rate of the calls (429).</summary>
    RateLimited = 1,

    /// <summary>Internet.bs failed to serve the call (5xx).</summary>
    ServerError = 2,

    /// <summary>The answer did not finish before the deadline.</summary>
    Timeout = 3,

    /// <summary>The transport could not reach Internet.bs.</summary>
    Unreachable = 4,
}
