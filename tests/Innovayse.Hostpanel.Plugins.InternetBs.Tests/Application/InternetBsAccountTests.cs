using System.Net;
using Hostpanel.Sdk.Plugins.Enums;
using Hostpanel.Sdk.Plugins.Registrar;
using Innovayse.Hostpanel.Plugins.InternetBs.Tests.Support;
using Microsoft.Extensions.Logging;

namespace Innovayse.Hostpanel.Plugins.InternetBs.Tests.Application;

/// <summary>The connection test, the status report, the availability check and the price list.</summary>
public sealed class InternetBsAccountTests
{
    /// <summary>The saved credentials connect, and the balance read is the one call sent, as a POST.</summary>
    [Fact]
    public async Task TestConnectionAsync_SavedCredentials_Connected()
    {
        var harness = new InternetBsHarness();

        var result = await RegistrarContract.AssertTestConnectionAnswersAsync(
            harness.Plugin,
            new RegistrarTestConnectionContext(InternetBsHarness.Connection()));

        Assert.Equal(PanelConnectionOutcome.Connected, result.Outcome);
        Assert.Equal("Account/Balance/Get", Assert.Single(harness.Server.Requests).Command);
    }

    /// <summary>Credentials Internet.bs refuses (code 107002) are an authentication failure.</summary>
    [Fact]
    public async Task TestConnectionAsync_WrongPassword_AuthenticationFailed()
    {
        var harness = new InternetBsHarness();

        var result = await harness.Plugin.TestConnectionAsync(
            new RegistrarTestConnectionContext(
                new RegistrarConnection(InternetBsHarness.ApiKey, "wrong-password", null, null, false)),
            CancellationToken.None);

        Assert.Equal(PanelConnectionOutcome.AuthenticationFailed, result.Outcome);
    }

    /// <summary>Missing credentials are not configured, and nothing is sent.</summary>
    [Fact]
    public async Task TestConnectionAsync_NoCredentials_NotConfigured()
    {
        var harness = new InternetBsHarness();

        var result = await harness.Plugin.TestConnectionAsync(
            new RegistrarTestConnectionContext(new RegistrarConnection(null, null, null, null, false)),
            CancellationToken.None);

        Assert.Equal(PanelConnectionOutcome.NotConfigured, result.Outcome);
        Assert.Empty(harness.Server.Requests);
    }

    /// <summary>A server error is unreachable, and the warning names the exception type and nothing else.</summary>
    [Fact]
    public async Task TestConnectionAsync_ServerError_UnreachableAndLogsOnlyTheType()
    {
        var harness = new InternetBsHarness();
        harness.Server.Interceptor = _ => ScriptedHandler.Reply(HttpStatusCode.BadGateway, "secret body");

        var result = await harness.Plugin.TestConnectionAsync(
            new RegistrarTestConnectionContext(InternetBsHarness.Connection()),
            CancellationToken.None);

        Assert.Equal(PanelConnectionOutcome.Unreachable, result.Outcome);
        var line = Assert.Single(harness.Logger.MessagesAt(LogLevel.Warning));
        Assert.Contains("InternetBsUnavailableException", line, StringComparison.Ordinal);
        Assert.DoesNotContain("secret body", line, StringComparison.Ordinal);
    }

    /// <summary>The status of a production account that works is healthy; the test environment is degraded.</summary>
    /// <param name="testMode">The saved test mode.</param>
    /// <param name="health">The expected health.</param>
    [Theory]
    [InlineData("false", PluginHealth.Healthy)]
    [InlineData("true", PluginHealth.Degraded)]
    public async Task GetStatusAsync_SavedSettings_ReportsTheEnvironment(string testMode, PluginHealth health)
    {
        var harness = new InternetBsHarness(new Dictionary<string, string?>
        {
            ["api_key"] = InternetBsHarness.ApiKey,
            ["api_password"] = InternetBsHarness.Password,
            ["test_mode"] = testMode,
        });

        var report = await harness.Plugin.GetStatusAsync(CancellationToken.None);

        Assert.Equal(health, report.Health);
        Assert.DoesNotContain(InternetBsHarness.Password, report.Detail ?? string.Empty, StringComparison.Ordinal);
    }

    /// <summary>The test mode sends every call to the test host, and production to the live host.</summary>
    /// <param name="testMode">Whether the test environment is asked for.</param>
    /// <param name="host">The expected host.</param>
    [Theory]
    [InlineData(true, "testapi.internet.bs")]
    [InlineData(false, "api.internet.bs")]
    public async Task TestConnectionAsync_TestMode_PicksTheHostOfTheEnvironment(bool testMode, string host)
    {
        var harness = new InternetBsHarness();

        await harness.Plugin.TestConnectionAsync(
            new RegistrarTestConnectionContext(InternetBsHarness.Connection(testMode)),
            CancellationToken.None);

        Assert.Equal(host, Assert.Single(harness.Server.Requests).Host);
    }

    /// <summary>The availability check reads the status word; a premium name is not offered at the list
    /// price.</summary>
    [Fact]
    public async Task CheckAvailabilityAsync_Names_AnswerTheirAvailability()
    {
        var harness = new InternetBsHarness();
        harness.Server.TakenNames.Add("taken.example");
        harness.Server.PremiumNames.Add("premium.example");

        var free = await Check(harness, "free.example");
        var taken = await Check(harness, "taken.example");
        var premium = await Check(harness, "premium.example");
        var invalid = await Check(harness, "name.invalid");

        Assert.True(free.IsAvailable);
        Assert.Equal((false, RegistrarAvailabilityReason.Registered), (taken.IsAvailable, taken.Reason));
        Assert.Equal((false, RegistrarAvailabilityReason.Other), (premium.IsAvailable, premium.Reason));
        Assert.Equal((false, RegistrarAvailabilityReason.InvalidName), (invalid.IsAvailable, invalid.Reason));
    }

    /// <summary>The price list answers the top level domains with exact decimal prices by period, other products left
    /// out.</summary>
    [Fact]
    public async Task GetTldPricingAsync_PriceList_AnswersEveryTopLevelDomain()
    {
        var harness = new InternetBsHarness();

        var result = await harness.Plugin.GetTldPricingAsync(
            new RegistrarPricingContext(InternetBsHarness.Connection()),
            CancellationToken.None);

        var prices = result.Value ?? [];
        Assert.Equal(new[] { "example", "test" }, prices.Select(price => price.Tld).ToArray());
        var example = prices[0];
        Assert.Equal("USD", example.Currency);
        Assert.Equal(13.43m, example.Register[2]);
        Assert.Equal(15.11m, example.Renew[1]);
        Assert.Equal(15.11m, Assert.Single(example.Transfer).Value);
        Assert.Empty(prices[1].Renew);
        Assert.Equal("2", Assert.Single(harness.Server.Requests).Field("version"));
    }

    /// <summary>Checks one name.</summary>
    /// <param name="harness">The harness.</param>
    /// <param name="name">The name.</param>
    /// <returns>The availability.</returns>
    /// <exception cref="InvalidOperationException">The check did not answer a value.</exception>
    private static async Task<RegistrarAvailability> Check(InternetBsHarness harness, string name)
    {
        var result = await harness.Plugin.CheckAvailabilityAsync(
            new RegistrarAvailabilityContext(InternetBsHarness.Connection(), name),
            CancellationToken.None);
        return result.Value ?? throw new InvalidOperationException("The check answered no value.");
    }
}
