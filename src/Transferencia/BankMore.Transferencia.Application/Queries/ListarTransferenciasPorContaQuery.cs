using BankMore.Transferencia.Application.DTOs;
using MediatR;

namespace BankMore.Transferencia.Application.Queries;

public class ListarTransferenciasPorContaQuery : IRequest<List<ConsultarTransferenciaResponse>>
{
    public string IdContaCorrente { get; set; } = string.Empty;
}
