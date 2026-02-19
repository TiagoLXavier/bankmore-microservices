using MediatR;

namespace BankMore.ContaCorrente.Application.Commands;

public class InativarContaCommand : IRequest<Unit>
{
    public int NumeroConta { get; set; }
    public string Senha { get; set; } = string.Empty;
}
