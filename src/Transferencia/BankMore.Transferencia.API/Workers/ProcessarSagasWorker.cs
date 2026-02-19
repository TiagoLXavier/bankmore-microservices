using BankMore.Transferencia.API.Commands;
using MediatR;

namespace BankMore.Transferencia.API.Workers;

public class ProcessarSagasWorker : BackgroundService
{
    private readonly ILogger<ProcessarSagasWorker> _logger;
    private readonly IServiceProvider _serviceProvider;
    private readonly TimeSpan _interval;

    public ProcessarSagasWorker(
        ILogger<ProcessarSagasWorker> logger,
        IServiceProvider serviceProvider,
        IConfiguration configuration)
    {
        _logger = logger;
        _serviceProvider = serviceProvider;

        // Intervalo configurável (padrão: 10 segundos para processamento rápido)
        var intervalSeconds = configuration.GetValue<int>("SagaProcessor:IntervalSeconds", 10);
        _interval = TimeSpan.FromSeconds(intervalSeconds);
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("Saga Processor Worker iniciado. Intervalo: {Interval}", _interval);

        // Aguarda um pouco antes de começar a processar
        await Task.Delay(TimeSpan.FromSeconds(5), stoppingToken);

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await ProcessarSagasPendentesAsync(stoppingToken);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erro crítico no processamento de sagas");
            }

            await Task.Delay(_interval, stoppingToken);
        }

        _logger.LogInformation("Saga Processor Worker parado");
    }

    private async Task ProcessarSagasPendentesAsync(CancellationToken cancellationToken)
    {
        using var scope = _serviceProvider.CreateScope();
        var mediator = scope.ServiceProvider.GetRequiredService<IMediator>();

        _logger.LogDebug("Iniciando ciclo de processamento de sagas...");

        var command = new ProcessarSagasPendentesCommand();
        var processadas = await mediator.Send(command, cancellationToken);

        if (processadas > 0)
        {
            _logger.LogInformation("Ciclo concluído. Sagas processadas: {Count}", processadas);
        }
    }

    public override Task StartAsync(CancellationToken cancellationToken)
    {
        _logger.LogInformation("Saga Processor Worker está sendo inicializado...");
        return base.StartAsync(cancellationToken);
    }

    public override Task StopAsync(CancellationToken cancellationToken)
    {
        _logger.LogInformation("Saga Processor Worker está sendo finalizado...");
        return base.StopAsync(cancellationToken);
    }
}
