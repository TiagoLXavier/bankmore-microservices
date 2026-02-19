using MediatR;

namespace BankMore.Transferencia.API.Commands;

public record ProcessarSagasPendentesCommand : IRequest<int>;
