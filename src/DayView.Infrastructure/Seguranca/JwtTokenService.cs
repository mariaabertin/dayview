using System.Security.Claims;
using System.Text;
using DayView.Application.Interfaces;
using DayView.Domain.Entities;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace DayView.Infrastructure.Seguranca;

/// <summary>Configurações lidas da seção "Jwt" do appsettings.json.</summary>
public class OpcoesJwt
{
    public string Chave { get; set; } = string.Empty;
    public string Emissor { get; set; } = "DayView";
    public string Audiencia { get; set; } = "DayViewUsuarios";
    public int ExpiraMinutos { get; set; } = 60;
}

/// <summary>Cria o token JWT que o usuário usa nas próximas requisições (RNF05).</summary>
public class JwtTokenService : ITokenService
{
    private readonly OpcoesJwt _opcoes;

    public JwtTokenService(IOptions<OpcoesJwt> opcoes)
    {
        _opcoes = opcoes.Value;
    }

    public (string Token, DateTime ExpiraEm) Gerar(Usuario usuario)
    {
        var expiraEm = DateTime.UtcNow.AddMinutes(_opcoes.ExpiraMinutos);
        var chave = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_opcoes.Chave));

        var descritor = new SecurityTokenDescriptor
        {
            Subject = new ClaimsIdentity(new[]
            {
                new Claim("uid", usuario.Id.ToString()),
                new Claim("nome", usuario.Nome),
                new Claim("email", usuario.Email)
            }),
            Issuer = _opcoes.Emissor,
            Audience = _opcoes.Audiencia,
            Expires = expiraEm,
            SigningCredentials = new SigningCredentials(chave, SecurityAlgorithms.HmacSha256)
        };

        var token = new JsonWebTokenHandler().CreateToken(descritor);
        return (token, expiraEm);
    }
}
