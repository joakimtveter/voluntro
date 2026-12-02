using System.Net;
using System.Net.Http.Json;
using System.Text;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Voluntro.Api.IntegrationTests.Database;
using Voluntro.Api.IntegrationTests.Sample;
using Voluntro.Api.IntegrationTests.Sample.Persistence;

namespace Voluntro.Api.IntegrationTests;

/// <summary>
/// Every 400 for a malformed request has one shape, whether a validator or model binding found the problem:
/// <c>code</c> <c>common.validation_failed</c> and <c>errors: { field: [codes] }</c>, with no English text.
/// </summary>
public sealed class ValidationTests(SampleDatabase database) : DatabaseTests(database)
{
    private const string Orders = "/api/sample/orders";

    [Fact]
    public async Task An_invalid_command_returns_its_field_errors_and_persists_nothing()
    {
        var ct = TestContext.Current.CancellationToken;
        using var client = Api.CreateClient();

        using var response = await client.PostAsJsonAsync(Orders, new { customerName = " " }, ct);

        await AssertValidationErrorsAsync(response, ("customerName", ["required"]));
        await using var scope = CreateScope();
        Assert.Equal(0, await scope.ServiceProvider.GetRequiredService<SampleDbContext>().Orders.CountAsync(ct));
    }

    [Fact]
    public async Task A_missing_property_is_left_to_the_validator()
    {
        var ct = TestContext.Current.CancellationToken;
        using var client = Api.CreateClient();

        using var response = await client.PostAsJsonAsync(Orders, new { note = "No name" }, ct);

        await AssertValidationErrorsAsync(response, ("customerName", ["required"]));
    }

    [Fact]
    public async Task A_value_over_the_limit_is_too_long()
    {
        var ct = TestContext.Current.CancellationToken;
        using var client = Api.CreateClient();
        var name = new string('x', CreateSampleOrderValidator.CustomerNameMaxLength + 1);

        using var response = await client.PostAsJsonAsync(Orders, new { customerName = name }, ct);

        await AssertValidationErrorsAsync(response, ("customerName", ["too_long"]));
    }

    [Fact]
    public async Task A_property_of_the_wrong_json_type_is_an_invalid_value()
    {
        var ct = TestContext.Current.CancellationToken;
        using var client = Api.CreateClient();

        using var response = await client.PostAsync(Orders, Json("""{ "customerName": 5 }"""), ct);

        await AssertValidationErrorsAsync(response, ("customerName", ["invalid_value"]));
    }

    // Postgres can't store U+0000 in text, so a validator that only checks length would let the save fail with a 500.
    [Fact]
    public async Task A_string_containing_a_nul_character_is_an_invalid_value()
    {
        var ct = TestContext.Current.CancellationToken;
        using var client = Api.CreateClient();

        using var response = await client.PostAsync(Orders, Json("""{ "customerName": "Menig\u0000heten" }"""), ct);

        await AssertValidationErrorsAsync(response, ("customerName", ["invalid_value"]));
    }

    [Theory]
    [InlineData("")]
    [InlineData("{")]
    [InlineData("null")]
    public async Task A_missing_or_unreadable_body_is_an_invalid_value_of_the_whole_body(string body)
    {
        var ct = TestContext.Current.CancellationToken;
        using var client = Api.CreateClient();

        using var response = await client.PostAsync(Orders, Json(body), ct);

        await AssertValidationErrorsAsync(response, ("$", ["invalid_value"]));
    }

    [Fact]
    public async Task A_field_in_a_body_that_is_an_array_is_named_from_its_index()
    {
        var ct = TestContext.Current.CancellationToken;
        using var client = Api.CreateClient();

        using var response = await client.PostAsync(
            "/api/sample/bodies/array", Json("""[ { "quantity": 1 }, { "quantity": "many" } ]"""), ct);

        await AssertValidationErrorsAsync(response, ("[1].quantity", ["invalid_value"]));
    }

    [Fact]
    public async Task A_key_that_is_not_a_plain_name_keeps_its_brackets()
    {
        var ct = TestContext.Current.CancellationToken;
        using var client = Api.CreateClient();

        using var response = await client.PostAsync("/api/sample/bodies/dictionary", Json("""{ "my key": "many" }"""), ct);

        await AssertValidationErrorsAsync(response, ("['my key']", ["invalid_value"]));
    }

    // Its JSON path is "$.", which has no field name left once the root is stripped.
    [Fact]
    public async Task An_empty_key_is_an_invalid_value_of_the_whole_body()
    {
        var ct = TestContext.Current.CancellationToken;
        using var client = Api.CreateClient();

        using var response = await client.PostAsync("/api/sample/bodies/dictionary", Json("""{ "": "many" }"""), ct);

        await AssertValidationErrorsAsync(response, ("$", ["invalid_value"]));
    }

    [Fact]
    public async Task An_unparsable_query_value_is_an_invalid_value_named_as_the_client_sent_it()
    {
        var ct = TestContext.Current.CancellationToken;
        using var client = Api.CreateClient();

        using var response = await client.GetAsync("/api/sample/items?page=abc", ct);

        await AssertValidationErrorsAsync(response, ("page", ["invalid_value"]));
    }

    // CamelCasing an explicit name would report a field the client never sent and the OpenAPI document doesn't list.
    [Theory]
    [InlineData("?ID=abc", "ID")]
    [InlineData("?Lines[0].quantity=abc", "Lines[0].quantity")]
    [InlineData("?MAX=abc", "MAX")]
    [InlineData("?pageSize=abc", "pageSize")]
    public async Task An_unparsable_query_value_with_an_explicit_name_is_named_as_declared(string query, string field)
    {
        var ct = TestContext.Current.CancellationToken;
        using var client = Api.CreateClient();

        using var response = await client.GetAsync("/api/sample/names" + query, ct);

        await AssertValidationErrorsAsync(response, (field, ["invalid_value"]));
    }

    // A name that starts with $ is not a JSON path, and keeps its $.
    [Fact]
    public async Task An_unparsable_query_value_whose_name_starts_with_a_dollar_keeps_it()
    {
        var ct = TestContext.Current.CancellationToken;
        using var client = Api.CreateClient();

        using var response = await client.GetAsync("/api/sample/names?$top=abc", ct);

        await AssertValidationErrorsAsync(response, ("$top", ["invalid_value"]));
    }

    [Fact]
    public async Task An_unparsable_header_is_named_as_declared()
    {
        var ct = TestContext.Current.CancellationToken;
        using var client = Api.CreateClient();
        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/sample/names");
        request.Headers.Add("X-Request-Id", "not-a-guid");

        using var response = await client.SendAsync(request, ct);

        await AssertValidationErrorsAsync(response, ("X-Request-Id", ["invalid_value"]));
    }

    private static StringContent Json(string body) => new(body, Encoding.UTF8, "application/json");

    private static async Task AssertValidationErrorsAsync(
        HttpResponseMessage response,
        params (string Field, string[] Codes)[] expected)
    {
        var ct = TestContext.Current.CancellationToken;

        using var body = await response.ReadProblemAsync(HttpStatusCode.BadRequest, ct);
        var root = body.RootElement;
        Assert.Equal("common.validation_failed", body.Code());

        var errors = root.GetProperty("errors")
            .EnumerateObject()
            .Select(field => (field.Name, field.Value.EnumerateArray().Select(code => code.GetString()!).ToArray()))
            .ToArray();
        Assert.Equal(expected.Select(e => (e.Field, e.Codes)), errors);
    }
}
