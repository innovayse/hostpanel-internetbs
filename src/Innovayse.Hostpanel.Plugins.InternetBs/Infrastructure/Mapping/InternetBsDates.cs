using System.Globalization;

namespace Innovayse.Hostpanel.Plugins.InternetBs.Infrastructure.Mapping;

/// <summary>Reads the dates of an Internet.bs answer, written <c>yyyy/MM/dd</c>.</summary>
internal static class InternetBsDates
{
    /// <summary>The format of a date.</summary>
    private const string Format = "yyyy/MM/dd";

    /// <summary>The word Internet.bs writes in place of a date it does not have yet, such as during a
    /// transfer.</summary>
    private const string NotAvailable = "n/a";

    /// <summary>Reads a date.</summary>
    /// <param name="answer">The answer the date belongs to, for the exception.</param>
    /// <param name="text">The text, or null.</param>
    /// <returns>The date at midnight UTC, or null for a missing text or <c>n/a</c>.</returns>
    /// <exception cref="Domain.InternetBsUnexpectedReplyException">The text is neither a date nor
    /// <c>n/a</c>.</exception>
    public static DateTimeOffset? Read(InternetBsAnswer answer, string? text)
    {
        if (text is null || text == NotAvailable)
        {
            return null;
        }

        if (!DateTime.TryParseExact(text, Format, CultureInfo.InvariantCulture, DateTimeStyles.None, out var day))
        {
            throw answer.Unexpected("a date is not written yyyy/MM/dd");
        }

        return new DateTimeOffset(DateTime.SpecifyKind(day, DateTimeKind.Utc));
    }
}
