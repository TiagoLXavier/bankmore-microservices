using BankMore.ContaCorrente.Application.Commands;
using BankMore.ContaCorrente.Application.DTOs;
using ContaCorrenteEntity = BankMore.ContaCorrente.Domain.Aggregates.ContaCorrente.ContaCorrente;
using BankMore.ContaCorrente.Domain.Repositories;
using BankMore.ContaCorrente.Domain.ValueObjects;
using BankMore.Shared.Core.Data;
using BankMore.Shared.Core.Exceptions;
using BankMore.Shared.Core.Extensions;
using MediatR;
using Microsoft.Extensions.Logging;

namespace BankMore.ContaCorrente.Application.Handlers;

public class CadastrarContaHandler : IRequestHandler<CadastrarContaCommand, CadastrarContaResponse>
{
    private readonly IContaCorrenteRepository _contaRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ILogger<CadastrarContaHandler> _logger;

    public CadastrarContaHandler(
        IContaCorrenteRepository contaRepository,
        IUnitOfWork unitOfWork,
        ILogger<CadastrarContaHandler> logger)
    {
        _contaRepository = contaRepository;
        _unitOfWork = unitOfWork;
        _logger = logger;
    }

    public async Task<CadastrarContaResponse> Handle(CadastrarContaCommand request, CancellationToken cancellationToken)
    {
        var cpf = new Cpf(request.Cpf);

        // Verifica se já existe conta com este CPF
        var contaExistente = await _contaRepository.ObterPorCpfAsync(cpf.Valor);
        if (contaExistente != null)
        {
            throw new DomainException(ErrorCodes.ACCOUNT_ALREADY_EXISTS, "Já existe uma conta cadastrada para este CPF");
        }

        // Gera próximo número de conta
        var proximoNumeroConta = await _contaRepository.GerarProximoNumeroAsync();

        // Cria a conta
        var conta = ContaCorrenteEntity.Criar(request.Nome, cpf.Valor, request.Senha, proximoNumeroConta);

        // Persiste
        await _contaRepository.AdicionarAsync(conta);
        await _unitOfWork.CommitAsync(cancellationToken);

        _logger.LogInformation("Conta corrente criada com sucesso. Número: {NumeroConta}, CPF: {CpfMasked}, Nome: {Nome}",
            conta.Numero, cpf.Valor.MaskCpf(), request.Nome);

        return new CadastrarContaResponse
        {
            NumeroConta = conta.Numero
        };
    }
}
