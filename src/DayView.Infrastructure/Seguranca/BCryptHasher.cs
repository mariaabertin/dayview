using DayView.Application.Interfaces;

namespace DayView.Infrastructure.Seguranca;

/// <summary>Guarda a senha como hash BCrypt (RN03, RNF03).</summary>
public class BCryptHasher : IHashSenha
{
    private readonly int _custo;

    // "custo" é o quanto o cálculo é demorado. 11 é um bom valor; os testes usam 4 para ficarem rápidos.
    public BCryptHasher(int custo = 11)
    {
        _custo = custo;
    }

    public string Gerar(string senha)
    {
        return BCrypt.Net.BCrypt.HashPassword(senha, _custo);
    }

    public bool Verificar(string senha, string hash)
    {
        return BCrypt.Net.BCrypt.Verify(senha, hash);
    }
}
