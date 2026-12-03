using Innovayse.Hostpanel.Plugins.InternetBs.Domain;

namespace Innovayse.Hostpanel.Plugins.InternetBs.Application;

/// <summary>What an operation reads before it changes a domain: the checked target and what the account
/// holds.</summary>
/// <param name="Target">The checked account and domain.</param>
/// <param name="Info">What the account holds for the domain.</param>
internal sealed record InternetBsLoaded(InternetBsTarget Target, InternetBsDomainInfo Info);
