namespace DayView.Domain.Exceptions;

/// <summary>Login temporariamente bloqueado (resposta 429).</summary>
public class AcessoBloqueadoException : Exception
{
    public AcessoBloqueadoException(string mensagem) : base(mensagem) { }

    public AcessoBloqueadoException(string mensagem, Exception causa) : base(mensagem, causa) { }
}
