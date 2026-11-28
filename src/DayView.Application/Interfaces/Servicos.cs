using DayView.Domain.Entities;

namespace DayView.Application.Interfaces;

/// <summary>Gera e confere o hash da senha (RN03).</summary>
public interface IHashSenha
{
    string Gerar(string senha);
    bool Verificar(string senha, string hash);
}

/// <summary>Gera o token JWT do usuário logado.</summary>
public interface ITokenService
{
    (string Token, DateTime ExpiraEm) Gerar(Usuario usuario);
}

/// <summary>Envia o e-mail com o link de redefinição de senha (UC1.3.1).</summary>
public interface IEnviadorEmail
{
    Task EnviarRedefinicaoSenhaAsync(string nome, string email, string token);
}
