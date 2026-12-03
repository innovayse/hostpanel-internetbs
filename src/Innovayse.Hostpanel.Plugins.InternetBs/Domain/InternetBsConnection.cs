using System.Text;
using Hostpanel.Sdk.Plugins.Diagnostics;
using Hostpanel.Sdk.Plugins.Registrar;
using Innovayse.Hostpanel.Plugins.InternetBs.Domain.Enums;

namespace Innovayse.Hostpanel.Plugins.InternetBs.Domain;

/// <summary>The Internet.bs account a call runs against, checked and ready to use.</summary>
/// <param name="ApiKey">The API key. Sent in the form body of the request and nowhere else. Secret.</param>
/// <param name="Password">The API password. Sent in the form body of the request and nowhere else. Secret.</param>
/// <param name="BaseUri">The address of the API of the environment the test mode asked for, with an empty path.</param>
internal sealed record InternetBsConnection(string ApiKey, string Password, Uri BaseUri)
{
    /// <summary>
    /// Builds the connection from what the host saved. A connection that cannot be used is refused here, so no call is
    /// sent with half an account or to the wrong environment.
    /// </summary>
    /// <param name="connection"> The account as the host hands it over. The API key arrives as the account name and the
    /// password as the API key. </param>
    /// <returns>
    /// The connection, or null when the key or the password is missing, longer than
    /// <see cref="InternetBsLimits.MaxCredentialLength"/> or holds a white space or control character, or when the
    /// saved address is not the API of the environment the test mode asks for.
    /// </returns>
    public static InternetBsConnection? TryCreate(RegistrarConnection connection)
    {
        var key = connection.AccountName?.Trim();
        var password = connection.ApiKey?.Trim();
        if (key is null || password is null || !IsCredential(key) || !IsCredential(password))
        {
            return null;
        }

        var environment = connection.TestMode ? InternetBsEnvironment.Test : InternetBsEnvironment.Production;
        var baseUri = ResolveBase(connection.ApiUrl, environment);
        return baseUri is null ? null : new InternetBsConnection(key, password, baseUri);
    }

    /// <summary>Tells whether a text can be a key or a password.</summary>
    /// <param name="text">The trimmed text.</param>
    /// <returns>True for 1 to 128 characters with no white space and no control character.</returns>
    private static bool IsCredential(string text)
    {
        return text.Length is >= 1 and <= InternetBsLimits.MaxCredentialLength
            && !text.Any(character => char.IsWhiteSpace(character) || char.IsControl(character));
    }

    /// <summary>
    /// Picks the API address. Only the host of the environment is accepted, so a test mode that is on can never reach
    /// the live API and a test mode that is off can never reach the test API, whatever address was saved.
    /// </summary>
    /// <param name="apiUrl">The saved address, or null for the environment's own.</param>
    /// <param name="environment">The environment.</param>
    /// <returns>The address, or null when the saved one is anything but the plain https address of that host.</returns>
    private static Uri? ResolveBase(string? apiUrl, InternetBsEnvironment environment)
    {
        var host = InternetBsEndpoints.HostOf(environment);
        var expected = new Uri(Uri.UriSchemeHttps + Uri.SchemeDelimiter + host + "/");
        if (string.IsNullOrWhiteSpace(apiUrl))
        {
            return expected;
        }

        var accepted = Uri.TryCreate(apiUrl.Trim(), UriKind.Absolute, out var saved)
            && saved.Scheme == Uri.UriSchemeHttps
            && saved.IsDefaultPort
            && saved.UserInfo.Length == 0
            && saved.AbsolutePath == "/"
            && saved.Query.Length == 0
            && saved.Fragment.Length == 0
            && string.Equals(saved.Host, host, StringComparison.OrdinalIgnoreCase);
        return accepted ? expected : null;
    }

    /// <summary>Prints the record without its secret members, so the generated ToString never reveals them.</summary>
    /// <param name="builder">The builder the generated ToString is assembling.</param>
    /// <returns>Always true: members are written.</returns>
    private bool PrintMembers(StringBuilder builder)
    {
        builder.Append("ApiKey = ").Append(SecretMask.Text);
        builder.Append(", Password = ").Append(SecretMask.Text);
        builder.Append(", BaseUri = ").Append(BaseUri);
        return true;
    }
}
