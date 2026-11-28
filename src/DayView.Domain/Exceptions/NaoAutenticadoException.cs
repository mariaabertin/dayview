namespace DayView.Domain.Exceptions;

/// <summary>Credenciais ou sessão inválidas (resposta 401).</summary>
public class NaoAutenticadoException : Exception
{
    public NaoAutenticadoException(string mensagem) : base(mensagem) { }

    public NaoAutenticadoException(string mensagem, Exception causa) : base(mensagem, causa) { }
}
