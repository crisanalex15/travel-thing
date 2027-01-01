using Itinerar.Api.RateLimiting;
using Itinerar.Application;
using Itinerar.Application.Common;
using Itinerar.Infrastructure;
using Microsoft.AspNetCore.Cors.Infrastructure;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.Options;
using Scalar.AspNetCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);

// Enum-urile din API (tipul de carburant, sursa prețului) ies ca text: „benzina”, „gpl”, „benzinaPremium”.
// Numerele sunt doar numere (nu și text ca „7”), ca tipurile generate pentru web să fie `number`.
static void ConfigureJson(JsonSerializerOptions json)
{
    json.Converters.Add(new JsonStringEnumConverter(JsonNamingPolicy.CamelCase));
    json.NumberHandling = JsonNumberHandling.Strict;
}

builder.Services.AddControllers().AddJsonOptions(o => ConfigureJson(o.JsonSerializerOptions));
builder.Services.ConfigureHttpJsonOptions(o => ConfigureJson(o.SerializerOptions));
builder.Services.AddOpenApi();

// Toate erorile ies ca ProblemDetails (RFC 9457), fără detalii interne (design.md, decizia 11).
builder.Services.AddProblemDetails();
builder.Services.AddTripEstimateRateLimit();

// CORS: cereri cu credențiale (cookie-ul de refresh) doar de la aplicația web (design.md, decizia 6).
builder.Services.AddCors();
builder.Services.AddOptions<CorsOptions>()
    .Configure<IOptions<WebOptions>>((cors, web) => cors.AddDefaultPolicy(policy => policy
        .WithOrigins(new Uri(web.Value.BaseUrl).GetLeftPart(UriPartial.Authority))
        .AllowCredentials()
        .AllowAnyHeader()
        .AllowAnyMethod()));

var app = builder.Build();

app.UseExceptionHandler();
app.UseStatusCodePages();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.MapScalarApiReference();
}

app.UseHttpsRedirection();
app.UseCors();
app.UseAuthentication();
app.UseAuthorization();
app.UseRateLimiter();

app.MapControllers();
app.MapHealthChecks("/health");

app.Run();
