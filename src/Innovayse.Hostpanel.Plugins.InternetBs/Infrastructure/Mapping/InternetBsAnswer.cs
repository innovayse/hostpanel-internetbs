using System.Globalization;
using System.Text.Json;
using Innovayse.Hostpanel.Plugins.InternetBs.Domain;
using Innovayse.Hostpanel.Plugins.InternetBs.Infrastructure.Configuration;

namespace Innovayse.Hostpanel.Plugins.InternetBs.Infrastructure.Mapping;

/// <summary>
/// An Internet.bs answer, parsed: a JSON object whose <c>status</c> member says how the call went. The members are read
/// by exact name; the <c>message</c> of a refused call is never read, because it echoes the values that were sent.
/// </summary>
internal sealed class InternetBsAnswer
{
    /// <summary>Initializes a new instance of the <see cref="InternetBsAnswer"/> class.</summary>
    /// <param name="command">The command the answer belongs to, for the message of an exception.</param>
    /// <param name="root">The JSON object of the answer, detached from its document.</param>
    /// <param name="status">The outcome word.</param>
    private InternetBsAnswer(string command, JsonElement root, string status)
    {
        Command = command;
        Root = root;
        Status = status;
    }

    /// <summary>Gets the command the answer belongs to.</summary>
    public string Command { get; }

    /// <summary>Gets the JSON object of the answer.</summary>
    public JsonElement Root { get; }

    /// <summary>Gets the outcome word, such as <c>SUCCESS</c>, <c>FAILURE</c> or <c>AVAILABLE</c>.</summary>
    public string Status { get; }

    /// <summary>Gets a value that says whether the call was refused.</summary>
    public bool IsFailure => Status == InternetBsMembers.Failure;

    /// <summary>Parses the body of an answer.</summary>
    /// <param name="command">The command the answer belongs to.</param>
    /// <param name="body">The body.</param>
    /// <returns>The answer.</returns>
    /// <exception cref="InternetBsUnexpectedReplyException"> The body is not a JSON object, or it has no text
    /// <c>status</c> member. </exception>
    public static InternetBsAnswer Parse(string command, string body)
    {
        JsonElement root;
        try
        {
            using var document = JsonDocument.Parse(body);
            root = document.RootElement.Clone();
        }
        catch (JsonException)
        {
            // The parser's message can quote the body, so it is not kept.
            throw new InternetBsUnexpectedReplyException(command, "the answer is not JSON");
        }

        if (root.ValueKind != JsonValueKind.Object
            || !root.TryGetProperty(InternetBsMembers.Status, out var status)
            || status.ValueKind != JsonValueKind.String)
        {
            throw new InternetBsUnexpectedReplyException(command, "the answer has no status");
        }

        return new InternetBsAnswer(command, root, status.GetString() ?? string.Empty);
    }

    /// <summary>Reads a text member of an object.</summary>
    /// <param name="element">The object.</param>
    /// <param name="name">The member name.</param>
    /// <returns>The text, or null when the member is missing or is not text.</returns>
    public static string? Text(JsonElement element, string name)
    {
        return element.ValueKind == JsonValueKind.Object
            && element.TryGetProperty(name, out var member)
            && member.ValueKind == JsonValueKind.String
            ? member.GetString()
            : null;
    }

    /// <summary>Reads a member of an object of a given kind.</summary>
    /// <param name="element">The object.</param>
    /// <param name="name">The member name.</param>
    /// <param name="kind">The kind the member must have.</param>
    /// <returns>The member, or null when it is missing or of another kind.</returns>
    public static JsonElement? Member(JsonElement element, string name, JsonValueKind kind)
    {
        return element.ValueKind == JsonValueKind.Object
            && element.TryGetProperty(name, out var member)
            && member.ValueKind == kind
            ? member
            : null;
    }

    /// <summary>Reads a whole number member of an object, written as a number or as digits in a text.</summary>
    /// <param name="element">The object.</param>
    /// <param name="name">The member name.</param>
    /// <returns>The number, or null when the member is missing or is not a whole number.</returns>
    public static int? Number(JsonElement element, string name)
    {
        if (element.ValueKind != JsonValueKind.Object || !element.TryGetProperty(name, out var member))
        {
            return null;
        }

        return member.ValueKind switch
        {
            JsonValueKind.Number => member.TryGetInt32(out var number) ? number : null,
            JsonValueKind.String => int.TryParse(
                member.GetString(),
                NumberStyles.None,
                CultureInfo.InvariantCulture,
                out var parsed) ? parsed : null,
            _ => null,
        };
    }

    /// <summary>Builds the exception for an answer that lacks what the plugin needs.</summary>
    /// <param name="reason">A fixed phrase that says what is missing.</param>
    /// <returns>The exception.</returns>
    public InternetBsUnexpectedReplyException Unexpected(string reason)
    {
        return new InternetBsUnexpectedReplyException(Command, reason);
    }
}
