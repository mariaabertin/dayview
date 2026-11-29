using DayView.Application.Dtos;
using DayView.Domain.Exceptions;

namespace DayView.Tests;

public class QuadroServiceTests
{
    [Fact] // RN15: nome de quadro não pode se repetir.
    public async Task Criar_ComNomeRepetido_DaConflito()
    {
        var f = new Fabrica();
        var usuarioId = await f.CriarUsuarioAsync();
        await f.Quadros.CriarAsync(usuarioId, new QuadroRequest("Escola"));

        await Assert.ThrowsAsync<ConflitoException>(
            () => f.Quadros.CriarAsync(usuarioId, new QuadroRequest("escola")));
    }

    [Fact] // RN17: o último quadro não pode ser excluído.
    public async Task Excluir_UltimoQuadro_DaErro()
    {
        var f = new Fabrica();
        var usuarioId = await f.CriarUsuarioAsync();
        var quadros = await f.Quadros.ListarAsync(usuarioId);

        await Assert.ThrowsAsync<ErroNegocioException>(() => f.Quadros.ExcluirAsync(usuarioId, quadros[0].Id));
    }

    [Fact] // RN18: excluir o quadro apaga as atividades dele.
    public async Task Excluir_QuadroComAtividades_ApagaAsAtividades()
    {
        var f = new Fabrica();
        var usuarioId = await f.CriarUsuarioAsync();
        var escola = await f.Quadros.CriarAsync(usuarioId, new QuadroRequest("Escola"));
        await f.Atividades.CriarAsync(usuarioId, new CriarAtividadeRequest("Lição de casa", escola.Id));

        await f.Quadros.ExcluirAsync(usuarioId, escola.Id);

        Assert.Empty(await f.Atividades.ListarAsync(usuarioId, null));
    }

    [Fact] // RN13: o Kanban sempre tem as 5 colunas fixas.
    public async Task ObterKanban_TemAsCincoColunasNaOrdemCerta()
    {
        var f = new Fabrica();
        var usuarioId = await f.CriarUsuarioAsync();
        var quadros = await f.Quadros.ListarAsync(usuarioId);

        var kanban = await f.Quadros.ObterKanbanAsync(usuarioId, quadros[0].Id);

        var nomes = kanban.Colunas.Select(c => c.Nome).ToList();
        Assert.Equal(new[] { "A Fazer", "Iniciado", "Revisão", "Aguardo", "Feito" }, nomes);
    }

    [Fact] // RN28: progresso = atividades em "Feito" / total.
    public async Task Progresso_CalculaOPercentualConcluido()
    {
        var f = new Fabrica();
        var usuarioId = await f.CriarUsuarioAsync();
        var a1 = await f.Atividades.CriarAsync(usuarioId, new CriarAtividadeRequest("Tarefa 1", null));
        await f.Atividades.CriarAsync(usuarioId, new CriarAtividadeRequest("Tarefa 2", null));
        await f.Atividades.MoverAsync(usuarioId, a1.Id, new MoverAtividadeRequest(4));
        var quadroId = a1.QuadroId;

        var progresso = await f.Quadros.ObterProgressoAsync(usuarioId, quadroId);

        Assert.Equal(2, progresso.Total);
        Assert.Equal(1, progresso.Concluidas);
        Assert.Equal(50, progresso.PercentualConcluido);
    }

    [Fact] // quadro sem atividades: 0%
    public async Task Progresso_QuadroVazio_Mostra0Porcento()
    {
        var f = new Fabrica();
        var usuarioId = await f.CriarUsuarioAsync();
        var quadros = await f.Quadros.ListarAsync(usuarioId);

        var progresso = await f.Quadros.ObterProgressoAsync(usuarioId, quadros[0].Id);

        Assert.Equal(0, progresso.PercentualConcluido);
    }
}
