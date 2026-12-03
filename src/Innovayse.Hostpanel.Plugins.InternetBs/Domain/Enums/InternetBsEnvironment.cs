namespace Innovayse.Hostpanel.Plugins.InternetBs.Domain.Enums;

/// <summary>The Internet.bs environment a call goes to.</summary>
internal enum InternetBsEnvironment
{
    /// <summary>The live API, which registers real domains and charges the account.</summary>
    Production = 1,

    /// <summary>The test API, which registers no real domain.</summary>
    Test = 2,
}
