using DayView.Api.Extensoes;
using DayView.Application.Dtos;
using DayView.Application.Servicos;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DayView.Api.Controllers;

/// <summary>Perfil do usuário logado (UC2).</summary>
[ApiController]
[Authorize]
[Route("api/usuarios")]
[Produces("application/json")]
public class UsuariosController : ControllerBase
{
    private readonly UsuarioService _usuarios;

    public UsuariosController(UsuarioService usuarios)
    {
        _usuarios = usuarios;
    }

    /// <summary>Consulta o perfil (UC2.1).</summary>
    [HttpGet("eu")]
    [ProducesResponseType(typeof(UsuarioResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Obter()
    {
        return Ok(await _usuarios.ObterAsync(this.UsuarioId()));
    }

    /// <summary>Altera o nome ou apelido (UC2.2). O e-mail não pode ser alterado.</summary>
    [HttpPut("eu")]
    [ProducesResponseType(typeof(UsuarioResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> AlterarNome([FromBody] AlterarPerfilRequest req)
    {
        return Ok(await _usuarios.AlterarNomeAsync(this.UsuarioId(), req));
    }

    /// <summary>Exclui o perfil e todos os quadros e atividades (UC2.3). Exige a senha.</summary>
    /// <response code="204">Perfil excluído.</response>
    /// <response code="400">Senha incorreta.</response>
    [HttpDelete("eu")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Excluir([FromBody] ExcluirPerfilRequest req)
    {
        await _usuarios.ExcluirAsync(this.UsuarioId(), req);
        return NoContent();
    }
}
