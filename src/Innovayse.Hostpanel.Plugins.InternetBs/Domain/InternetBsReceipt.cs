namespace Innovayse.Hostpanel.Plugins.InternetBs.Domain;

/// <summary>What Internet.bs confirmed for a registration, a transfer or a renewal it accepted.</summary>
/// <param name="ExpiresAt">The expiry the answer names, at midnight UTC, or null when it names none.</param>
/// <param name="Pending">Whether Internet.bs is still working on the order, so the host must poll it.</param>
internal sealed record InternetBsReceipt(DateTimeOffset? ExpiresAt, bool Pending);
