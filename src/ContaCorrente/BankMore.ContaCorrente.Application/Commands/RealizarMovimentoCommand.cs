using MediatR;

namespace BankMore.ContaCorrente.Application.Commands;

public class RealizarMovimentoCommand : IRequest<Unit>
{
    public string IdRequisicao { get; set; } = string.Empty;
    public int NumeroConta { get; set; }
    public char TipoMovimento { get; set; }
    public decimal Valor { get; set; }
}
