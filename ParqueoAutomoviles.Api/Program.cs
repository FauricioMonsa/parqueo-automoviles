using Microsoft.EntityFrameworkCore;
using Npgsql;
using System.Text.Json.Serialization;
using ParqueoAutomoviles.Api.Hubs;
using ParqueoAutomoviles.BusinessLogic.Contracts;
using ParqueoAutomoviles.BusinessLogic.Repositories;
using ParqueoAutomoviles.Model;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers(options =>
    options.SuppressImplicitRequiredAttributeForNonNullableReferenceTypes = true)
    .AddJsonOptions(options =>
        options.JsonSerializerOptions.ReferenceHandler = ReferenceHandler.IgnoreCycles);

builder.Services.AddSignalR();
var allowedOrigins = builder.Configuration
    .GetSection("Cors:AllowedOrigins")
    .Get<string[]>() ?? [];
builder.Services.AddCors(options =>
    options.AddPolicy("WebClient", policy =>
        policy.WithOrigins(allowedOrigins)
            .AllowCredentials()
            .AllowAnyHeader()
            .AllowAnyMethod()));

var dataSource = builder.Configuration["DataSource"] ?? "EfCore";

switch (dataSource)
{
    case "EfCore":
        var connectionString = builder.Configuration.GetConnectionString("MySecretPostgresConnection");
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new InvalidOperationException(
                "Falta configurar ConnectionStrings:MySecretPostgresConnection en los secretos del usuario.");
        }

        var npgsqlDataSourceBuilder = new NpgsqlDataSourceBuilder(connectionString);
        npgsqlDataSourceBuilder.MapEnum<PRQTipoAutomovil>("user_08.PRQTipoAutomovil");
        var npgsqlDataSource = npgsqlDataSourceBuilder.Build();
        builder.Services.AddSingleton(npgsqlDataSource);
        builder.Services.AddDbContext<ParqueoAutomovilesContext>((serviceProvider, options) =>
            options.UseNpgsql(
                serviceProvider.GetRequiredService<NpgsqlDataSource>(),
                npgsqlOptions => npgsqlOptions.MapEnum<PRQTipoAutomovil>("user_08.PRQTipoAutomovil")));
        builder.Services.AddScoped<IPrqUsuarioRepository, EfCorePrqUsuarioRepository>();
        builder.Services.AddScoped<PrqRepositorySet>(serviceProvider =>
            PrqRepositoryFactory.FromEfCore(serviceProvider.GetRequiredService<ParqueoAutomovilesContext>()));
        break;
    case "Json":
        var databaseFolder = Path.GetFullPath(Path.Combine(
            builder.Environment.ContentRootPath,
            builder.Configuration["JsonDatabaseFolder"] ?? "../database"));
        builder.Services.AddScoped<PrqRepositorySet>(_ => PrqRepositoryFactory.FromJson(databaseFolder));
        break;
    default:
        throw new InvalidOperationException("La configuración DataSource debe ser 'EfCore' o 'Json'.");
}

builder.Services.AddScoped<IPrqAutomovilesRepository>(serviceProvider =>
    serviceProvider.GetRequiredService<PrqRepositorySet>().Automoviles);
builder.Services.AddScoped<IPrqParqueoRepository>(serviceProvider =>
    serviceProvider.GetRequiredService<PrqRepositorySet>().Parqueos);
builder.Services.AddScoped<IPrqIngresoAutomovilesRepository>(serviceProvider =>
    serviceProvider.GetRequiredService<PrqRepositorySet>().Ingresos);

var app = builder.Build();

app.UseRouting();
app.UseCors("WebClient");

app.MapControllers();
app.MapHub<StatisticsHub>("/hubs/statistics");

app.Run();
