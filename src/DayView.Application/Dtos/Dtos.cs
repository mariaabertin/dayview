namespace DayView.Application.Dtos;

// ----- Autenticação -----
public record CadastroRequest(string? Nome, string? Email, string? Senha, string? ConfirmacaoSenha);
public record LoginRequest(string? Email, string? Senha);
public record EsqueciSenhaRequest(string? Email);
public record RedefinirSenhaRequest(string? Email, string? Token, string? NovaSenha, string? ConfirmacaoSenha);
public record LoginResponse(string Token, DateTime ExpiraEm, UsuarioResponse Usuario);
public record MensagemResponse(string Mensagem);

// ----- Usuário -----
public record UsuarioResponse(Guid Id, string Nome, string Email);
public record AlterarPerfilRequest(string? Nome);
public record ExcluirPerfilRequest(string? Senha);

// ----- Quadros -----
public record QuadroRequest(string? Nome);
public record QuadroResponse(Guid Id, string Nome, int TotalAtividades);
public record ColunaResponse(int Coluna, string Nome, string CorPastel, string CorTexto, List<AtividadeResponse> Atividades);
public record QuadroKanbanResponse(Guid Id, string Nome, List<ColunaResponse> Colunas);
public record ProgressoColunaResponse(string Nome, string CorPastel, int Quantidade);
public record ProgressoResponse(Guid QuadroId, string QuadroNome, int Total, int Concluidas, int PercentualConcluido, List<ProgressoColunaResponse> PorColuna);

// ----- Atividades -----
public record CriarAtividadeRequest(string? Titulo, Guid? QuadroId);
public record AlterarAtividadeRequest(string? Titulo);
public record MoverAtividadeRequest(int Coluna);
public record DetalhesAtividadeRequest(DateOnly? DataInicio, DateOnly? DataFim, string? Observacoes);
public record AtividadeResponse(
    Guid Id,
    string Titulo,
    Guid QuadroId,
    string QuadroNome,
    int Coluna,
    string ColunaNome,
    string CorPastel,
    string CorTexto,
    DateOnly? DataInicio,
    DateOnly? DataFim,
    string? Observacoes);
