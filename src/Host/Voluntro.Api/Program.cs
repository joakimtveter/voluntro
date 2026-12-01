using Microsoft.Extensions.Options;
using Voluntro.Api.Options;
using Voluntro.BuildingBlocks.Infrastructure;
using Voluntro.BuildingBlocks.Infrastructure.Outbox;
using Voluntro.Composition;

var builder = WebApplication.CreateBuilder(args);

builder.AddServiceDefaults();

builder.AddNpgsqlDataSource("voluntro");

// Options are validated when the app starts, so a missing or invalid setting stops it straight away.
builder.Services.AddOptions<AppOptions>()
    .BindConfiguration(AppOptions.SectionName)
    .ValidateOnStart();
builder.Services.AddSingleton<IValidateOptions<AppOptions>, AppOptionsValidator>();

// Add services to the container.

builder.Services.AddControllers();

// camelCase, enums as camelCase strings, nulls omitted: for controllers, ProblemDetails and the OpenAPI document.
builder.Services.AddApiJsonConventions();

// Route and query values: query parameters are documented in camelCase too (?pageSize=25), so the OpenAPI
// document matches, and enums bind from their names only, never from integers.
builder.Services.AddApiParameterConventions();

// Every error response is an RFC 9457 ProblemDetails with the request's traceId.
builder.Services.AddApiProblemDetails();

// The modules come from the one list both hosts share, so the MigrationService creates the tables of exactly these.
builder.AddModules(ModuleList.All);

// Delivers every module's outbox in the background. The API only: the MigrationService registers the same modules but
// must never deliver anything.
builder.Services.AddOutboxProcessing();

// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();

var app = builder.Build();

// Configure the HTTP request pipeline.

// First, so it catches exceptions from everything after it: an unhandled exception is a bug and becomes
// a generic 500 ProblemDetails (code common.unexpected) in every environment; the exception is logged.
app.UseExceptionHandler();

// Gives every bodyless error response (unknown route, disabled module) a ProblemDetails body.
app.UseStatusCodePages();

// Return the request's trace ID with every response, so an error report can be found in the dashboard.
// OnStarting runs just before the headers are sent, so the header survives an exception handler clearing the response.
app.Use(async (context, next) =>
{
    var traceId = context.GetTraceId();

    context.Response.OnStarting(() =>
    {
        context.Response.Headers["X-Trace-Id"] = traceId;
        return Task.CompletedTask;
    });

    await next(context);
});

// Developer tooling, Development only: the built-in OpenAPI document (/openapi/v1.json, also the source of the
// frontend's generated types) and Swagger UI (/swagger) to browse it. Swashbuckle provides only the UI.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.UseSwaggerUI(options => options.SwaggerEndpoint("/openapi/v1.json", "Voluntro API"));
}

// No UseHttpsRedirection: Caddy terminates TLS (redirects, HSTS) and talks plain HTTP to the API.

app.UseRouting();

// After routing (it needs the matched endpoint), before auth: a disabled module answers 404
// before a 401/403 could reveal that it exists.
app.UseModuleGate();

app.UseAuthorization();

app.MapControllers();

app.MapDefaultEndpoints();

app.Run();
