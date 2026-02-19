using Confluent.Kafka;
using System.Text.Json;

namespace BankMore.Tarifas.Worker.Services;

public class KafkaConsumerService : BackgroundService
{
    private readonly ILogger<KafkaConsumerService> _logger;
    private readonly IConfiguration _configuration;
    private readonly IServiceProvider _serviceProvider;
    private IConsumer<string, string>? _consumer;

    public KafkaConsumerService(
        ILogger<KafkaConsumerService> logger,
        IConfiguration configuration,
        IServiceProvider serviceProvider)
    {
        _logger = logger;
        _configuration = configuration;
        _serviceProvider = serviceProvider;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var config = new ConsumerConfig
        {
            BootstrapServers = _configuration["Kafka:BootstrapServers"] ?? "localhost:9093",
            GroupId = _configuration["Kafka:GroupId"] ?? "tarifas-worker-group",
            AutoOffsetReset = AutoOffsetReset.Earliest,
            EnableAutoCommit = false,
            EnableAutoOffsetStore = false,
            MaxPollIntervalMs = 300000,
            SessionTimeoutMs = 45000
        };

        _consumer = new ConsumerBuilder<string, string>(config)
            .SetErrorHandler((_, error) => _logger.LogError("Kafka Consumer Error: {Reason}", error.Reason))
            .SetPartitionsAssignedHandler((c, partitions) =>
            {
                _logger.LogInformation("Partições atribuídas: {Partitions}",
                    string.Join(", ", partitions.Select(p => p.Partition.Value)));
            })
            .Build();

        var topic = _configuration["Kafka:Topic"] ?? "transferencias-realizadas";
        _consumer.Subscribe(topic);

        _logger.LogInformation("Kafka Consumer iniciado. Aguardando mensagens do tópico: {Topic}", topic);

        var retryCount = 0;
        const int maxRetries = 10;

        try
        {
            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    var consumeResult = _consumer.Consume(stoppingToken);

                    if (consumeResult?.Message?.Value != null)
                    {
                        await ProcessarMensagemAsync(consumeResult.Message.Value, stoppingToken);

                        _consumer.Commit(consumeResult);
                        _consumer.StoreOffset(consumeResult);
                    }

                    // Reset retry count em caso de sucesso
                    retryCount = 0;
                }
                catch (ConsumeException ex) when (ex.Error.Code == Confluent.Kafka.ErrorCode.UnknownTopicOrPart)
                {
                    retryCount++;
                    if (retryCount <= maxRetries)
                    {
                        _logger.LogWarning(
                            "Tópico {Topic} ainda não existe (tentativa {Retry}/{MaxRetries}). Aguardando 5 segundos...",
                            topic, retryCount, maxRetries);
                        await Task.Delay(TimeSpan.FromSeconds(5), stoppingToken);
                    }
                    else
                    {
                        _logger.LogWarning(
                            "Tópico {Topic} não existe após {MaxRetries} tentativas. Consumer continuará aguardando...",
                            topic, maxRetries);
                        await Task.Delay(TimeSpan.FromSeconds(30), stoppingToken);
                        retryCount = 0; // Reset para tentar novamente
                    }
                }
                catch (ConsumeException ex)
                {
                    _logger.LogError(ex, "Erro ao consumir mensagem do Kafka");
                    await Task.Delay(TimeSpan.FromSeconds(5), stoppingToken);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Erro ao processar mensagem");
                    await Task.Delay(TimeSpan.FromSeconds(1), stoppingToken);
                }
            }
        }
        catch (OperationCanceledException)
        {
            _logger.LogInformation("Kafka Consumer foi cancelado");
        }
        finally
        {
            _consumer.Close();
        }
    }

    private async Task ProcessarMensagemAsync(string mensagem, CancellationToken cancellationToken)
    {
        try
        {
            var transferencia = JsonSerializer.Deserialize<TransferenciaRealizadaMessage>(mensagem);

            if (transferencia == null)
            {
                _logger.LogWarning("Mensagem inválida recebida: {Mensagem}", mensagem);
                return;
            }

            _logger.LogInformation(
                "Transferência recebida - ID: {IdTransferencia}, Valor: {Valor}, Conta Origem: {ContaOrigem}",
                transferencia.IdTransferencia,
                transferencia.ValorTransferencia,
                transferencia.IdContaOrigem);

            // Processa a tarifa
            using var scope = _serviceProvider.CreateScope();
            var tarifaService = scope.ServiceProvider.GetRequiredService<ITarifaService>();

            await tarifaService.ProcessarTarifaTransferenciaAsync(
                transferencia.IdTransferencia,
                transferencia.IdContaOrigem,
                transferencia.ValorTransferencia,
                cancellationToken);

            _logger.LogInformation("Tarifa processada com sucesso para a transferência: {IdTransferencia}",
                transferencia.IdTransferencia);
        }
        catch (JsonException ex)
        {
            _logger.LogError(ex, "Erro ao deserializar mensagem: {Mensagem}", mensagem);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erro ao processar tarifa para mensagem: {Mensagem}", mensagem);
            throw;
        }
    }

    public override void Dispose()
    {
        _consumer?.Dispose();
        base.Dispose();
    }
}

public class TransferenciaRealizadaMessage
{
    public string IdTransferencia { get; set; } = string.Empty;
    public string IdContaOrigem { get; set; } = string.Empty;
    public string IdContaDestino { get; set; } = string.Empty;
    public decimal ValorTransferencia { get; set; }
    public DateTime DataTransferencia { get; set; }
    public string Status { get; set; } = string.Empty;
}
