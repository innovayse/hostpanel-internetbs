using System.Text.Json;
using Innovayse.Hostpanel.Plugins.InternetBs.Domain;
using Innovayse.Hostpanel.Plugins.InternetBs.Domain.Enums;
using Innovayse.Hostpanel.Plugins.InternetBs.Infrastructure.Configuration;

namespace Innovayse.Hostpanel.Plugins.InternetBs.Infrastructure.Mapping;

/// <summary>
/// Turns the error code of a refused call into a failure. Only the codes the test environment answered for the cases
/// below are placed; any other code, and a refused call without a code, leaves the result unknown and throws, so an
/// order is never reported as refused on a guess and the host retries after reading the state again.
/// </summary>
internal static class InternetBsErrors
{
    /// <summary>A parameter has a value Internet.bs rejects.</summary>
    public const int InvalidValue = 100002;

    /// <summary>A required parameter is missing.</summary>
    public const int MissingParameter = 100003;

    /// <summary>The account holds no domain of that name ("permission denied").</summary>
    public const int PermissionDenied = 100005;

    /// <summary>The name is not available for registration.</summary>
    public const int NotAvailable = 100017;

    /// <summary>The DNS record or the forwarding rule exists already.</summary>
    public const int AlreadyExists = 100022;

    /// <summary>The forwarding rule does not exist.</summary>
    public const int DoesNotExist = 100023;

    /// <summary>The DNS record does not exist.</summary>
    public const int RecordNotFound = 104002;

    /// <summary>A DNS record and a forwarding rule of the same name exclude each other.</summary>
    public const int ForwardConflict = 104003;

    /// <summary>The domain is not open for a transfer.</summary>
    public const int TransferNotAvailable = 106003;

    /// <summary>The API key and password were refused.</summary>
    public const int InvalidCredentials = 107002;

    /// <summary>The field name prefixes of the four contact roles, as an error names them.</summary>
    private static readonly string[] ContactFieldPrefixes = ["registrant_", "admin_", "technical_", "billing_"];

    /// <summary>Reads the failure of a refused call.</summary>
    /// <param name="answer">The answer, whose status is <c>FAILURE</c>.</param>
    /// <returns>The failure.</returns>
    /// <exception cref="InternetBsUnexpectedReplyException">The answer has no code, or a code the plugin does not
    /// know.</exception>
    public static InternetBsFailure Classify(InternetBsAnswer answer)
    {
        var code = InternetBsAnswer.Number(answer.Root, InternetBsMembers.Code)
            ?? throw answer.Unexpected("the refusal has no error code");
        return code switch
        {
            InvalidCredentials => InternetBsFailure.AccessDenied,
            PermissionDenied => InternetBsFailure.NotHeld,
            NotAvailable => InternetBsFailure.DomainUnavailable,
            InvalidValue or MissingParameter => NamesContactField(answer.Root)
                ? InternetBsFailure.ContactInvalid
                : InternetBsFailure.InvalidRequest,
            TransferNotAvailable => InternetBsFailure.TransferNotAllowed,
            AlreadyExists => InternetBsFailure.AlreadyExists,
            DoesNotExist or RecordNotFound => InternetBsFailure.Missing,
            ForwardConflict => InternetBsFailure.Conflict,
            _ => throw answer.Unexpected($"the error code {code} is not one the plugin knows"),
        };
    }

    /// <summary>
    /// Tells whether a refusal names a contact field. Only the <c>field</c> of each detail is read; its <c>val</c> and
    /// <c>error</c> echo the value that was sent.
    /// </summary>
    /// <param name="root">The answer.</param>
    /// <returns>True when a rejected field belongs to a contact role.</returns>
    private static bool NamesContactField(JsonElement root)
    {
        if (InternetBsAnswer.Member(root, InternetBsMembers.Details, JsonValueKind.Array) is not { } details)
        {
            return false;
        }

        return details.EnumerateArray()
            .Select(detail => InternetBsAnswer.Text(detail, InternetBsMembers.Field) ?? string.Empty)
            .Any(field => ContactFieldPrefixes.Any(
                prefix => field.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)));
    }
}
