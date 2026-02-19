using BankMore.ContaCorrente.Application.DTOs;
using MediatR;

namespace BankMore.ContaCorrente.Application.Queries;

public class ConsultarSaldoQuery : IRequest<ConsultarSaldoResponse>
{
    public int NumeroConta { get; set; }
}
