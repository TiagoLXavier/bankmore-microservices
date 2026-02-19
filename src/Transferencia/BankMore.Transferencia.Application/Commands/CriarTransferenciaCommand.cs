using BankMore.Transferencia.Application.DTOs;
using MediatR;

namespace BankMore.Transferencia.Application.Commands;

public class CriarTransferenciaCommand : IRequest<CriarTransferenciaResponse>
{
    public string IdRequisicao { get; set; } = string.Empty;
    public string IdContaOrigem { get; set; } = string.Empty;
    public string IdContaDestino { get; set; } = string.Empty;
    public decimal Valor { get; set; }
}
