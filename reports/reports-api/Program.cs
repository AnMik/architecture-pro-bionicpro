using Microsoft.AspNetCore.Mvc;
using Minio;
using reports_api;

var builder = WebApplication.CreateBuilder(args);

builder.Services
    .AddCors(options => options.AddDefaultPolicy(policy => policy.AllowAnyOrigin().AllowAnyMethod().AllowAnyHeader()))
    .AddSingleton<IMinioClient>(
        _ => new MinioClient().WithEndpoint("minio:9000").WithCredentials("minio_user", "minio_password").Build())
    .AddSingleton<ReportService>();

var app = builder.Build();

app.UseCors();

app.MapGet(
    "/api/report/{userId}",
    async (
        [FromRoute] int userId,
        [FromQuery] ReportSource? reportSource,
        [FromServices] ReportService reportService,
        CancellationToken ct = default) =>
    {
        try
        {
            var response = await reportService.GetOrGenerateReport(userId, reportSource ?? ReportSource.Debezium, ct);
            return Results.Ok(response);
        }
        catch (Exception ex)
        {
            return Results.BadRequest(new { error = ex.Message });
        }
    });

app.MapGet(
    "/api/report/{userId}/debug",
    async (
        [FromRoute] int userId, 
        [FromQuery] ReportSource? reportSource, 
        [FromServices] ReportService reportService, 
        CancellationToken ct = default) =>
    {
        try
        {
            var response = await reportService.GenerateReport(userId, reportSource ?? ReportSource.Debezium, ct);
            return Results.File(response, "application/pdf");
        }
        catch (Exception ex)
        {
            return Results.BadRequest(new { error = ex.Message });
        }
    });

app.Run();
