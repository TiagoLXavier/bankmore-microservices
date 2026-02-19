using BankMore.ContaCorrente.Application.Commands;
using MediatR;

namespace BankMore.ContaCorrente.API.Services;

public class TarifaContaCorrenteService : ITarifaContaCorrenteService
{
    private readonly IMediator _mediator;
    private readonly ILogger<TarifaContaCorrenteService> _logger;

    public TarifaContaCorrenteService(
        IMediator mediator,
        ILogger<TarifaContaCorrenteService> logger)
    {
        _mediator = mediator;
        _logger = logger;
    }

    public async Task DebitarTarifaAsync(
        string idContaCorrente,
        decimal valorTarifa,
        string idTarifa,
        string tipoTarifa,
        CancellationToken cancellationToken = default)
    {
        try
        {
            _logger.LogInformation(
                "Iniciando débito de tarifa - Conta: {IdConta}, Valor: {Valor}, Tipo: {Tipo}",
                idContaCorrente,
                valorTarifa,
                tipoTarifa);

            // O IdContaCorrente já é o número da conta
            var numeroConta = int.Parse(idContaCorrente);

            var command = new RealizarMovimentoCommand
            {
                IdRequisicao = $"tarifa-{idTarifa}",
                NumeroConta = numeroConta,
                TipoMovimento = 'D', // D = Débito
                Valor = valorTarifa
            };

            await _mediator.Send(command, cancellationToken);

            _logger.LogInformation(
                "Tarifa debitada com sucesso - Conta: {IdConta}, Valor: {Valor}",
                idContaCorrente,
                valorTarifa);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex,
                "Erro ao debitar tarifa - Conta: {IdConta}, ID Tarifa: {IdTarifa}",
                idContaCorrente,
                idTarifa);
            throw;
        }
    }
}
