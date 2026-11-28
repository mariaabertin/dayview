namespace DayView.Domain.Exceptions;

/// <summary>Dado duplicado (resposta 409).</summary>
public class ConflitoException : Exception
{
    public ConflitoException(string mensagem) : base(mensagem) { }

    public ConflitoException(string mensagem, Exception causa) : base(mensagem, causa) { }
}
