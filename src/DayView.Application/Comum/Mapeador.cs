using DayView.Application.Dtos;
using DayView.Domain.Entities;

namespace DayView.Application.Comum;

/// <summary>Converte entidades em respostas da API.</summary>
public static class Mapeador
{
    public static UsuarioResponse ParaResposta(Usuario usuario)
    {
        return new UsuarioResponse(usuario.Id, usuario.Nome, usuario.Email);
    }

    public static AtividadeResponse ParaResposta(Atividade a, string nomeDoQuadro)
    {
        var coluna = ColunasKanban.Obter(a.Coluna);
        return new AtividadeResponse(
            a.Id, a.Titulo, a.QuadroId, nomeDoQuadro,
            (int)a.Coluna, coluna.Nome, coluna.CorPastel, coluna.CorTexto,
            a.DataInicio, a.DataFim, a.Observacoes);
    }
}
