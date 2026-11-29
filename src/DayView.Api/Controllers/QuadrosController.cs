using DayView.Api.Extensoes;
using DayView.Application.Dtos;
using DayView.Application.Servicos;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DayView.Api.Controllers;

/// <summary>
/// Gerencia os quadros Kanban do usuário autenticado.
/// Permite listar, consultar, criar, renomear e excluir quadros,
/// além de acompanhar o progresso das atividades.
/// Casos de uso: UC4 e UC5.
/// </summary>
[ApiController]
[Authorize]
[Route("api/quadros")]
[Produces("application/json")]
public class QuadrosController : ControllerBase
{
    // Serviço responsável pelas operações e regras de negócio dos quadros.
    private readonly QuadroService _quadros;

    /// <summary>
    /// Recebe o serviço de quadros por injeção de dependência.
    /// </summary>
    public QuadrosController(QuadroService quadros)
    {
        _quadros = quadros;
    }

    /// <summary>
    /// Lista os quadros do usuário autenticado,
    /// do mais antigo para o mais recente.
    /// Caso de uso: UC4.1.
    /// </summary>
    [HttpGet]
    [ProducesResponseType(typeof(List<QuadroResponse>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Listar()
    {
        return Ok(await _quadros.ListarAsync(this.UsuarioId()));
    }

    /// <summary>
    /// Consulta um quadro pelo seu identificador e retorna
    /// suas cinco colunas Kanban com as respectivas atividades.
    /// Caso de uso: UC5.1.
    /// </summary>
    /// <response code="404">
    /// O quadro não existe ou não pertence ao usuário autenticado.
    /// </response>
    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(QuadroKanbanResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ObterKanban(Guid id)
    {
        return Ok(await _quadros.ObterKanbanAsync(this.UsuarioId(), id));
    }

    /// <summary>
    /// Retorna um resumo do progresso do quadro, incluindo
    /// a quantidade de atividades por coluna e o percentual concluído.
    /// Caso de uso: UC5.4.
    /// </summary>
    [HttpGet("{id:guid}/progresso")]
    [ProducesResponseType(typeof(ProgressoResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Progresso(Guid id)
    {
        return Ok(await _quadros.ObterProgressoAsync(this.UsuarioId(), id));
    }

    /// <summary>
    /// Cria um novo quadro para o usuário autenticado.
    /// O nome deve ser único entre os quadros desse usuário.
    /// Caso de uso: UC4.2.
    /// </summary>
    /// <response code="409">
    /// Já existe um quadro com o nome informado.
    /// </response>
    [HttpPost]
    [ProducesResponseType(typeof(QuadroResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Criar([FromBody] QuadroRequest req)
    {
        // Cria o quadro e recebe os dados do registro criado.
        var quadro = await _quadros.CriarAsync(this.UsuarioId(), req);

        // Retorna HTTP 201 e informa a rota para consultar o quadro criado.
        return CreatedAtAction(nameof(ObterKanban), new { id = quadro.Id }, quadro);
    }

    /// <summary>
    /// Atualiza o nome de um quadro existente do usuário autenticado.
    /// Caso de uso: UC4.3.
    /// </summary>
    [HttpPut("{id:guid}")]
    [ProducesResponseType(typeof(QuadroResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Renomear(Guid id, [FromBody] QuadroRequest req)
    {
        return Ok(await _quadros.RenomearAsync(this.UsuarioId(), id, req));
    }

    /// <summary>
    /// Exclui um quadro e todas as atividades associadas a ele.
    /// O usuário deve manter pelo menos um quadro cadastrado,
    /// portanto o último quadro não pode ser excluído.
    /// Caso de uso: UC4.4.
    /// </summary>
    [HttpDelete("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Excluir(Guid id)
    {
        await _quadros.ExcluirAsync(this.UsuarioId(), id);

        // Retorna HTTP 204, indicando que a exclusão foi concluída sem conteúdo na resposta.
        return NoContent();
    }
}
