using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using System.Net;
using System.Net.Http.Json;

namespace CoffeeTracker.Application.Tests.Endpoints;

[Collection(nameof(IntegrationTestsCollection))]
public class RequestBindingTests(IntegrationTestFactory factory)
{
    private const string Consumption = "/api/stats/coffee-consumption";

    [Theory]
    [InlineData("/api/brew-logs?page=abc", "page")]
    [InlineData("/api/beans?includeUnavailable=maybe", "includeUnavailable")]
    [InlineData("/api/recipes?brewerId=bad", "brewerId")]
    [InlineData(Consumption + "?from=oops&to=2026-03-01&granularity=Daily&timeZone=UTC", "YYYY-MM-DD")]
    [InlineData(Consumption + "?from=2026-02-01&to=2026-03-01&granularity=Yearly&timeZone=UTC", "granularity")]
    [InlineData(Consumption, "timeZone")]
    public async Task InvalidQuery_ReturnsFormatHintAndTraceId(string url, string hint)
    {
        using var client = factory.CreateClient();
        var cancellationToken = TestContext.Current.CancellationToken;

        using var response = await client.GetAsync(url, cancellationToken);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        response.Content.Headers.ContentType!.MediaType.Should().Be("application/problem+json");
        var problem = await response.Content.ReadFromJsonAsync<HttpValidationProblemDetails>(cancellationToken);
        problem!.Errors["query"].Should().ContainSingle().Which.Should().Contain(hint);
        problem.Extensions["traceId"]!.ToString().Should().NotBeNullOrEmpty();
    }

    [Fact]
    public async Task MalformedJson_ReturnsProblemAndTraceId()
    {
        using var client = factory.CreateClient();
        using var content = new StringContent("{", null, "application/json");
        var cancellationToken = TestContext.Current.CancellationToken;

        using var response = await client.PostAsync("/api/grinders", content, cancellationToken);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>(cancellationToken);
        problem!.Status.Should().Be(400);
        problem.Extensions["traceId"]!.ToString().Should().NotBeNullOrEmpty();
    }

    [Fact]
    public async Task ValidBindingWithInvalidDateRange_PreservesFieldValidation()
    {
        using var client = factory.CreateClient();
        var cancellationToken = TestContext.Current.CancellationToken;
        using var response = await client.GetAsync(
            Consumption + "?from=2026-02-01&to=2026-01-01&granularity=Daily&timeZone=UTC", cancellationToken);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        var problem = await response.Content.ReadFromJsonAsync<HttpValidationProblemDetails>(cancellationToken);
        problem!.Errors.Should().ContainKey("To").And.NotContainKey("query");
    }
}
