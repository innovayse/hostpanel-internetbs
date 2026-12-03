using Hostpanel.Sdk.Plugins.Registrar;

namespace Innovayse.Hostpanel.Plugins.InternetBs.Application;

/// <summary>The forwarding rules a change reads before it writes: the checked target and its rules.</summary>
/// <param name="Target">The checked account and domain.</param>
/// <param name="Rules">The rules, with full source addresses in lower case. Personal data, printed masked.</param>
internal sealed record InternetBsForwards(InternetBsTarget Target, IReadOnlyList<RegistrarEmailForwardingRule> Rules);
