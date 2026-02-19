using BankMore.Shared.Core.Domain;
using BankMore.Shared.Core.Exceptions;
using BankMore.Transferencia.Domain.Enums;
using BankMore.Transferencia.Domain.Events;

namespace BankMore.Transferencia.Domain.Aggregates.Transferencia;

public class TransferenciaSaga : AggregateRoot
{
    public string IdTransferencia { get; private set; } = null!;
    public string? IdRequisicao { get; private set; }
    public string IdContaCorrenteOrigem { get; private set; } = null!;
    public string IdContaCorrenteDestino { get; private set; } = null!;
    public decimal Valor { get; private set; }
    public StatusSaga Status { get; private set; }
    public string? EtapaAtual { get; private set; }
    public int Tentativas { get; private set; }
    public DateTime DataHoraCriacao { get; private set; }
    public DateTime DataHoraAtualizacao { get; private set; }
    public string? Erro { get; private set; }

    private readonly List<EventoSaga> _eventos = new();
    public IReadOnlyCollection<EventoSaga> Eventos => _eventos.AsReadOnly();

    private TransferenciaSaga() { }

    public static TransferenciaSaga Criar(string idContaOrigem, string idContaDestino, decimal valor, string? idRequisicao = null)
    {
        if (valor <= 0)
            throw DomainException.InvalidValue("O valor da transferência deve ser positivo e maior que zero");

        if (string.IsNullOrWhiteSpace(idContaOrigem))
            throw DomainException.InvalidAccount("Conta origem é obrigatória");

        if (string.IsNullOrWhiteSpace(idContaDestino))
            throw DomainException.InvalidAccount("Conta destino é obrigatória");

        if (idContaOrigem == idContaDestino)
            throw new DomainException(ErrorCodes.SAME_ACCOUNT_TRANSFER, "Não é permitido transferir para a mesma conta");

        var transferencia = new TransferenciaSaga
        {
            IdTransferencia = Guid.NewGuid().ToString(),
            IdRequisicao = idRequisicao,
            IdContaCorrenteOrigem = idContaOrigem,
            IdContaCorrenteDestino = idContaDestino,
            Valor = valor,
            Status = StatusSaga.Pending,
            EtapaAtual = "Iniciada",
            Tentativas = 0,
            DataHoraCriacao = DateTime.UtcNow,
            DataHoraAtualizacao = DateTime.UtcNow
        };

        transferencia.RegistrarEvento(TipoEventoSaga.SagaIniciada, "Saga de transferência iniciada");
        transferencia.AddDomainEvent(new TransferenciaCriadaEvent(
            transferencia.IdTransferencia,
            idContaOrigem,
            idContaDestino,
            valor
        ));

        return transferencia;
    }

    public void MarcarOrigemDebitada()
    {
        if (Status != StatusSaga.Pending)
            throw new DomainException(ErrorCodes.TRANSFER_FAILED, "Transferência não está no status Pending");

        Status = StatusSaga.Debited;
        EtapaAtual = "Origem debitada";
        DataHoraAtualizacao = DateTime.UtcNow;

        RegistrarEvento(TipoEventoSaga.OrigemDebitada, "Origem debitada com sucesso");
    }

    public void MarcarDestinoСreditado()
    {
        if (Status != StatusSaga.Debited)
            throw new DomainException(ErrorCodes.TRANSFER_FAILED, "Transferência não está no status Debited");

        Status = StatusSaga.Completed;
        EtapaAtual = "Concluída";
        DataHoraAtualizacao = DateTime.UtcNow;

        RegistrarEvento(TipoEventoSaga.DestinoСreditado, "Destino creditado com sucesso");
        AddDomainEvent(new TransferenciaConcluidaEvent(IdTransferencia, DateTime.UtcNow));
    }

    public void IniciarCompensacao(string motivo)
    {
        if (Status == StatusSaga.Completed || Status == StatusSaga.Compensated)
            throw new DomainException(ErrorCodes.TRANSFER_FAILED, "Não é possível compensar uma transferência concluída");

        Status = StatusSaga.Compensating;
        EtapaAtual = "Compensando";
        Erro = motivo;
        DataHoraAtualizacao = DateTime.UtcNow;

        RegistrarEvento(TipoEventoSaga.CompensacaoIniciada, $"Compensação iniciada: {motivo}");
    }

    public void MarcarCompensado()
    {
        if (Status != StatusSaga.Compensating)
            throw new DomainException(ErrorCodes.TRANSFER_FAILED, "Transferência não está em compensação");

        Status = StatusSaga.Compensated;
        EtapaAtual = "Compensada";
        DataHoraAtualizacao = DateTime.UtcNow;

        RegistrarEvento(TipoEventoSaga.Compensado, "Compensação concluída");
    }

    public void MarcarFalha(string erro)
    {
        Status = StatusSaga.Failed;
        EtapaAtual = "Falhou";
        Erro = erro;
        Tentativas++;
        DataHoraAtualizacao = DateTime.UtcNow;

        RegistrarEvento(TipoEventoSaga.Falha, $"Falha: {erro}");
        AddDomainEvent(new TransferenciaFalhouEvent(IdTransferencia, erro));
    }

    private void RegistrarEvento(TipoEventoSaga tipo, string descricao)
    {
        var evento = EventoSaga.Criar(IdTransferencia, tipo, descricao);
        _eventos.Add(evento);
    }

    protected override object GetId() => IdTransferencia;
}
