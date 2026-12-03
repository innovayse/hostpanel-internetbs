using System.Text.Json;
using Hostpanel.Sdk.Plugins.Registrar;
using Innovayse.Hostpanel.Plugins.InternetBs.Domain;
using Innovayse.Hostpanel.Plugins.InternetBs.Infrastructure.Configuration;

namespace Innovayse.Hostpanel.Plugins.InternetBs.Infrastructure.Mapping;

/// <summary>Reads the e-mail forwarding rules of a domain.</summary>
internal static class InternetBsForwardingReader
{
    /// <summary>
    /// Reads the rules. The test environment answered the rules as an object keyed by a position number (<c>"rule":
    /// {"1": {"source": ..., "destination": ...}}</c>) and no <c>rule</c> member at all for none.
    /// </summary>
    /// <param name="answer">The accepted answer.</param>
    /// <returns>The rules, with the source address in lower case.</returns>
    /// <exception cref="InternetBsUnexpectedReplyException">The rules are not an object, or a rule lacks an
    /// address.</exception>
    public static IReadOnlyList<RegistrarEmailForwardingRule> Read(InternetBsAnswer answer)
    {
        if (!answer.Root.TryGetProperty(InternetBsMembers.Rule, out var rules))
        {
            return [];
        }

        if (rules.ValueKind != JsonValueKind.Object)
        {
            throw answer.Unexpected("the forwarding rules are not an object");
        }

        var result = new List<RegistrarEmailForwardingRule>();
        foreach (var rule in rules.EnumerateObject())
        {
            var source = InternetBsAnswer.Text(rule.Value, InternetBsMembers.Source);
            var destination = InternetBsAnswer.Text(rule.Value, InternetBsMembers.Destination);
            if (source is null || destination is null)
            {
                throw answer.Unexpected("a forwarding rule has no source or no destination");
            }

            result.Add(new RegistrarEmailForwardingRule(source.Trim().ToLowerInvariant(), destination.Trim()));
        }

        return result;
    }
}
