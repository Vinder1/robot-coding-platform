using Carter;
using FluentValidation;
using RobotCodingPlatform.Web.Extensions;
using RobotCodingPlatform.Web.Features.Statistics;
using RobotCodingPlatform.Web.Features.SwaggerScalar;

var builder = WebApplication.CreateBuilder(args);

builder.AddCustomSwagger();
builder.AddCustomScalar();
builder.AddCustomAuthentication();
builder.AddCustomCors();
builder.AddCustomRateLimiting();
builder.AddCustomSerilog();
builder.Services.AddValidatorsFromAssemblyContaining<Program>();

builder.ConfigureDatabase();
builder.ConfigureMassTransit();

builder.AddPlatformServices();

builder.Services.AddCarter();

var app = builder.Build();

app.Migrate();
await app.InitializeOpenSearchAsync();
app.UseCustomSerilogRequestLogging();

app.UseCustomCors();
app.UseAuthentication();
app.UseAuthorization();
app.UseCustomRateLimiting();

app.UseStaticFiles();
app.MapGet("/", () => Results.File("index.html", "text/html"));

app.MapSwaggerAndScalar();
app.MapCarter();

// SPA-роутинг: неизвестные api-пути остаются 404, остальное отдаёт index.html,
// чтобы прямые ссылки вида /challenges/{id}/run работали после перезагрузки.
app.MapFallback("/api/{**path}", () => Results.NotFound());
app.MapFallbackToFile("index.html");

app.Run();
