using Hostpanel.Sdk.Plugins.Registrar;

namespace Innovayse.Hostpanel.Plugins.InternetBs.Application;

/// <summary>A zone as a DNS change reads it before it writes: the checked target and its records.</summary>
/// <param name="Target">The checked account and domain.</param>
/// <param name="Records">The records of the supported types, with their host relative to the zone.</param>
internal sealed record InternetBsZone(InternetBsTarget Target, IReadOnlyList<RegistrarDnsRecord> Records);
