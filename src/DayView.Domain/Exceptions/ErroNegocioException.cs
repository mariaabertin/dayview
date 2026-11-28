namespace DayView.Domain.Exceptions;

/// <summary>Regra de negócio ou dado inválido (resposta 400).</summary>
public class ErroNegocioException : Exception
{
    public ErroNegocioException(string mensagem) : base(mensagem) { }

    public ErroNegocioException(string mensagem, Exception causa) : base(mensagem, causa) { }
}
