using Confluent.Kafka;
using System.Text.Json;

namespace BankMore.ContaCorrente.API.Services;

public class KafkaTarifaConsumerService : BackgroundService
{
    private readonly ILogger<KafkaTarifaConsumerService> _logger;
    private readonly IConfiguration _configuration;
    private readonly IServiceProvider _serviceProvider;
    private IConsumer<string, string>? _consumer;

    public KafkaTarifaConsumerService(
        ILogger<KafkaTarifaConsumerService> logger,
        IConfiguration configuration,
        IServiceProvider serviceProvider)
    {
        _logger = logger;
        _configuration = configuration;
        _serviceProvider = serviceProvider;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        // Libera thread para permitir que o Kestrel inicie primeiro
        await Task.Yield();
        await Task.Delay(TimeSpan.FromSeconds(2), stoppingToken);

        var config = new ConsumerConfig
        {
            BootstrapServers = _configuration["Kafka:BootstrapServers"] ?? "localhost:9093",
            GroupId = _configuration["Kafka:TarifasGroupId"] ?? "conta-corrente-tarifas-group",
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

        var topic = _configuration["Kafka:TopicTarifacoesRealizadas"] ?? "tarifacoes-realizadas";
        _consumer.Subscribe(topic);

        _logger.LogInformation("Kafka Tarifa Consumer iniciado. Aguardando mensagens do tópico: {Topic}", topic);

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
                        await ProcessarTarifacaoAsync(consumeResult.Message.Value, stoppingToken);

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
                    _logger.LogError(ex, "Erro ao processar mensagem de tarifação");
                    await Task.Delay(TimeSpan.FromSeconds(1), stoppingToken);
                }
            }
        }
        catch (OperationCanceledException)
        {
            _logger.LogInformation("Kafka Tarifa Consumer foi cancelado");
        }
        finally
        {
            _consumer.Close();
        }
    }

    private async Task ProcessarTarifacaoAsync(string mensagem, CancellationToken cancellationToken)
    {
        try
        {
            var tarifacao = JsonSerializer.Deserialize<TarifacaoRealizadaMessage>(mensagem);

            if (tarifacao == null)
            {
                _logger.LogWarning("Mensagem inválida recebida: {Mensagem}", mensagem);
                return;
            }

            _logger.LogInformation(
                "Tarifação recebida - ID Tarifa: {IdTarifa}, Conta: {IdConta}, Valor: {Valor}",
                tarifacao.IdTarifa,
                tarifacao.IdContaCorrente,
                tarifacao.ValorTarifado);

            // Processa o débito da tarifa na conta corrente
            using var scope = _serviceProvider.CreateScope();
            var tarifaService = scope.ServiceProvider.GetRequiredService<ITarifaContaCorrenteService>();

            await tarifaService.DebitarTarifaAsync(
                tarifacao.IdContaCorrente,
                tarifacao.ValorTarifado,
                tarifacao.IdTarifa,
                tarifacao.TipoTarifa,
                cancellationToken);

            _logger.LogInformation("Tarifa debitada com sucesso - ID Tarifa: {IdTarifa}, Conta: {IdConta}",
                tarifacao.IdTarifa,
                tarifacao.IdContaCorrente);
        }
        catch (JsonException ex)
        {
            _logger.LogError(ex, "Erro ao deserializar mensagem: {Mensagem}", mensagem);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erro ao processar débito de tarifa: {Mensagem}", mensagem);
            throw;
        }
    }

    public override void Dispose()
    {
        _consumer?.Dispose();
        base.Dispose();
    }
}

public class TarifacaoRealizadaMessage
{
    public string IdTarifa { get; set; } = string.Empty;
    public string IdContaCorrente { get; set; } = string.Empty;
    public decimal ValorTarifado { get; set; }
    public DateTime DataHoraTarifacao { get; set; }
    public string TipoTarifa { get; set; } = string.Empty;
    public string? IdTransferencia { get; set; }
}
