using Innovayse.Hostpanel.Plugins.InternetBs.Domain.Enums;

namespace Innovayse.Hostpanel.Plugins.InternetBs.Domain;

/// <summary>What Internet.bs answered to a call that reads a value: the value, or why it was refused.</summary>
/// <typeparam name="T">The value the call reads.</typeparam>
internal sealed class InternetBsReply<T>
    where T : class
{
    /// <summary>The value, or null when the call was refused.</summary>
    private readonly T? _value;

    /// <summary>Initializes a new instance of the <see cref="InternetBsReply{T}"/> class.</summary>
    /// <param name="value">The value, or null.</param>
    /// <param name="failure">Why Internet.bs refused, or null.</param>
    private InternetBsReply(T? value, InternetBsFailure? failure)
    {
        _value = value;
        Failure = failure;
    }

    /// <summary>Gets why Internet.bs refused, or null when the value was read.</summary>
    public InternetBsFailure? Failure { get; }

    /// <summary>Gets the value. Ask only after <see cref="Failure"/> turned out to be null.</summary>
    /// <exception cref="InvalidOperationException">The call was refused, so there is no value.</exception>
    public T Value => _value ?? throw new InvalidOperationException("The call was refused, so there is no value.");

    /// <summary>Builds the answer that carries a value.</summary>
    /// <param name="value">The value.</param>
    /// <returns>The answer.</returns>
    public static InternetBsReply<T> Answered(T value)
    {
        return new InternetBsReply<T>(value, null);
    }

    /// <summary>Builds the answer of a refused call.</summary>
    /// <param name="failure">Why Internet.bs refused.</param>
    /// <returns>The answer.</returns>
    public static InternetBsReply<T> Refused(InternetBsFailure failure)
    {
        return new InternetBsReply<T>(null, failure);
    }
}
