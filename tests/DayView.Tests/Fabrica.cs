using DayView.Application.Dtos;
using DayView.Application.Interfaces;
using DayView.Application.Servicos;
using DayView.Domain.Entities;
using DayView.Infrastructure.Persistencia;
using DayView.Infrastructure.Repositorios;
using DayView.Infrastructure.Seguranca;
using Microsoft.EntityFrameworkCore;

namespace DayView.Tests;

/// <summary>E-mail "de mentira" para os testes: só guarda o último código gerado.</summary>
public class EmailFalso : IEnviadorEmail
{
    public string? UltimoToken { get; private set; }
    public int TotalEnviados { get; private set; }

    public Task EnviarRedefinicaoSenhaAsync(string nome, string email, string token)
    {
        UltimoToken = token;
        TotalEnviados++;
        return Task.CompletedTask;
    }
}

/// <summary>Token "de mentira" para os testes.</summary>
public class TokenFalso : ITokenService
{
    public (string Token, DateTime ExpiraEm) Gerar(Usuario usuario)
    {
        return ("token-de-teste", DateTime.UtcNow.AddHours(1));
    }
}

/// <summary>
/// Monta os serviços usando um banco em memória (sem precisar do Docker).
/// Cada teste cria uma Fabrica nova, então cada teste começa com o banco vazio.
/// </summary>
public class Fabrica
{
    public AuthService Auth { get; }
    public UsuarioService Usuarios { get; }
    public QuadroService Quadros { get; }
    public AtividadeService Atividades { get; }
    public EmailFalso Email { get; }

    public Fabrica()
    {
        var opcoes = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        var banco = new AppDbContext(opcoes);

        var usuarioRepo = new UsuarioRepositorio(banco);
        var quadroRepo = new QuadroRepositorio(banco);
        var atividadeRepo = new AtividadeRepositorio(banco);
        var hash = new BCryptHasher(4);   // custo baixo = testes rápidos
        Email = new EmailFalso();

        Auth = new AuthService(usuarioRepo, hash, new TokenFalso(), Email);
        Usuarios = new UsuarioService(usuarioRepo, hash);
        Quadros = new QuadroService(quadroRepo);
        Atividades = new AtividadeService(atividadeRepo, quadroRepo);
    }

    /// <summary>Cria um usuário (senha "Senha123") e devolve o id dele.</summary>
    public async Task<Guid> CriarUsuarioAsync(string email = "ana@email.com")
    {
        var usuario = await Auth.CadastrarAsync(new CadastroRequest("Ana", email, "Senha123", "Senha123"));
        return usuario.Id;
    }
}
