using Hostpanel.Sdk.Plugins.Enums;
using Hostpanel.Sdk.Plugins.Results;
using Innovayse.Hostpanel.Plugins.InternetBs.Domain.Enums;

namespace Innovayse.Hostpanel.Plugins.InternetBs.Application;

/// <summary>
/// The one place a refusal of Internet.bs becomes an outcome of the SDK, so every operation answers the same way.
/// </summary>
internal static class InternetBsOutcomes
{
    /// <summary>Gets the SDK's refusal reason for a failure.</summary>
    /// <param name="failure">The failure.</param>
    /// <param name="whenInvalid"> What a rejected parameter means for the operation that sent it, because the error
    /// code does not say which parameter was wrong unless it is a contact field. </param>
    /// <returns>
    /// The reason. A domain the account does not hold is answered before this is asked, so it maps to the generic
    /// reason only as a last resort; an existing, a missing or a conflicting record or rule is the reason the operation
    /// gives.
    /// </returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="failure"/> is not a defined value.</exception>
    public static RegistrarRefusalReason ReasonOf(InternetBsFailure failure, RegistrarRefusalReason whenInvalid)
    {
        return failure switch
        {
            InternetBsFailure.AccessDenied => RegistrarRefusalReason.AccessDenied,
            InternetBsFailure.DomainUnavailable => RegistrarRefusalReason.DomainUnavailable,
            InternetBsFailure.ContactInvalid => RegistrarRefusalReason.ContactInvalid,
            InternetBsFailure.TransferNotAllowed => RegistrarRefusalReason.TransferNotAllowed,
            InternetBsFailure.InvalidRequest => whenInvalid,
            InternetBsFailure.AlreadyExists => whenInvalid,
            InternetBsFailure.Missing => whenInvalid,
            InternetBsFailure.Conflict => whenInvalid,
            InternetBsFailure.NotHeld => RegistrarRefusalReason.Other,
            _ => throw new ArgumentOutOfRangeException(nameof(failure), failure, "Not an Internet.bs failure."),
        };
    }

    /// <summary>Answers a value operation with what Internet.bs refused.</summary>
    /// <typeparam name="T">The value the operation answers.</typeparam>
    /// <param name="failure">The failure.</param>
    /// <param name="whenInvalid">What a rejected parameter means for the operation.</param>
    /// <returns>Not found for a domain the account does not hold, otherwise a refusal.</returns>
    public static ValueResult<T, RegistrarRefusalReason> ValueFailure<T>(
        InternetBsFailure failure,
        RegistrarRefusalReason whenInvalid)
        where T : class
    {
        return failure == InternetBsFailure.NotHeld
            ? ValueResult<T, RegistrarRefusalReason>.NotFound()
            : ValueResult<T, RegistrarRefusalReason>.Refused(ReasonOf(failure, whenInvalid));
    }

    /// <summary>Answers a change with what Internet.bs refused.</summary>
    /// <param name="failure">The failure.</param>
    /// <param name="whenInvalid">What a rejected parameter means for the operation.</param>
    /// <returns>Not found for a domain the account does not hold, otherwise a refusal.</returns>
    public static OperationResult<RegistrarRefusalReason> ActionFailure(
        InternetBsFailure failure,
        RegistrarRefusalReason whenInvalid)
    {
        return failure == InternetBsFailure.NotHeld
            ? OperationResult<RegistrarRefusalReason>.NotFound()
            : OperationResult<RegistrarRefusalReason>.Refused(ReasonOf(failure, whenInvalid));
    }

    /// <summary>Answers a change with the reply of Internet.bs.</summary>
    /// <param name="failure">Why Internet.bs refused, or null when it accepted.</param>
    /// <param name="whenInvalid">What a rejected parameter means for the operation.</param>
    /// <returns><c>Succeeded</c>, not found or a refusal.</returns>
    public static OperationResult<RegistrarRefusalReason> Changed(
        InternetBsFailure? failure,
        RegistrarRefusalReason whenInvalid)
    {
        return failure is { } refused
            ? ActionFailure(refused, whenInvalid)
            : OperationResult<RegistrarRefusalReason>.Done();
    }
}
