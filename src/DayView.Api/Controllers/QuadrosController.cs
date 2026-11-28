using DayView.Api.Extensoes;
using DayView.Application.Dtos;
using DayView.Application.Servicos;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DayView.Api.Controllers;

/// <summary>Quadros Kanban do usuário (UC4 e UC5).</summary>
[ApiController]
[Authorize]
[Route("api/quadros")]
[Produces("application/json")]
public class QuadrosController : ControllerBase
{
    private readonly QuadroService _quadros;

    public QuadrosController(QuadroService quadros)
    {
        _quadros = quadros;
    }

    /// <summary>Lista os quadros do usuário (UC4.1), do mais antigo para o mais novo.</summary>
    [HttpGet]
    [ProducesResponseType(typeof(List<QuadroResponse>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Listar()
    {
        return Ok(await _quadros.ListarAsync(this.UsuarioId()));
    }

    /// <summary>Mostra um quadro com as 5 colunas e suas atividades (UC5.1).</summary>
    /// <response code="404">Quadro não existe ou é de outro usuário.</response>
    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(QuadroKanbanResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ObterKanban(Guid id)
    {
        return Ok(await _quadros.ObterKanbanAsync(this.UsuarioId(), id));
    }

    /// <summary>Resumo do progresso do quadro: atividades por coluna e % concluído (UC5.4).</summary>
    [HttpGet("{id:guid}/progresso")]
    [ProducesResponseType(typeof(ProgressoResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Progresso(Guid id)
    {
        return Ok(await _quadros.ObterProgressoAsync(this.UsuarioId(), id));
    }

    /// <summary>Cria um quadro novo (UC4.2). O nome não pode se repetir.</summary>
    /// <response code="409">Já existe um quadro com esse nome.</response>
    [HttpPost]
    [ProducesResponseType(typeof(QuadroResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Criar([FromBody] QuadroRequest req)
    {
        var quadro = await _quadros.CriarAsync(this.UsuarioId(), req);
        return CreatedAtAction(nameof(ObterKanban), new { id = quadro.Id }, quadro);
    }

    /// <summary>Renomeia um quadro (UC4.3).</summary>
    [HttpPut("{id:guid}")]
    [ProducesResponseType(typeof(QuadroResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Renomear(Guid id, [FromBody] QuadroRequest req)
    {
        return Ok(await _quadros.RenomearAsync(this.UsuarioId(), id, req));
    }

    /// <summary>Exclui um quadro e todas as suas atividades (UC4.4). O último quadro não pode ser excluído.</summary>
    [HttpDelete("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Excluir(Guid id)
    {
        await _quadros.ExcluirAsync(this.UsuarioId(), id);
        return NoContent();
    }
}
