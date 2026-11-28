using DayView.Application.Dtos;
using DayView.Domain.Exceptions;

namespace DayView.Tests;

public class AtividadeServiceTests
{
    [Fact] // RN07: título obrigatório
    public async Task Criar_SemTitulo_DaErro()
    {
        var f = new Fabrica();
        var usuarioId = await f.CriarUsuarioAsync();

        await Assert.ThrowsAsync<ErroNegocioException>(
            () => f.Atividades.CriarAsync(usuarioId, new CriarAtividadeRequest("   ", null)));
    }

    [Fact] // RN09: atividade nova entra em "A Fazer"
    public async Task Criar_ColocaAtividadeEmAFazer()
    {
        var f = new Fabrica();
        var usuarioId = await f.CriarUsuarioAsync();

        var atividade = await f.Atividades.CriarAsync(usuarioId, new CriarAtividadeRequest("Estudar matemática", null));

        Assert.Equal(0, atividade.Coluna);
        Assert.Equal("A Fazer", atividade.ColunaNome);
        Assert.Equal("Meu Quadro", atividade.QuadroNome);
    }

    [Fact] // RN14 e RN20: mover muda a coluna e a cor
    public async Task Mover_MudaDeColunaEDeCor()
    {
        var f = new Fabrica();
        var usuarioId = await f.CriarUsuarioAsync();
        var atividade = await f.Atividades.CriarAsync(usuarioId, new CriarAtividadeRequest("Arrumar o quarto", null));
        var corAntes = atividade.CorTexto;

        var movida = await f.Atividades.MoverAsync(usuarioId, atividade.Id, new MoverAtividadeRequest(4));

        Assert.Equal("Feito", movida.ColunaNome);
        Assert.NotEqual(corAntes, movida.CorTexto);
    }

    [Fact]
    public async Task Mover_ParaColunaInexistente_DaErro()
    {
        var f = new Fabrica();
        var usuarioId = await f.CriarUsuarioAsync();
        var atividade = await f.Atividades.CriarAsync(usuarioId, new CriarAtividadeRequest("Ler um livro", null));

        await Assert.ThrowsAsync<ErroNegocioException>(
            () => f.Atividades.MoverAsync(usuarioId, atividade.Id, new MoverAtividadeRequest(9)));
    }

    [Fact] // RN12: data de fim não pode ser antes do início
    public async Task Detalhar_ComFimAntesDoInicio_DaErro()
    {
        var f = new Fabrica();
        var usuarioId = await f.CriarUsuarioAsync();
        var atividade = await f.Atividades.CriarAsync(usuarioId, new CriarAtividadeRequest("Fazer trabalho", null));

        var detalhes = new DetalhesAtividadeRequest(new DateOnly(2026, 11, 20), new DateOnly(2026, 11, 10), "obs");

        await Assert.ThrowsAsync<ErroNegocioException>(
            () => f.Atividades.DetalharAsync(usuarioId, atividade.Id, detalhes));
    }

    [Fact]
    public async Task Detalhar_ComDadosCertos_GravaDatasEObservacoes()
    {
        var f = new Fabrica();
        var usuarioId = await f.CriarUsuarioAsync();
        var atividade = await f.Atividades.CriarAsync(usuarioId, new CriarAtividadeRequest("Fazer trabalho", null));

        var detalhes = new DetalhesAtividadeRequest(new DateOnly(2026, 11, 10), new DateOnly(2026, 11, 20), "Levar cartolina");
        var resposta = await f.Atividades.DetalharAsync(usuarioId, atividade.Id, detalhes);

        Assert.Equal(new DateOnly(2026, 11, 10), resposta.DataInicio);
        Assert.Equal(new DateOnly(2026, 11, 20), resposta.DataFim);
        Assert.Equal("Levar cartolina", resposta.Observacoes);
    }

    [Fact] // RN05: ninguém vê atividade de outra pessoa
    public async Task Obter_AtividadeDeOutroUsuario_DaNaoEncontrado()
    {
        var f = new Fabrica();
        var ana = await f.CriarUsuarioAsync("ana@email.com");
        var bia = await f.CriarUsuarioAsync("bia@email.com");
        var atividade = await f.Atividades.CriarAsync(ana, new CriarAtividadeRequest("Segredo da Ana", null));

        await Assert.ThrowsAsync<NaoEncontradoException>(() => f.Atividades.ObterAsync(bia, atividade.Id));
    }

    [Fact] // RN10: excluir a atividade a remove da lista e do Kanban
    public async Task Excluir_RemoveAAtividade()
    {
        var f = new Fabrica();
        var usuarioId = await f.CriarUsuarioAsync();
        var atividade = await f.Atividades.CriarAsync(usuarioId, new CriarAtividadeRequest("Passear com o cachorro", null));

        await f.Atividades.ExcluirAsync(usuarioId, atividade.Id);

        Assert.Empty(await f.Atividades.ListarAsync(usuarioId, null));
    }
}
