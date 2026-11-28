using DayView.Domain.Exceptions;
using Microsoft.AspNetCore.Mvc;

namespace DayView.Api.Extensoes;

public static class ControllerExtensoes
{
    /// <summary>Pega o id do usuário logado, que está dentro do token JWT.</summary>
    public static Guid UsuarioId(this ControllerBase controller)
    {
        var valor = controller.User.FindFirst("uid")?.Value;
        if (Guid.TryParse(valor, out var id))
            return id;

        throw new NaoAutenticadoException("Sessão inválida. Faça login novamente.");
    }
}
