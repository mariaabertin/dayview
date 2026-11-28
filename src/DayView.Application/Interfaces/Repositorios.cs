using DayView.Domain.Entities;

namespace DayView.Application.Interfaces;

public interface IUsuarioRepositorio
{
    Task<Usuario?> ObterPorIdAsync(Guid id);
    Task<Usuario?> ObterPorEmailAsync(string email);
    Task AdicionarAsync(Usuario usuario);
    Task AtualizarAsync(Usuario usuario);
    Task RemoverAsync(Usuario usuario);
}

public interface IQuadroRepositorio
{
    Task<List<Quadro>> ListarAsync(Guid usuarioId);
    Task<Quadro?> ObterAsync(Guid usuarioId, Guid id);
    Task<bool> NomeExisteAsync(Guid usuarioId, string nome, Guid? ignorarId);
    Task AdicionarAsync(Quadro quadro);
    Task AtualizarAsync(Quadro quadro);
    Task RemoverAsync(Quadro quadro);
}

public interface IAtividadeRepositorio
{
    Task<List<Atividade>> ListarAsync(Guid usuarioId, Guid? quadroId);
    Task<Atividade?> ObterAsync(Guid usuarioId, Guid id);
    Task AdicionarAsync(Atividade atividade);
    Task AtualizarAsync(Atividade atividade);
    Task RemoverAsync(Atividade atividade);
}
