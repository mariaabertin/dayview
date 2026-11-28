using DayView.Domain.Exceptions;
using Microsoft.AspNetCore.Mvc;

namespace DayView.Api.Middlewares;

/// <summary>
/// Captura qualquer erro da API e devolve uma resposta padronizada (ProblemDetails)
/// com mensagem amigável. Erros técnicos vão para o log de auditoria (RNF18, RNF19).
/// </summary>
public class TratamentoErrosMiddleware
{
    private readonly RequestDelegate _proximo;
    private readonly ILogger<TratamentoErrosMiddleware> _logger;

    public TratamentoErrosMiddleware(RequestDelegate proximo, ILogger<TratamentoErrosMiddleware> logger)
    {
        _proximo = proximo;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext contexto)
    {
        try
        {
            await _proximo(contexto);
        }
        catch (Exception erro)
        {
            await TratarAsync(contexto, erro);
        }
    }

    private async Task TratarAsync(HttpContext contexto, Exception erro)
    {
        var (status, titulo) = erro switch
        {
            ErroNegocioException => (StatusCodes.Status400BadRequest, "Dados inválidos"),
            NaoAutenticadoException => (StatusCodes.Status401Unauthorized, "Não autenticado"),
            NaoEncontradoException => (StatusCodes.Status404NotFound, "Não encontrado"),
            ConflitoException => (StatusCodes.Status409Conflict, "Conflito"),
            AcessoBloqueadoException => (StatusCodes.Status429TooManyRequests, "Acesso temporariamente bloqueado"),
            ServicoIndisponivelException => (StatusCodes.Status503ServiceUnavailable, "Serviço indisponível"),
            _ => (StatusCodes.Status500InternalServerError, "Erro interno")
        };

        string detalhe;
        if (status == StatusCodes.Status500InternalServerError)
        {
            _logger.LogError(erro, "Erro inesperado em {Metodo} {Caminho}", contexto.Request.Method, contexto.Request.Path);
            detalhe = "Ocorreu um erro inesperado. Tente novamente.";
        }
        else
        {
            if (status == StatusCodes.Status503ServiceUnavailable)
                _logger.LogError(erro, "Falha em serviço externo");
            else
                _logger.LogInformation("{Titulo}: {Mensagem}", titulo, erro.Message);

            detalhe = erro.Message;
        }

        if (contexto.Response.HasStarted)
            return;

        var problema = new ProblemDetails { Status = status, Title = titulo, Detail = detalhe };
        contexto.Response.StatusCode = status;
        await contexto.Response.WriteAsJsonAsync(problema, options: null, contentType: "application/problem+json");
    }
}
