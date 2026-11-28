using System.Text.RegularExpressions;
using DayView.Domain.Exceptions;

namespace DayView.Application.Comum;

/// <summary>Regras de formato dos campos (seção "Dados Manipulados" do ERS).</summary>
public static class Validacoes
{
    private static readonly Regex EmailRegex = new(@"^[^@\s]+@[^@\s]+\.[^@\s]+$");
    private static readonly Regex NomeRegex = new(@"^[\p{L} ]+$");

    public static string ValidarNome(string? nome)
    {
        var valor = (nome ?? "").Trim();
        if (valor.Length == 0)
            throw new ErroNegocioException("Informe o nome ou apelido.");
        if (valor.Length < 2 || valor.Length > 30 || !NomeRegex.IsMatch(valor))
            throw new ErroNegocioException("O nome deve ter de 2 a 30 letras.");
        return valor;
    }

    public static string ValidarEmail(string? email)
    {
        var valor = (email ?? "").Trim().ToLowerInvariant();
        if (valor.Length == 0)
            throw new ErroNegocioException("Informe o e-mail.");
        if (valor.Length > 60 || !EmailRegex.IsMatch(valor))
            throw new ErroNegocioException("E-mail inválido.");
        return valor;
    }

    /// <summary>RN25: mínimo de 8 caracteres, com maiúsculas, minúsculas e números.</summary>
    public static void ValidarSenha(string? senha)
    {
        if (string.IsNullOrEmpty(senha))
            throw new ErroNegocioException("Informe a senha.");

        var ok = senha.Length >= 8
                 && senha.Any(char.IsUpper)
                 && senha.Any(char.IsLower)
                 && senha.Any(char.IsDigit);

        if (!ok)
            throw new ErroNegocioException("A senha deve ter no mínimo 8 caracteres, com letras maiúsculas, minúsculas e números.");
    }

    /// <summary>RN07: título obrigatório, até 100 caracteres.</summary>
    public static string ValidarTitulo(string? titulo)
    {
        var valor = (titulo ?? "").Trim();
        if (valor.Length == 0)
            throw new ErroNegocioException("Informe o título da atividade.");
        if (valor.Length > 100)
            throw new ErroNegocioException("O título pode ter no máximo 100 caracteres.");
        return valor;
    }

    /// <summary>RN15: nome do quadro obrigatório, até 50 caracteres.</summary>
    public static string ValidarNomeQuadro(string? nome)
    {
        var valor = (nome ?? "").Trim();
        if (valor.Length == 0)
            throw new ErroNegocioException("Informe o nome do quadro.");
        if (valor.Length > 50)
            throw new ErroNegocioException("O nome do quadro pode ter no máximo 50 caracteres.");
        return valor;
    }

    public static string? ValidarObservacoes(string? observacoes)
    {
        var valor = observacoes?.Trim();
        if (string.IsNullOrEmpty(valor))
            return null;
        if (valor.Length > 500)
            throw new ErroNegocioException("As observações podem ter no máximo 500 caracteres.");
        return valor;
    }
}
