using DayView.Application.Interfaces;
using DayView.Infrastructure.Email;
using DayView.Infrastructure.Persistencia;
using DayView.Infrastructure.Repositorios;
using DayView.Infrastructure.Seguranca;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace DayView.Infrastructure;

public static class DependencyInjection
{
    /// <summary>Registra banco, repositórios, hash de senha, JWT e e-mail.</summary>
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration config)
    {
        // Banco de dados PostgreSQL (roda no Docker) com o EF Core
        services.AddDbContext<AppDbContext>(opcoes =>
            opcoes.UseNpgsql(config.GetConnectionString("Padrao")));

        services.AddScoped<IUsuarioRepositorio, UsuarioRepositorio>();
        services.AddScoped<IQuadroRepositorio, QuadroRepositorio>();
        services.AddScoped<IAtividadeRepositorio, AtividadeRepositorio>();

        services.AddSingleton<IHashSenha>(_ => new BCryptHasher());

        services.Configure<OpcoesJwt>(config.GetSection("Jwt"));
        services.AddScoped<ITokenService, JwtTokenService>();

        // Se o servidor de e-mail não estiver configurado, o link aparece no terminal.
        services.Configure<OpcoesEmail>(config.GetSection("Email"));
        if (string.IsNullOrWhiteSpace(config["Email:Servidor"]))
            services.AddScoped<IEnviadorEmail, EnviadorEmailConsole>();
        else
            services.AddScoped<IEnviadorEmail, EnviadorEmailSmtp>();

        return services;
    }
}
