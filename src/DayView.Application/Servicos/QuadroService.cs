using DayView.Application.Comum;
using DayView.Application.Dtos;
using DayView.Application.Interfaces;
using DayView.Domain.Entities;
using DayView.Domain.Enums;
using DayView.Domain.Exceptions;

namespace DayView.Application.Servicos;

/// <summary>UC4 e UC5 (visualizar e progresso) – quadros Kanban.</summary>
public class QuadroService
{
    private readonly IQuadroRepositorio _quadros;

    public QuadroService(IQuadroRepositorio quadros)
    {
        _quadros = quadros;
    }

    /// <summary>UC4.1 – Consultar quadros.</summary>
    public async Task<List<QuadroResponse>> ListarAsync(Guid usuarioId)
    {
        var lista = await _quadros.ListarAsync(usuarioId);
        return lista.Select(q => new QuadroResponse(q.Id, q.Nome, q.Atividades.Count)).ToList();
    }

    /// <summary>UC4.2 – Incluir quadro.</summary>
    public async Task<QuadroResponse> CriarAsync(Guid usuarioId, QuadroRequest req)
    {
        var nome = Validacoes.ValidarNomeQuadro(req.Nome);
        if (await _quadros.NomeExisteAsync(usuarioId, nome, null))
            throw new ConflitoException("Já existe um quadro com esse nome.");

        var quadro = new Quadro { Nome = nome, UsuarioId = usuarioId };
        await _quadros.AdicionarAsync(quadro);
        return new QuadroResponse(quadro.Id, quadro.Nome, 0);
    }

    /// <summary>UC4.3 – Alterar (renomear) quadro.</summary>
    public async Task<QuadroResponse> RenomearAsync(Guid usuarioId, Guid id, QuadroRequest req)
    {
        var quadro = await _quadros.ObterAsync(usuarioId, id)
                     ?? throw new NaoEncontradoException("Quadro não encontrado.");

        var nome = Validacoes.ValidarNomeQuadro(req.Nome);
        if (await _quadros.NomeExisteAsync(usuarioId, nome, id))
            throw new ConflitoException("Já existe um quadro com esse nome.");

        quadro.Nome = nome;
        await _quadros.AtualizarAsync(quadro);
        return new QuadroResponse(quadro.Id, quadro.Nome, quadro.Atividades.Count);
    }

    /// <summary>UC4.4 – Excluir quadro e suas atividades (RN17 e RN18).</summary>
    public async Task ExcluirAsync(Guid usuarioId, Guid id)
    {
        var quadro = await _quadros.ObterAsync(usuarioId, id)
                     ?? throw new NaoEncontradoException("Quadro não encontrado.");

        var todos = await _quadros.ListarAsync(usuarioId);
        if (todos.Count <= 1)
            throw new ErroNegocioException("O último quadro não pode ser excluído.");

        await _quadros.RemoverAsync(quadro);
    }

    /// <summary>UC5.1 – Visualizar quadro Kanban: as 5 colunas com suas atividades.</summary>
    public async Task<QuadroKanbanResponse> ObterKanbanAsync(Guid usuarioId, Guid id)
    {
        var quadro = await _quadros.ObterAsync(usuarioId, id)
                     ?? throw new NaoEncontradoException("Quadro não encontrado.");

        var colunas = ColunasKanban.Todas.Select(c => new ColunaResponse(
            (int)c.Coluna, c.Nome, c.CorPastel, c.CorTexto,
            quadro.Atividades
                .Where(a => a.Coluna == c.Coluna)
                .OrderBy(a => a.CriadoEm)
                .Select(a => Mapeador.ParaResposta(a, quadro.Nome))
                .ToList()
        )).ToList();

        return new QuadroKanbanResponse(quadro.Id, quadro.Nome, colunas);
    }

    /// <summary>UC5.4 – Consultar progresso do quadro (RN28).</summary>
    public async Task<ProgressoResponse> ObterProgressoAsync(Guid usuarioId, Guid id)
    {
        var quadro = await _quadros.ObterAsync(usuarioId, id)
                     ?? throw new NaoEncontradoException("Quadro não encontrado.");

        var total = quadro.Atividades.Count;
        var concluidas = quadro.Atividades.Count(a => a.Coluna == ColunaKanban.Feito);
        var percentual = total == 0 ? 0 : (int)Math.Round(100.0 * concluidas / total);

        var porColuna = ColunasKanban.Todas
            .Select(c => new ProgressoColunaResponse(c.Nome, c.CorPastel, quadro.Atividades.Count(a => a.Coluna == c.Coluna)))
            .ToList();

        return new ProgressoResponse(quadro.Id, quadro.Nome, total, concluidas, percentual, porColuna);
    }
}
