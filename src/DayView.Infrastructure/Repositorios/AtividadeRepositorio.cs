using DayView.Application.Interfaces;
using DayView.Domain.Entities;
using DayView.Infrastructure.Persistencia;
using Microsoft.EntityFrameworkCore;

namespace DayView.Infrastructure.Repositorios;

public class AtividadeRepositorio : IAtividadeRepositorio
{
    private readonly AppDbContext _db;

    public AtividadeRepositorio(AppDbContext db)
    {
        _db = db;
    }

    public Task<List<Atividade>> ListarAsync(Guid usuarioId, Guid? quadroId)
    {
        var consulta = _db.Atividades
            .Include(a => a.Quadro)
            .Where(a => a.Quadro!.UsuarioId == usuarioId);

        if (quadroId != null)
            consulta = consulta.Where(a => a.QuadroId == quadroId);

        return consulta.OrderBy(a => a.CriadoEm).ToListAsync();
    }

    public Task<Atividade?> ObterAsync(Guid usuarioId, Guid id)
    {
        return _db.Atividades
            .Include(a => a.Quadro)
            .FirstOrDefaultAsync(a => a.Id == id && a.Quadro!.UsuarioId == usuarioId);
    }

    public async Task AdicionarAsync(Atividade atividade)
    {
        _db.Atividades.Add(atividade);
        await _db.SaveChangesAsync();
    }

    public async Task AtualizarAsync(Atividade atividade)
    {
        await _db.SaveChangesAsync();
    }

    public async Task RemoverAsync(Atividade atividade)
    {
        _db.Atividades.Remove(atividade);
        await _db.SaveChangesAsync();
    }
}
