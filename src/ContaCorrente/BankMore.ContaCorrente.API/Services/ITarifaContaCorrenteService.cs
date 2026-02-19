namespace BankMore.ContaCorrente.API.Services;

public interface ITarifaContaCorrenteService
{
    Task DebitarTarifaAsync(
        string idContaCorrente,
        decimal valorTarifa,
        string idTarifa,
        string tipoTarifa,
        CancellationToken cancellationToken = default);
}
