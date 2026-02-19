using BankMore.ContaCorrente.API.Behaviors;
using BankMore.ContaCorrente.API.Middleware;
using BankMore.ContaCorrente.API.Services;
using BankMore.ContaCorrente.Application.Commands;
using BankMore.ContaCorrente.Application.Validators;
using BankMore.ContaCorrente.Domain.Repositories;
using BankMore.ContaCorrente.Infrastructure.Data;
using BankMore.ContaCorrente.Infrastructure.Repositories;
using BankMore.Shared.Core.Data;
using FluentValidation;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using System.Text;

var builder = WebApplication.CreateBuilder(args);

// Configuração de Connection String
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? "Data Source=database/bankmore-contacorrente.db";

// Services
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();

// Swagger com configuração JWT
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "BankMore - Conta Corrente API",
        Version = "v1",
        Description = "API para gerenciamento de contas correntes do BankMore"
    });

    c.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Description = "JWT Authorization header usando o esquema Bearer. Exemplo: \"Bearer {token}\"",
        Name = "Authorization",
        In = ParameterLocation.Header,
        Type = SecuritySchemeType.ApiKey,
        Scheme = "Bearer"
    });

    c.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        {
            new OpenApiSecurityScheme
            {
                Reference = new OpenApiReference
                {
                    Type = ReferenceType.SecurityScheme,
                    Id = "Bearer"
                }
            },
            Array.Empty<string>()
        }
    });
});

// MediatR
builder.Services.AddMediatR(cfg =>
{
    cfg.RegisterServicesFromAssembly(typeof(CadastrarContaCommand).Assembly);
    cfg.AddOpenBehavior(typeof(IdempotencyBehavior<,>));
});

// FluentValidation
builder.Services.AddValidatorsFromAssemblyContaining<CadastrarContaCommandValidator>();

// Infraestrutura
builder.Services.AddSingleton(new SqliteConnectionFactory(connectionString));
builder.Services.AddScoped<UnitOfWork>();
builder.Services.AddScoped<IUnitOfWork>(sp => sp.GetRequiredService<UnitOfWork>());
builder.Services.AddScoped<IContaCorrenteRepository, ContaCorrenteRepository>();
builder.Services.AddScoped<IIdempotenciaRepository, IdempotenciaRepository>();

// Redis Cache
var redisConnectionString = builder.Configuration["Redis:ConnectionString"] 
    ?? Environment.GetEnvironmentVariable("Redis__ConnectionString")
    ?? "localhost:6379";
builder.Services.AddStackExchangeRedisCache(options =>
{
    options.Configuration = redisConnectionString;
    options.InstanceName = "BankMore:ContaCorrente:";
});
builder.Services.AddScoped<ICacheService, RedisCacheService>();

// Serviços de Tarifa
builder.Services.AddScoped<ITarifaContaCorrenteService, TarifaContaCorrenteService>();

// Kafka Consumer para Tarifas
builder.Services.AddHostedService<KafkaTarifaConsumerService>();

// JWT Authentication
var jwtSecret = builder.Configuration["JWT_SECRET"] ?? Environment.GetEnvironmentVariable("JWT_SECRET")
    ?? "BankMore_SuperSecret_Key_2024_Development_Only_Change_In_Production";
var jwtKey = Encoding.ASCII.GetBytes(jwtSecret);

builder.Services.AddAuthentication(options =>
{
    options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
    options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
})
.AddJwtBearer(options =>
{
    options.RequireHttpsMetadata = false;
    options.SaveToken = true;
    options.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuerSigningKey = true,
        IssuerSigningKey = new SymmetricSecurityKey(jwtKey),
        ValidateIssuer = false,
        ValidateAudience = false,
        ValidateLifetime = true,
        ClockSkew = TimeSpan.Zero
    };
});

builder.Services.AddAuthorization();

// CORS
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowAll", policy =>
    {
        policy.AllowAnyOrigin()
              .AllowAnyMethod()
              .AllowAnyHeader();
    });
});

var app = builder.Build();

// Middleware Pipeline
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

// Middleware de tratamento de exceções
app.UseMiddleware<ExceptionHandlingMiddleware>();

app.UseCors("AllowAll");

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

// Inicializa o banco de dados se não existir
EnsureDatabaseCreated(connectionString);

app.Run();

static void EnsureDatabaseCreated(string connectionString)
{
    try
    {
        var dbPath = connectionString.Replace("Data Source=", "");
        var directory = Path.GetDirectoryName(dbPath);

        if (!string.IsNullOrEmpty(directory) && !Directory.Exists(directory))
        {
            Directory.CreateDirectory(directory);
        }

        if (!File.Exists(dbPath))
        {
            var sqlScriptPath = Path.Combine("database", "init-contacorrente.sql");
            if (File.Exists(sqlScriptPath))
            {
                var sql = File.ReadAllText(sqlScriptPath);
                using var connection = new Microsoft.Data.Sqlite.SqliteConnection(connectionString);
                connection.Open();
                using var command = connection.CreateCommand();
                command.CommandText = sql;
                command.ExecuteNonQuery();
            }
        }
    }
    catch (Exception ex)
    {
        Console.WriteLine($"Erro ao criar banco de dados: {ex.Message}");
        // Não lança exceção para não impedir o startup
    }
}
