using Innovayse.Hostpanel.Plugins.InternetBs.Domain.Enums;

namespace Innovayse.Hostpanel.Plugins.InternetBs.Domain;

/// <summary>What Internet.bs answered to a change that carries no value: done, or why it was refused.</summary>
/// <param name="Failure">Why Internet.bs refused, or null when the change was accepted.</param>
internal sealed record InternetBsReply(InternetBsFailure? Failure)
{
    /// <summary>Gets the answer of an accepted change.</summary>
    public static InternetBsReply Accepted { get; } = new((InternetBsFailure?)null);

    /// <summary>Builds the answer of a refused change.</summary>
    /// <param name="failure">Why Internet.bs refused.</param>
    /// <returns>The answer.</returns>
    public static InternetBsReply Refused(InternetBsFailure failure)
    {
        return new InternetBsReply(failure);
    }
}
