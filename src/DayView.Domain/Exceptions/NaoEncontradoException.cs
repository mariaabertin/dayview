namespace DayView.Domain.Exceptions;

/// <summary>Recurso inexistente ou de outro usuário (resposta 404).</summary>
public class NaoEncontradoException : Exception
{
    public NaoEncontradoException(string mensagem) : base(mensagem) { }

    public NaoEncontradoException(string mensagem, Exception causa) : base(mensagem, causa) { }
}
