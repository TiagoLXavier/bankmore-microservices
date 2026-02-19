using BankMore.Tarifas.Worker.Commands;
using MediatR;

namespace BankMore.Tarifas.Worker;

public class TarifasWorker : BackgroundService
{
    private readonly ILogger<TarifasWorker> _logger;
    private readonly IServiceProvider _serviceProvider;
    private readonly TimeSpan _interval;

    public TarifasWorker(
        ILogger<TarifasWorker> logger,
        IServiceProvider serviceProvider,
        IConfiguration configuration)
    {
        _logger = logger;
        _serviceProvider = serviceProvider;

        // Intervalo configurável (padrão: 5 minutos)
        var intervalMinutes = configuration.GetValue<int>("TarifasWorker:IntervalMinutes", 5);
        _interval = TimeSpan.FromMinutes(intervalMinutes);
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("Tarifas Worker iniciado. Intervalo: {Interval}", _interval);

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await ProcessarTarifasAsync(stoppingToken);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erro crítico no processamento de tarifas");
            }

            await Task.Delay(_interval, stoppingToken);
        }

        _logger.LogInformation("Tarifas Worker parado");
    }

    private async Task ProcessarTarifasAsync(CancellationToken cancellationToken)
    {
        using var scope = _serviceProvider.CreateScope();
        var mediator = scope.ServiceProvider.GetRequiredService<IMediator>();

        _logger.LogInformation("Iniciando ciclo de processamento de tarifas...");

        var command = new ProcessarTarifasPendentesCommand();
        var processadas = await mediator.Send(command, cancellationToken);

        _logger.LogInformation("Ciclo concluído. Tarifas processadas: {Count}", processadas);
    }

    public override Task StartAsync(CancellationToken cancellationToken)
    {
        _logger.LogInformation("Tarifas Worker está sendo inicializado...");
        return base.StartAsync(cancellationToken);
    }

    public override Task StopAsync(CancellationToken cancellationToken)
    {
        _logger.LogInformation("Tarifas Worker está sendo finalizado...");
        return base.StopAsync(cancellationToken);
    }
}
