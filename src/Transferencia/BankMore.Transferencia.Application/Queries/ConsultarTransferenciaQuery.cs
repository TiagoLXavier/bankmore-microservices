using BankMore.Transferencia.Application.DTOs;
using MediatR;

namespace BankMore.Transferencia.Application.Queries;

public class ConsultarTransferenciaQuery : IRequest<ConsultarTransferenciaResponse>
{
    public string IdTransferencia { get; set; } = string.Empty;
}
