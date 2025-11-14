using ClickHouse.Driver.ADO;
using Dapper;
using Microsoft.AspNetCore.Mvc;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddCors(
    options => options.AddDefaultPolicy(policy => policy.AllowAnyOrigin().AllowAnyMethod().AllowAnyHeader()));

var app = builder.Build();

app.UseCors();

app.MapGet(
    "/api/report/{userId}", 
    async ([FromRoute] int userId) =>
{
    await using var connection = new ClickHouseConnection("Host=olap_db;Protocol=http;Port=8123;Username=default");

    var result = await connection.QueryAsync<CrmEmgJoined>(
        @"SELECT 
            user_id UserId,
            name Name,
            phone Phone,
            email Email,
            prosthesis_type ProsthesisType,
            muscle_group MuscleGroup,
            signal_frequency SignalFrequency,
            signal_duration SignalDuration,
            signal_amplitude SignalAmplitude,
            signal_time SignalTime,
            created_at CreatedAt
          FROM crm_emg_joined
          where user_id = @userId",
        new { userId = userId });

    return Results.Ok(result);
});

app.Run();

public sealed class CrmEmgJoined
{
    public int UserId { get; set; }
    public string Name { get; set; }
    public string Phone { get; set; }
    public string Email { get; set; }
    public string ProsthesisType { get; set; }
    public string MuscleGroup { get; set; }
    public decimal SignalFrequency { get; set; }
    public long SignalDuration { get; set; }
    public decimal SignalAmplitude { get; set; }
    public DateTime SignalTime { get; set; }
    public DateTime CreatedAt { get; set; }
}
