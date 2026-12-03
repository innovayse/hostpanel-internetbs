namespace Innovayse.Hostpanel.Plugins.InternetBs.Tests.Support;

/// <summary>One request a fake Internet.bs received, as the plugin sent it.</summary>
/// <param name="Method">The HTTP method.</param>
/// <param name="Host">The host the request was addressed to.</param>
/// <param name="PathAndQuery">The escaped path and query of the address.</param>
/// <param name="Body">The body as text, or an empty text when there was none.</param>
/// <param name="Form">The form fields of the body, decoded, by name.</param>
internal sealed record RecordedRequest(
    HttpMethod Method,
    string Host,
    string PathAndQuery,
    string Body,
    IReadOnlyDictionary<string, string> Form)
{
    /// <summary>Gets the command the request names: the path without its leading slash.</summary>
    public string Command => PathAndQuery.TrimStart('/');

    /// <summary>Reads a form field.</summary>
    /// <param name="name">The field name.</param>
    /// <returns>The value, or null when the field was not sent.</returns>
    public string? Field(string name)
    {
        return Form.TryGetValue(name, out var value) ? value : null;
    }

    /// <summary>Records a request a fake handler received.</summary>
    /// <param name="request">The request.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The request as recorded.</returns>
    /// <exception cref="InvalidOperationException">The request has no address.</exception>
    public static async Task<RecordedRequest> ReadAsync(HttpRequestMessage request, CancellationToken ct)
    {
        var uri = request.RequestUri ?? throw new InvalidOperationException("The request has no address.");
        var body = request.Content is null ? string.Empty : await request.Content.ReadAsStringAsync(ct);
        return new RecordedRequest(request.Method, uri.Host, uri.PathAndQuery, body, ParseForm(body));
    }

    /// <summary>Decodes a form body.</summary>
    /// <param name="body">The body, <c>name=value</c> pairs joined by <c>&amp;</c>.</param>
    /// <returns>The fields by name; a later field of the same name wins.</returns>
    private static Dictionary<string, string> ParseForm(string body)
    {
        var form = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var pair in body.Split('&', StringSplitOptions.RemoveEmptyEntries))
        {
            var separator = pair.IndexOf('=', StringComparison.Ordinal);
            var name = separator < 0 ? pair : pair[..separator];
            var value = separator < 0 ? string.Empty : pair[(separator + 1)..];
            form[Decode(name)] = Decode(value);
        }

        return form;
    }

    /// <summary>Decodes one part of a form body.</summary>
    /// <param name="text">The encoded text.</param>
    /// <returns>The text, with <c>+</c> read as a space.</returns>
    private static string Decode(string text)
    {
        return Uri.UnescapeDataString(text.Replace('+', ' '));
    }
}
