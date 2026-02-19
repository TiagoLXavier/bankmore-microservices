namespace BankMore.Tarifas.Worker.Services;

public interface ITarifaService
{
    Task ProcessarTarifaTransferenciaAsync(
        string idTransferencia,
        string idContaOrigem,
        decimal valorTransferencia,
        CancellationToken cancellationToken = default);
}
