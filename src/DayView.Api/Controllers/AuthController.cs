using DayView.Application.Dtos;
using DayView.Application.Servicos;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;



namespace DayView.Api.Controllers;

/// <summary>Cadastro, login e redefinição de senha (UC1).</summary>


[ApiController]
[Route("api/auth")]
[Produces("application/json")]
public class AuthController : ControllerBase
{
    private readonly AuthService _auth;

    public AuthController(AuthService auth)
    {
        _auth = auth;
    }

    /// <summary>Cria uma conta nova (UC1.1). Também cria o quadro padrão "Meu Quadro".</summary>
    /// <response code="201">Conta criada.</response>
    /// <response code="400">Dados inválidos (e-mail, nome ou senha fora do padrão).</response>
    /// <response code="409">E-mail já cadastrado.</response>
    [HttpPost("cadastro")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(UsuarioResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Cadastro([FromBody] CadastroRequest req)
    {
        var usuario = await _auth.CadastrarAsync(req);
        return StatusCode(StatusCodes.Status201Created, usuario);
    }

    /// <summary>Entra no sistema com e-mail e senha (UC1.2) e devolve o token JWT.</summary>
    /// <remarks>Após 5 senhas erradas seguidas, o login fica bloqueado por 5 minutos (e +5 a cada nova série).</remarks>
    /// <response code="200">Login feito. Use o token no botão Authorize.</response>
    /// <response code="401">E-mail ou senha incorretos.</response>
    /// <response code="429">Login bloqueado temporariamente.</response>


    //exemplo claro de como reconhecemos um endpoint no código
    //Juntando os dois, temos o endpoint `POST /api/auth/login`
    
    [HttpPost("login")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(LoginResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status429TooManyRequests)]
    public async Task<IActionResult> Login([FromBody] LoginRequest req)
    {
        return Ok(await _auth.LoginAsync(req));
    }

    /// <summary>Pede o e-mail com o link para criar uma nova senha (UC1.3).</summary>
    /// <remarks>Por segurança, a resposta é a mesma exista ou não o e-mail. O link vale 30 minutos.</remarks>
    /// <response code="200">Pedido registrado.</response>
    /// <response code="400">E-mail inválido ou novo pedido feito antes de 5 minutos.</response>
    /// <response code="503">Não foi possível enviar o e-mail.</response>
    [HttpPost("esqueci-senha")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(MensagemResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status503ServiceUnavailable)]
    public async Task<IActionResult> EsqueciSenha([FromBody] EsqueciSenhaRequest req)
    {
        await _auth.EsqueciSenhaAsync(req);
        return Ok(new MensagemResponse("Se o e-mail estiver cadastrado, enviamos um link para criar uma nova senha."));
    }

    /// <summary>Define a nova senha usando o código recebido por e-mail (UC1.3).</summary>
    /// <response code="200">Senha alterada.</response>
    /// <response code="400">Link inválido ou expirado, ou senha fora do padrão.</response>
    [HttpPost("redefinir-senha")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(MensagemResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> RedefinirSenha([FromBody] RedefinirSenhaRequest req)
    {
        await _auth.RedefinirSenhaAsync(req);
        return Ok(new MensagemResponse("Senha alterada com sucesso. Agora você já pode entrar."));
    }

    /// <summary>Encerra a sessão (UC1.4).</summary>
    /// <remarks>O token é apagado pelo navegador; ele expira sozinho em 60 minutos.</remarks>
    /// <response code="204">Sessão encerrada.</response>
    [HttpPost("logout")]
    [Authorize]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public IActionResult Logout()
    {
        return NoContent();
    }
}
