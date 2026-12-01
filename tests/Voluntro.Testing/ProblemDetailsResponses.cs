using System.Net;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace Voluntro.Testing;

/// <summary>Reading response bodies, and the checks every ProblemDetails response shares.</summary>
public static class ProblemDetailsResponses
{
    /// <summary>The media type of every error response (RFC 9457).</summary>
    public const string ProblemJson = "application/problem+json";

    /// <summary>Parses the response body as JSON. Dispose the document.</summary>
    public static async Task<JsonDocument> ReadJsonAsync(this HttpResponseMessage response, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(response);

        await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
        return await JsonDocument.ParseAsync(stream, cancellationToken: cancellationToken);
    }

    /// <summary>
    /// Asserts that the response is a ProblemDetails with <paramref name="status"/>, both as the HTTP status and as its
    /// <c>status</c> member, and returns the body for the test's own checks (usually <c>code</c>). Dispose the document.
    /// </summary>
    public static async Task<JsonDocument> ReadProblemAsync(
        this HttpResponseMessage response,
        HttpStatusCode status,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(response);

        Assert.Equal(status, response.StatusCode);
        Assert.Equal(ProblemJson, response.Content.Headers.ContentType?.MediaType);

        var body = await response.ReadJsonAsync(cancellationToken);
        try
        {
            Assert.True(body.RootElement.TryGetProperty("status", out var member), "The problem has no status member.");
            Assert.Equal((int)status, member.GetInt32());
            return body;
        }
        catch
        {
            // The caller never gets the document when a check fails, so it can't dispose it.
            body.Dispose();
            throw;
        }
    }

    /// <summary>
    /// The problem's <c>code</c>, the module's error code (e.g. <c>sample.order.not_found</c>), or <see langword="null"/>
    /// when it has none, so <c>Assert.Equal("x.y", body.Code())</c> fails as "expected x.y, actual null".
    /// </summary>
    public static string? Code(this JsonDocument problem)
    {
        ArgumentNullException.ThrowIfNull(problem);

        return problem.RootElement.TryGetProperty("code", out var code) ? code.GetString() : null;
    }

    /// <summary>
    /// The body without its <c>traceId</c>, which differs per request by design. Two responses that must look the same
    /// (a disabled module and an unknown route) compare equal on what's left.
    /// </summary>
    public static async Task<string> ReadBodyWithoutTraceIdAsync(
        this HttpResponseMessage response,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(response);

        var body = JsonNode.Parse(await response.Content.ReadAsStringAsync(cancellationToken))!.AsObject();
        body.Remove("traceId");
        return body.ToJsonString();
    }
}
