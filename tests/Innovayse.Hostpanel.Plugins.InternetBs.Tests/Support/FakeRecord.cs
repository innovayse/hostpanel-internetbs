namespace Innovayse.Hostpanel.Plugins.InternetBs.Tests.Support;

/// <summary>One DNS record a fake Internet.bs holds, as its record list answers it.</summary>
/// <param name="Name">The full name, such as <c>www.example.com</c>.</param>
/// <param name="Type">The type word, such as <c>A</c>.</param>
/// <param name="Value">The value.</param>
/// <param name="Ttl">The time to live in seconds.</param>
/// <param name="Priority">The priority of a mail record, or null.</param>
internal sealed record FakeRecord(string Name, string Type, string Value, int Ttl, int? Priority);
