using BankMore.Transferencia.API.Middleware;
using BankMore.Transferencia.API.Services;
using BankMore.Transferencia.API.Workers;
using BankMore.Transferencia.API.Commands;
using BankMore.Transferencia.Application.Commands;
using BankMore.Transferencia.Application.Messaging;
using BankMore.Transferencia.Application.Services;
using BankMore.Transferencia.Application.Validators;
using BankMore.Transferencia.Domain.Repositories;
using BankMore.Transferencia.Infrastructure.Data;
using BankMore.Transferencia.Infrastructure.Messaging;
using BankMore.Transferencia.Infrastructure.Repositories;
using BankMore.Shared.Core.Data;
using FluentValidation;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using System.Text;

var builder = WebApplication.CreateBuilder(args);

// Configuração de Connection String
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? "Data Source=database/bankmore-transferencia.db";

// Services
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();

// Swagger com configuração JWT
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "BankMore - Transferência API",
        Version = "v1",
        Description = "API para gerenciamento de transferências do BankMore"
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

// MediatR - Inclui assemblies da Application e API
builder.Services.AddMediatR(cfg =>
{
    cfg.RegisterServicesFromAssembly(typeof(CriarTransferenciaCommand).Assembly);
    cfg.RegisterServicesFromAssembly(typeof(ProcessarSagasPendentesCommand).Assembly);
});

// FluentValidation
builder.Services.AddValidatorsFromAssemblyContaining<CriarTransferenciaCommandValidator>();

// Infraestrutura
builder.Services.AddSingleton(new SqliteConnectionFactory(connectionString));
builder.Services.AddScoped<UnitOfWork>();
builder.Services.AddScoped<IUnitOfWork>(sp => sp.GetRequiredService<UnitOfWork>());
builder.Services.AddScoped<ITransferenciaRepository, TransferenciaRepository>();

// JWT Handler para autenticação entre serviços
builder.Services.AddTransient<BankMore.Transferencia.API.Handlers.JwtAuthenticationHandler>();

// HttpClient para ContaCorrente API
var contaCorrenteBaseUrl = builder.Configuration["ContaCorrenteApi:BaseUrl"] ?? "http://conta-corrente-api:8080";
builder.Services.AddHttpClient<IContaCorrenteService, ContaCorrenteService>(client =>
{
    client.BaseAddress = new Uri(contaCorrenteBaseUrl);
    client.Timeout = TimeSpan.FromSeconds(30);
})
.AddHttpMessageHandler<BankMore.Transferencia.API.Handlers.JwtAuthenticationHandler>();

// Kafka
builder.Services.AddSingleton<IKafkaProducer, KafkaProducer>();

// Background Workers
builder.Services.AddHostedService<ProcessarSagasWorker>();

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
    var dbPath = connectionString.Replace("Data Source=", "");
    var directory = Path.GetDirectoryName(dbPath);

    if (!string.IsNullOrEmpty(directory) && !Directory.Exists(directory))
    {
        Directory.CreateDirectory(directory);
    }

    if (!File.Exists(dbPath))
    {
        var sqlScriptPath = Path.Combine("database", "init-transferencia.sql");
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
