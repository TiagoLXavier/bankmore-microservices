using MediatR;

namespace BankMore.ContaCorrente.Application.Commands;

public class AtivarContaCommand : IRequest<Unit>
{
    public int NumeroConta { get; set; }
}
