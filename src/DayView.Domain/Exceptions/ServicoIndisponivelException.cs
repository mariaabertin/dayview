namespace DayView.Domain.Exceptions;

/// <summary>Serviço externo falhou, como o envio de e-mail (resposta 503).</summary>
public class ServicoIndisponivelException : Exception
{
    public ServicoIndisponivelException(string mensagem) : base(mensagem) { }

    public ServicoIndisponivelException(string mensagem, Exception causa) : base(mensagem, causa) { }
}
