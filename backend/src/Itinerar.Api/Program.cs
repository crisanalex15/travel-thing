using Itinerar.Application;
using Itinerar.Application.Common;
using Itinerar.Infrastructure;
using Microsoft.AspNetCore.Cors.Infrastructure;
using Microsoft.Extensions.Options;
using Scalar.AspNetCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);

builder.Services.AddControllers();
builder.Services.AddOpenApi();

// Toate erorile ies ca ProblemDetails (RFC 9457), fără detalii interne (design.md, decizia 11).
builder.Services.AddProblemDetails();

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

app.MapControllers();
app.MapHealthChecks("/health");

app.Run();
