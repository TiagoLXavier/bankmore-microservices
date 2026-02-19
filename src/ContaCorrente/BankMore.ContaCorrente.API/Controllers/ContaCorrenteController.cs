using BankMore.ContaCorrente.API.Services;
using BankMore.ContaCorrente.Application.Commands;
using BankMore.ContaCorrente.Application.DTOs;
using BankMore.ContaCorrente.Application.Queries;
using BankMore.Shared.Core.Exceptions;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace BankMore.ContaCorrente.API.Controllers;

[ApiController]
[Route("api/contas")]
public class ContaCorrenteController : ControllerBase
{
    private readonly IMediator _mediator;
    private readonly ICacheService _cache;

    public ContaCorrenteController(IMediator mediator, ICacheService cache)
    {
        _mediator = mediator;
        _cache = cache;
    }

    /// <summary>
    /// Cadastra uma nova conta corrente
    /// </summary>
    [HttpPost]
    [AllowAnonymous]
    [ProducesResponseType(typeof(CadastrarContaResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<CadastrarContaResponse>> CadastrarConta([FromBody] CadastrarContaRequest request)
    {
        var command = new CadastrarContaCommand
        {
            Cpf = request.Cpf,
            Nome = request.Nome,
            Senha = request.Senha
        };

        var response = await _mediator.Send(command);
        return CreatedAtAction(nameof(ConsultarSaldo), new { numeroConta = response.NumeroConta }, response);
    }

    /// <summary>
    /// Ativa uma conta corrente
    /// </summary>
    [HttpPost("{numeroConta}/ativar")]
    [Authorize]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> AtivarConta(int numeroConta)
    {
        var command = new AtivarContaCommand { NumeroConta = numeroConta };
        await _mediator.Send(command);
        
        // Invalida cache de validação da conta
        await _cache.RemoveAsync($"conta:validacao:{numeroConta}");
        
        return NoContent();
    }

    /// <summary>
    /// Inativa uma conta corrente
    /// </summary>
    [HttpPost("{numeroConta}/inativar")]
    [Authorize]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> InativarConta(int numeroConta, [FromBody] InativarContaRequest request)
    {
        var userNumeroConta = int.Parse(User.FindFirst("numeroConta")?.Value ?? "0");
        if (userNumeroConta != numeroConta)
        {
            return Forbid();
        }

        var command = new InativarContaCommand
        {
            NumeroConta = numeroConta,
            Senha = request.Senha
        };

        await _mediator.Send(command);
        
        // Invalida cache de validação da conta
        await _cache.RemoveAsync($"conta:validacao:{numeroConta}");
        
        return NoContent();
    }

    /// <summary>
    /// Consulta o saldo de uma conta corrente
    /// </summary>
    [HttpGet("{numeroConta}/saldo")]
    [Authorize]
    [ProducesResponseType(typeof(ConsultarSaldoResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ConsultarSaldoResponse>> ConsultarSaldo(int numeroConta)
    {
        var userNumeroConta = int.Parse(User.FindFirst("numeroConta")?.Value ?? "0");
        if (userNumeroConta != numeroConta)
        {
            return Forbid();
        }

        var query = new ConsultarSaldoQuery { NumeroConta = numeroConta };
        var response = await _mediator.Send(query);
        return Ok(response);
    }

    /// <summary>
    /// Realiza um movimento (crédito ou débito) em uma conta corrente
    /// </summary>
    [HttpPost("{numeroConta}/movimentos")]
    [Authorize]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> RealizarMovimento(int numeroConta, [FromBody] RealizarMovimentoRequest request)
    {
        var userNumeroConta = int.Parse(User.FindFirst("numeroConta")?.Value ?? "0");

        // Se o request não especificou o número da conta, usa o do usuário autenticado
        var contaAlvo = request.NumeroConta ?? numeroConta;

        // Se for conta diferente do usuário logado, apenas crédito é permitido
        if (contaAlvo != userNumeroConta && request.TipoMovimento != 'C')
        {
            throw new DomainException(ErrorCodes.INVALID_TYPE, 
                "Apenas operações de crédito podem ser realizadas em contas de terceiros");
        }

        var command = new RealizarMovimentoCommand
        {
            IdRequisicao = request.IdRequisicao,
            NumeroConta = contaAlvo,
            TipoMovimento = request.TipoMovimento,
            Valor = request.Valor
        };

        await _mediator.Send(command);
        return NoContent();
    }

    /// <summary>
    /// Debita valor de uma conta (endpoint interno para comunicação entre microserviços)
    /// </summary>
    [HttpPost("{numeroConta}/debitar")]
    [Authorize]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Debitar(int numeroConta, [FromBody] MovimentoInternoRequest request)
    {
        // Permite serviços internos (role Service) a operar em qualquer conta
        var isService = User.IsInRole("Service");
        if (!isService)
        {
            var userNumeroConta = int.Parse(User.FindFirst("numeroConta")?.Value ?? "0");
            if (userNumeroConta != numeroConta)
            {
                return Forbid();
            }
        }

        var command = new RealizarMovimentoCommand
        {
            IdRequisicao = request.IdRequisicao ?? Guid.NewGuid().ToString(),
            NumeroConta = numeroConta,
            TipoMovimento = 'D',
            Valor = request.Valor
        };

        await _mediator.Send(command);
        return NoContent();
    }

    /// <summary>
    /// Credita valor em uma conta (endpoint interno para comunicação entre microserviços)
    /// </summary>
    [HttpPost("{numeroConta}/creditar")]
    [Authorize]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Creditar(int numeroConta, [FromBody] MovimentoInternoRequest request)
    {
        // Permite serviços internos (role Service) a operar em qualquer conta
        var isService = User.IsInRole("Service");
        if (!isService)
        {
            var userNumeroConta = int.Parse(User.FindFirst("numeroConta")?.Value ?? "0");
            if (userNumeroConta != numeroConta)
            {
                return Forbid();
            }
        }

        var command = new RealizarMovimentoCommand
        {
            IdRequisicao = request.IdRequisicao ?? Guid.NewGuid().ToString(),
            NumeroConta = numeroConta,
            TipoMovimento = 'C',
            Valor = request.Valor
        };

        await _mediator.Send(command);
        return NoContent();
    }

    /// <summary>
    /// Valida se uma conta existe e está ativa (uso interno entre serviços)
    /// </summary>
    [HttpGet("{numeroConta}/validar")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(ValidarContaResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<ValidarContaResponse>> ValidarConta(int numeroConta)
    {
        // Verifica se é uma chamada de serviço interno
        var serviceAuth = Request.Headers["X-Service-Auth"].FirstOrDefault();
        var expectedSecret = Environment.GetEnvironmentVariable("JWT_SECRET") ?? "BankMore_SuperSecret_Key_2024_Development_Only_Change_In_Production";
        
        if (serviceAuth != expectedSecret)
        {
            return Unauthorized(new { ErrorCode = "UNAUTHORIZED", Message = "Acesso negado" });
        }

        // Tenta obter do cache primeiro
        var cacheKey = $"conta:validacao:{numeroConta}";
        var cachedResult = await _cache.GetAsync<ValidarContaResponse>(cacheKey);
        
        if (cachedResult != null)
        {
            return Ok(cachedResult);
        }

        // Se não está em cache, consulta o banco
        ValidarContaResponse response;
        try
        {
            var query = new ConsultarSaldoQuery { NumeroConta = numeroConta };
            var saldo = await _mediator.Send(query);
            
            response = new ValidarContaResponse
            {
                Existe = true,
                Ativa = true,
                NumeroConta = saldo.NumeroConta
            };
        }
        catch (DomainException ex) when (ex.ErrorCode == ErrorCodes.INVALID_ACCOUNT)
        {
            response = new ValidarContaResponse
            {
                Existe = false,
                Ativa = false,
                NumeroConta = numeroConta
            };
        }
        catch (DomainException ex) when (ex.ErrorCode == ErrorCodes.INACTIVE_ACCOUNT)
        {
            response = new ValidarContaResponse
            {
                Existe = true,
                Ativa = false,
                NumeroConta = numeroConta
            };
        }
        
        // Armazena no cache por 60 segundos
        await _cache.SetAsync(cacheKey, response, TimeSpan.FromSeconds(60));
        
        return Ok(response);
    }
}

public record MovimentoInternoRequest(decimal Valor, string? Descricao, string? IdRequisicao);
public record ValidarContaResponse
{
    public bool Existe { get; set; }
    public bool Ativa { get; set; }
    public int NumeroConta { get; set; }
}
