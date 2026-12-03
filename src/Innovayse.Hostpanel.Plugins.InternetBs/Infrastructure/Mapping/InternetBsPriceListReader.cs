using System.Globalization;
using System.Text.Json;
using Hostpanel.Sdk.Plugins.Registrar;
using Innovayse.Hostpanel.Plugins.InternetBs.Domain;
using Innovayse.Hostpanel.Plugins.InternetBs.Infrastructure.Configuration;

namespace Innovayse.Hostpanel.Plugins.InternetBs.Infrastructure.Mapping;

/// <summary>
/// Reads the price list (version 2). Each entry of <c>product</c> names a <c>type</c> (a top level domain with its
/// leading dot, or another product such as a security service), an <c>operation</c> (registration, renewal, transfer,
/// restore) and the prices by number of years, as decimal texts, in the <c>currency</c> of the list.
/// </summary>
internal static class InternetBsPriceListReader
{
    /// <summary>The first character of the type of an entry that is a top level domain.</summary>
    private const char TldMark = '.';

    /// <summary>Reads the prices of every top level domain the list names.</summary>
    /// <param name="answer">The accepted answer.</param>
    /// <returns>The prices; a top level domain without a registration, renewal or transfer price is left out.</returns>
    /// <exception cref="InternetBsUnexpectedReplyException">The list has no currency or no products, or a price is not
    /// a number.</exception>
    public static IReadOnlyList<RegistrarTldPricing> Read(InternetBsAnswer answer)
    {
        var currency = InternetBsAnswer.Text(answer.Root, InternetBsMembers.Currency)
            ?? throw answer.Unexpected("the price list has no currency");
        var products = InternetBsAnswer.Member(answer.Root, InternetBsMembers.Product, JsonValueKind.Array)
            ?? throw answer.Unexpected("the price list has no products");

        var register = new Dictionary<string, Dictionary<int, decimal>>(StringComparer.Ordinal);
        var renew = new Dictionary<string, Dictionary<int, decimal>>(StringComparer.Ordinal);
        var transfer = new Dictionary<string, Dictionary<int, decimal>>(StringComparer.Ordinal);
        foreach (var product in products.EnumerateArray())
        {
            var type = InternetBsAnswer.Text(product, InternetBsMembers.Type);
            var target = InternetBsAnswer.Text(product, InternetBsMembers.Operation) switch
            {
                InternetBsMembers.Registration => register,
                InternetBsMembers.Renewal => renew,
                InternetBsMembers.Transfer => transfer,
                _ => null,
            };
            if (target is null || TldOf(type) is not { } tld)
            {
                continue;
            }

            var periods = Periods(answer, product);
            if (periods.Count > 0)
            {
                target[tld] = periods;
            }
        }

        return register.Keys.Concat(renew.Keys).Concat(transfer.Keys)
            .Distinct(StringComparer.Ordinal)
            .Order(StringComparer.Ordinal)
            .Select(tld => new RegistrarTldPricing(
                tld,
                currency,
                PricesOf(register, tld),
                PricesOf(transfer, tld),
                PricesOf(renew, tld)))
            .ToList();
    }

    /// <summary>Gets the prices of one operation for a top level domain.</summary>
    /// <param name="operation">The prices of the operation, by top level domain.</param>
    /// <param name="tld">The top level domain.</param>
    /// <returns>The prices by number of years; empty when the list sells no such operation for it.</returns>
    private static IReadOnlyDictionary<int, decimal> PricesOf(
        Dictionary<string, Dictionary<int, decimal>> operation,
        string tld)
    {
        return operation.TryGetValue(tld, out var prices) ? prices : new Dictionary<int, decimal>();
    }

    /// <summary>Reads the top level domain of an entry.</summary>
    /// <param name="type">The type of the entry, or null.</param>
    /// <returns>The top level domain without its dot, in lower case, or null for an entry that is not one.</returns>
    private static string? TldOf(string? type)
    {
        if (type is null || type.Length < 2 || type[0] != TldMark)
        {
            return null;
        }

        var tld = type[1..].ToLowerInvariant();
        return InternetBsDomainName.TryParse("x." + tld) is null ? null : tld;
    }

    /// <summary>Reads the prices of one entry by number of years.</summary>
    /// <param name="answer">The answer, for the exception.</param>
    /// <param name="product">The entry.</param>
    /// <returns>The prices; empty when the entry has none.</returns>
    /// <exception cref="InternetBsUnexpectedReplyException">A period or a price is not a number.</exception>
    private static Dictionary<int, decimal> Periods(InternetBsAnswer answer, JsonElement product)
    {
        var prices = new Dictionary<int, decimal>();
        if (InternetBsAnswer.Member(product, InternetBsMembers.Period, JsonValueKind.Object) is not { } periods)
        {
            return prices;
        }

        foreach (var period in periods.EnumerateObject())
        {
            var yearsRead = int.TryParse(period.Name, NumberStyles.None, CultureInfo.InvariantCulture, out var years);
            var priceRead = period.Value.ValueKind == JsonValueKind.String
                && decimal.TryParse(
                    period.Value.GetString(),
                    NumberStyles.AllowDecimalPoint,
                    CultureInfo.InvariantCulture,
                    out var price);
            if (!yearsRead || !priceRead || years < InternetBsLimits.MinYears)
            {
                throw answer.Unexpected("a price of the price list is not a number");
            }

            prices[years] = price;
        }

        return prices;
    }
}
