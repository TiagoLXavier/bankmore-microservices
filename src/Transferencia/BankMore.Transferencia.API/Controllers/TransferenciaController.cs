using BankMore.Transferencia.Application.Commands;
using BankMore.Transferencia.Application.DTOs;
using BankMore.Transferencia.Application.Queries;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BankMore.Transferencia.API.Controllers;

[ApiController]
[Route("api/transferencias")]
public class TransferenciaController : ControllerBase
{
    private readonly IMediator _mediator;

    public TransferenciaController(IMediator mediator)
    {
        _mediator = mediator;
    }

    /// <summary>
    /// Cria uma nova transferência entre contas
    /// </summary>
    [HttpPost]
    [Authorize]
    [ProducesResponseType(typeof(CriarTransferenciaResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<CriarTransferenciaResponse>> CriarTransferencia([FromBody] CriarTransferenciaRequest request)
    {
        // Obtém o ID da conta origem do token JWT
        var idContaOrigem = User.FindFirst("numeroConta")?.Value;
        
        if (string.IsNullOrEmpty(idContaOrigem))
        {
            return Unauthorized(new { ErrorCode = "USER_UNAUTHORIZED", Message = "Token inválido ou conta não identificada" });
        }

        var command = new CriarTransferenciaCommand
        {
            IdRequisicao = request.IdRequisicao,
            IdContaOrigem = idContaOrigem,
            IdContaDestino = request.IdContaDestino,
            Valor = request.Valor
        };

        var response = await _mediator.Send(command);
        return CreatedAtAction(nameof(ConsultarTransferencia), new { id = response.IdTransferencia }, response);
    }

    /// <summary>
    /// Consulta uma transferência específica
    /// </summary>
    [HttpGet("{id}")]
    [Authorize]
    [ProducesResponseType(typeof(ConsultarTransferenciaResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ConsultarTransferenciaResponse>> ConsultarTransferencia(string id)
    {
        var query = new ConsultarTransferenciaQuery { IdTransferencia = id };
        var response = await _mediator.Send(query);
        return Ok(response);
    }

    /// <summary>
    /// Lista todas as transferências de uma conta
    /// </summary>
    [HttpGet("conta/{idConta}")]
    [Authorize]
    [ProducesResponseType(typeof(List<ConsultarTransferenciaResponse>), StatusCodes.Status200OK)]
    public async Task<ActionResult<List<ConsultarTransferenciaResponse>>> ListarTransferenciasPorConta(string idConta)
    {
        var query = new ListarTransferenciasPorContaQuery { IdContaCorrente = idConta };
        var response = await _mediator.Send(query);
        return Ok(response);
    }
}
