using DayView.Application.Comum;
using DayView.Application.Dtos;
using DayView.Application.Interfaces;
using DayView.Domain.Entities;
using DayView.Domain.Enums;
using DayView.Domain.Exceptions;

namespace DayView.Application.Servicos;

/// <summary>UC3 e UC5 (mover e detalhar) – atividades.</summary>
public class AtividadeService
{
    private readonly IAtividadeRepositorio _atividades;
    private readonly IQuadroRepositorio _quadros;

    public AtividadeService(IAtividadeRepositorio atividades, IQuadroRepositorio quadros)
    {
        _atividades = atividades;
        _quadros = quadros;
    }

    /// <summary>UC3.1 – Consultar atividades (todas ou de um quadro).</summary>
    public async Task<List<AtividadeResponse>> ListarAsync(Guid usuarioId, Guid? quadroId)
    {
        var lista = await _atividades.ListarAsync(usuarioId, quadroId);
        return lista.Select(a => Mapeador.ParaResposta(a, a.Quadro!.Nome)).ToList();
    }

    public async Task<AtividadeResponse> ObterAsync(Guid usuarioId, Guid id)
    {
        var atividade = await BuscarAsync(usuarioId, id);
        return Mapeador.ParaResposta(atividade, atividade.Quadro!.Nome);
    }

    /// <summary>UC3.2 – Incluir atividade. Entra sempre em "A Fazer" (RN09).</summary>
    public async Task<AtividadeResponse> CriarAsync(Guid usuarioId, CriarAtividadeRequest req)
    {
        var titulo = Validacoes.ValidarTitulo(req.Titulo);

        Quadro quadro;
        if (req.QuadroId != null)
        {
            quadro = await _quadros.ObterAsync(usuarioId, req.QuadroId.Value)
                     ?? throw new NaoEncontradoException("Quadro não encontrado.");
        }
        else
        {
            // Sem quadro escolhido: usa o quadro padrão, o mais antigo (RN08).
            var quadros = await _quadros.ListarAsync(usuarioId);
            quadro = quadros.FirstOrDefault()
                     ?? throw new NaoEncontradoException("Quadro não encontrado.");
        }

        var atividade = new Atividade
        {
            Titulo = titulo,
            QuadroId = quadro.Id,
            Coluna = ColunaKanban.AFazer
        };
        await _atividades.AdicionarAsync(atividade);
        return Mapeador.ParaResposta(atividade, quadro.Nome);
    }

    /// <summary>UC3.3 – Alterar o título.</summary>
    public async Task<AtividadeResponse> AlterarTituloAsync(Guid usuarioId, Guid id, AlterarAtividadeRequest req)
    {
        var atividade = await BuscarAsync(usuarioId, id);
        atividade.Titulo = Validacoes.ValidarTitulo(req.Titulo);
        await _atividades.AtualizarAsync(atividade);
        return Mapeador.ParaResposta(atividade, atividade.Quadro!.Nome);
    }

    /// <summary>UC3.4 – Excluir atividade.</summary>
    public async Task ExcluirAsync(Guid usuarioId, Guid id)
    {
        var atividade = await BuscarAsync(usuarioId, id);
        await _atividades.RemoverAsync(atividade);
    }

    /// <summary>UC5.2 – Mover atividade para qualquer coluna (RN14).</summary>
    public async Task<AtividadeResponse> MoverAsync(Guid usuarioId, Guid id, MoverAtividadeRequest req)
    {
        if (!Enum.IsDefined(typeof(ColunaKanban), req.Coluna))
            throw new ErroNegocioException("Coluna inválida.");

        var atividade = await BuscarAsync(usuarioId, id);
        atividade.Coluna = (ColunaKanban)req.Coluna;
        await _atividades.AtualizarAsync(atividade);
        return Mapeador.ParaResposta(atividade, atividade.Quadro!.Nome);
    }

    /// <summary>UC5.3 – Detalhar atividade: datas e observações (RN12).</summary>
    public async Task<AtividadeResponse> DetalharAsync(Guid usuarioId, Guid id, DetalhesAtividadeRequest req)
    {
        if (req.DataInicio != null && req.DataFim != null && req.DataFim < req.DataInicio)
            throw new ErroNegocioException("A data de fim não pode ser antes da data de início.");

        var observacoes = Validacoes.ValidarObservacoes(req.Observacoes);

        var atividade = await BuscarAsync(usuarioId, id);
        atividade.DataInicio = req.DataInicio;
        atividade.DataFim = req.DataFim;
        atividade.Observacoes = observacoes;
        await _atividades.AtualizarAsync(atividade);
        return Mapeador.ParaResposta(atividade, atividade.Quadro!.Nome);
    }

    // Só encontra atividades do próprio usuário (RN05).
    private async Task<Atividade> BuscarAsync(Guid usuarioId, Guid id)
    {
        return await _atividades.ObterAsync(usuarioId, id)
               ?? throw new NaoEncontradoException("Atividade não encontrada.");
    }
}
