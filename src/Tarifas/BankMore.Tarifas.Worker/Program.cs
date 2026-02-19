using BankMore.Shared.Core.Data;
using BankMore.Tarifas.Domain.Repositories;
using BankMore.Tarifas.Infrastructure.Data;
using BankMore.Tarifas.Infrastructure.Repositories;
using BankMore.Tarifas.Worker;
using BankMore.Tarifas.Worker.Commands;
using BankMore.Tarifas.Worker.Messaging;
using BankMore.Tarifas.Worker.Services;

var builder = Host.CreateApplicationBuilder(args);

// Configuração de Connection String
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? "Data Source=database/bankmore-tarifas.db";

// MediatR
builder.Services.AddMediatR(cfg => cfg.RegisterServicesFromAssembly(typeof(ProcessarTarifasPendentesCommand).Assembly));

// Infraestrutura
builder.Services.AddSingleton(new SqliteConnectionFactory(connectionString));
builder.Services.AddScoped<UnitOfWork>();
builder.Services.AddScoped<IUnitOfWork>(sp => sp.GetRequiredService<UnitOfWork>());
builder.Services.AddScoped<ITarifaRepository, TarifaRepository>();
builder.Services.AddScoped<IIdempotenciaRepository, IdempotenciaRepository>();

// Kafka Producer
builder.Services.AddSingleton<IKafkaProducer, KafkaProducer>();

// Serviços de Tarifa
builder.Services.AddScoped<ITarifaService, TarifaService>();

// Worker Services
builder.Services.AddHostedService<TarifasWorker>();
builder.Services.AddHostedService<KafkaConsumerService>();

var host = builder.Build();

// Inicializa o banco de dados se não existir
EnsureDatabaseCreated(connectionString);

host.Run();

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
        var sqlScriptPath = Path.Combine("database", "init-tarifas.sql");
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

