using Hostpanel.Sdk.Plugins.Registrar;

namespace Innovayse.Hostpanel.Plugins.InternetBs.Domain;

/// <summary>Decides whether the contact Internet.bs holds is the contact the host wants.</summary>
internal static class InternetBsContactMatch
{
    /// <summary>
    /// Compares two contacts member by member. The state is left out: the test environment stores the name of the state
    /// where the code was sent (it answered <c>Illinois</c> for <c>IL</c>), so a contact sent as a code would never
    /// compare equal, and a change would be sent again on every repeat.
    /// </summary>
    /// <param name="wanted">The contact the host wants.</param>
    /// <param name="held">The contact Internet.bs holds.</param>
    /// <returns>True when every compared member is the same; case is ignored for the e-mail address and the
    /// country.</returns>
    public static bool Same(RegistrarContact wanted, RegistrarContact held)
    {
        return Text(wanted.FirstName, held.FirstName)
            && Text(wanted.LastName, held.LastName)
            && Text(wanted.Organization, held.Organization)
            && Folded(wanted.Email, held.Email)
            && Text(InternetBsPhone.Format(wanted) ?? wanted.Phone, held.Phone)
            && Text(wanted.Address1, held.Address1)
            && Text(wanted.Address2, held.Address2)
            && Text(wanted.City, held.City)
            && Text(wanted.PostalCode, held.PostalCode)
            && Folded(wanted.Country, held.Country);
    }

    /// <summary>Compares two texts after trimming; a missing text equals an empty one.</summary>
    /// <param name="left">One text.</param>
    /// <param name="right">The other text.</param>
    /// <returns>True when they are the same.</returns>
    private static bool Text(string? left, string? right)
    {
        return string.Equals(left?.Trim() ?? string.Empty, right?.Trim() ?? string.Empty, StringComparison.Ordinal);
    }

    /// <summary>Compares two texts after trimming, without regard to case.</summary>
    /// <param name="left">One text.</param>
    /// <param name="right">The other text.</param>
    /// <returns>True when they are the same.</returns>
    private static bool Folded(string? left, string? right)
    {
        return string.Equals(
            left?.Trim() ?? string.Empty,
            right?.Trim() ?? string.Empty,
            StringComparison.OrdinalIgnoreCase);
    }
}
