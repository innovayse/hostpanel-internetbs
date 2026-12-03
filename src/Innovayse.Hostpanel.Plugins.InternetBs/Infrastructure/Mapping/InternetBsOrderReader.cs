using System.Text.Json;
using Hostpanel.Sdk.Plugins.Enums;
using Hostpanel.Sdk.Plugins.Registrar;
using Innovayse.Hostpanel.Plugins.InternetBs.Domain;
using Innovayse.Hostpanel.Plugins.InternetBs.Infrastructure.Configuration;

namespace Innovayse.Hostpanel.Plugins.InternetBs.Infrastructure.Mapping;

/// <summary>Reads the answers of the availability check and of the orders.</summary>
internal static class InternetBsOrderReader
{
    /// <summary>
    /// Reads the availability of a name. A name sold at a premium price is reported as not available: the check answers
    /// <c>ispremium</c>, but the plugin has no confirmed member that carries the premium price, and offering the name
    /// at the price of the host's list would sell it below cost.
    /// </summary>
    /// <param name="answer">The accepted answer.</param>
    /// <returns>The availability.</returns>
    /// <exception cref="InternetBsUnexpectedReplyException">The status word is neither of the two the check
    /// answers.</exception>
    public static RegistrarAvailability Availability(InternetBsAnswer answer)
    {
        var premium = InternetBsAnswer.Member(answer.Root, InternetBsMembers.Price, JsonValueKind.Object) is { } price
            && InternetBsAnswer.Text(price, InternetBsMembers.IsPremium) == InternetBsMembers.Yes;
        return answer.Status switch
        {
            InternetBsMembers.Available when premium =>
                new RegistrarAvailability(false) { Reason = RegistrarAvailabilityReason.Other },
            InternetBsMembers.Available => new RegistrarAvailability(true),
            InternetBsMembers.Unavailable =>
                new RegistrarAvailability(false) { Reason = RegistrarAvailabilityReason.Registered },
            _ => throw answer.Unexpected("the availability status is not one the check answers"),
        };
    }

    /// <summary>
    /// Reads the receipt of a registration, a transfer or a renewal: the status of the order and of its first product,
    /// which is the domain, and the expiry the product names.
    /// </summary>
    /// <param name="answer">The accepted answer.</param>
    /// <param name="expiryMember">The member of the product that holds the expiry.</param>
    /// <returns>The receipt; pending when the order or the product is <c>PENDING</c>.</returns>
    /// <exception cref="InternetBsUnexpectedReplyException">The status word is neither success nor pending.</exception>
    public static InternetBsReceipt Receipt(InternetBsAnswer answer, string expiryMember)
    {
        if (answer.Status is not (InternetBsMembers.Success or InternetBsMembers.Pending))
        {
            throw answer.Unexpected("the order status is neither success nor pending");
        }

        var product = InternetBsAnswer.Member(answer.Root, InternetBsMembers.Product, JsonValueKind.Array) is { } list
            && list.GetArrayLength() > 0
            ? list[0]
            : default;
        var productStatus = InternetBsAnswer.Text(product, InternetBsMembers.Status);
        var pending = answer.Status == InternetBsMembers.Pending || productStatus == InternetBsMembers.Pending;
        return new InternetBsReceipt(
            InternetBsDates.Read(answer, InternetBsAnswer.Text(product, expiryMember)),
            pending);
    }
}
