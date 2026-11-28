using DayView.Api.Extensoes;
using DayView.Application.Dtos;
using DayView.Application.Servicos;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DayView.Api.Controllers;

/// <summary>Atividades do usuário: lista e Kanban (UC3 e UC5).</summary>
[ApiController]
[Authorize]
[Route("api/atividades")]
[Produces("application/json")]
public class AtividadesController : ControllerBase
{
    private readonly AtividadeService _atividades;

    public AtividadesController(AtividadeService atividades)
    {
        _atividades = atividades;
    }

    /// <summary>Lista as atividades (UC3.1). Use quadroId para ver só as de um quadro.</summary>
    /// <remarks>Cada atividade vem com a cor da coluna atual (corTexto), usada no texto da lista.</remarks>
    [HttpGet]
    [ProducesResponseType(typeof(List<AtividadeResponse>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Listar([FromQuery] Guid? quadroId)
    {
        return Ok(await _atividades.ListarAsync(this.UsuarioId(), quadroId));
    }

    /// <summary>Busca uma atividade pelo id.</summary>
    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(AtividadeResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Obter(Guid id)
    {
        return Ok(await _atividades.ObterAsync(this.UsuarioId(), id));
    }

    /// <summary>Cria uma atividade (UC3.2). Ela entra na coluna "A Fazer" do quadro.</summary>
    /// <remarks>Se quadroId não for enviado, usa o quadro padrão (o mais antigo).</remarks>
    /// <response code="400">Título vazio ou com mais de 100 caracteres.</response>
    [HttpPost]
    [ProducesResponseType(typeof(AtividadeResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Criar([FromBody] CriarAtividadeRequest req)
    {
        var atividade = await _atividades.CriarAsync(this.UsuarioId(), req);
        return CreatedAtAction(nameof(Obter), new { id = atividade.Id }, atividade);
    }

    /// <summary>Altera o título da atividade (UC3.3).</summary>
    [HttpPut("{id:guid}")]
    [ProducesResponseType(typeof(AtividadeResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> AlterarTitulo(Guid id, [FromBody] AlterarAtividadeRequest req)
    {
        return Ok(await _atividades.AlterarTituloAsync(this.UsuarioId(), id, req));
    }

    /// <summary>Exclui a atividade da lista e do Kanban (UC3.4).</summary>
    [HttpDelete("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Excluir(Guid id)
    {
        await _atividades.ExcluirAsync(this.UsuarioId(), id);
        return NoContent();
    }

    /// <summary>Move a atividade para outra coluna (UC5.2).</summary>
    /// <remarks>Colunas: 0 = A Fazer, 1 = Iniciado, 2 = Revisão, 3 = Aguardo, 4 = Feito.</remarks>
    [HttpPatch("{id:guid}/coluna")]
    [ProducesResponseType(typeof(AtividadeResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Mover(Guid id, [FromBody] MoverAtividadeRequest req)
    {
        return Ok(await _atividades.MoverAsync(this.UsuarioId(), id, req));
    }

    /// <summary>Registra data de início, data de fim e observações (UC5.3).</summary>
    /// <remarks>Datas no formato aaaa-mm-dd. A data de fim não pode ser antes da data de início.</remarks>
    [HttpPut("{id:guid}/detalhes")]
    [ProducesResponseType(typeof(AtividadeResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Detalhar(Guid id, [FromBody] DetalhesAtividadeRequest req)
    {
        return Ok(await _atividades.DetalharAsync(this.UsuarioId(), id, req));
    }
}
