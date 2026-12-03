namespace Innovayse.Hostpanel.Plugins.InternetBs.Domain.Enums;

/// <summary>Where a domain the account holds stands, read from the <c>domainstatus</c> word of the domain
/// info.</summary>
internal enum InternetBsDomainState
{
    /// <summary>The domain is registered in the account (<c>REGISTERED</c> or <c>REGISTRAR LOCKED</c>).</summary>
    Active = 1,

    /// <summary>An incoming transfer is under way (<c>PENDING TRANSFER</c>).</summary>
    PendingTransfer = 2,

    /// <summary>
    /// Any other word. It is read as work that may still change, so an order is never reported as done or as failed on
    /// a guess; the host stops polling by its own limit.
    /// </summary>
    Pending = 3,
}
