using DayView.Application.Dtos;
using DayView.Domain.Exceptions;

namespace DayView.Tests;

public class AuthServiceTests
{
    [Fact] // RN17: ao se cadastrar, o usuário ganha o quadro padrão
    public async Task Cadastro_CriaQuadroPadrao()
    {
        var f = new Fabrica();
        var usuarioId = await f.CriarUsuarioAsync();

        var quadros = await f.Quadros.ListarAsync(usuarioId);

        Assert.Single(quadros);
        Assert.Equal("Meu Quadro", quadros[0].Nome);
    }

    [Fact] // RN02: e-mail único
    public async Task Cadastro_ComEmailRepetido_DaConflito()
    {
        var f = new Fabrica();
        await f.CriarUsuarioAsync("ana@email.com");

        await Assert.ThrowsAsync<ConflitoException>(() => f.CriarUsuarioAsync("ana@email.com"));
    }

    [Fact] // RN25: senha precisa ser forte
    public async Task Cadastro_ComSenhaFraca_DaErro()
    {
        var f = new Fabrica();
        var pedido = new CadastroRequest("Ana", "ana@email.com", "abc", "abc");

        await Assert.ThrowsAsync<ErroNegocioException>(() => f.Auth.CadastrarAsync(pedido));
    }

    [Fact] // RN22: 5 senhas erradas seguidas bloqueiam o login, mesmo com a senha certa
    public async Task Login_BloqueiaDepoisDe5Falhas()
    {
        var f = new Fabrica();
        await f.CriarUsuarioAsync("ana@email.com");

        for (var i = 0; i < 5; i++)
            await Assert.ThrowsAsync<NaoAutenticadoException>(
                () => f.Auth.LoginAsync(new LoginRequest("ana@email.com", "Errada123")));

        await Assert.ThrowsAsync<AcessoBloqueadoException>(
            () => f.Auth.LoginAsync(new LoginRequest("ana@email.com", "Senha123")));
    }

    [Fact]
    public async Task Login_ComDadosCertos_DevolveToken()
    {
        var f = new Fabrica();
        await f.CriarUsuarioAsync("ana@email.com");

        var resposta = await f.Auth.LoginAsync(new LoginRequest("ana@email.com", "Senha123"));

        Assert.Equal("token-de-teste", resposta.Token);
        Assert.Equal("Ana", resposta.Usuario.Nome);
    }

    [Fact] // RN23 e RN24: redefinição de senha pelo link
    public async Task RedefinirSenha_ComLinkValido_TrocaASenha()
    {
        var f = new Fabrica();
        await f.CriarUsuarioAsync("ana@email.com");

        await f.Auth.EsqueciSenhaAsync(new EsqueciSenhaRequest("ana@email.com"));
        var token = f.Email.UltimoToken;
        Assert.NotNull(token);

        await f.Auth.RedefinirSenhaAsync(new RedefinirSenhaRequest("ana@email.com", token, "NovaSenha456", "NovaSenha456"));

        var resposta = await f.Auth.LoginAsync(new LoginRequest("ana@email.com", "NovaSenha456"));
        Assert.NotNull(resposta.Token);

        // o link só vale uma vez
        await Assert.ThrowsAsync<ErroNegocioException>(
            () => f.Auth.RedefinirSenhaAsync(new RedefinirSenhaRequest("ana@email.com", token, "Outra789Senha", "Outra789Senha")));
    }

    [Fact] // RN23: novo link só depois de 5 minutos
    public async Task EsqueciSenha_DuasVezesSeguidas_BloqueiaOSegundoPedido()
    {
        var f = new Fabrica();
        await f.CriarUsuarioAsync("ana@email.com");

        await f.Auth.EsqueciSenhaAsync(new EsqueciSenhaRequest("ana@email.com"));

        await Assert.ThrowsAsync<ErroNegocioException>(
            () => f.Auth.EsqueciSenhaAsync(new EsqueciSenhaRequest("ana@email.com")));
        Assert.Equal(1, f.Email.TotalEnviados);
    }

    [Fact] // e-mail que não existe: não envia nada e não avisa
    public async Task EsqueciSenha_ComEmailInexistente_NaoEnviaEmail()
    {
        var f = new Fabrica();

        await f.Auth.EsqueciSenhaAsync(new EsqueciSenhaRequest("ninguem@email.com"));

        Assert.Equal(0, f.Email.TotalEnviados);
    }
}
