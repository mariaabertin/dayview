using DayView.Application.Interfaces;
using DayView.Domain.Entities;
using DayView.Infrastructure.Persistencia;
using Microsoft.EntityFrameworkCore;

namespace DayView.Infrastructure.Repositorios;

public class QuadroRepositorio : IQuadroRepositorio
{
    private readonly AppDbContext _db;

    public QuadroRepositorio(AppDbContext db)
    {
        _db = db;
    }

    public Task<List<Quadro>> ListarAsync(Guid usuarioId)
    {
        return _db.Quadros
            .Include(q => q.Atividades)
            .Where(q => q.UsuarioId == usuarioId)
            .OrderBy(q => q.CriadoEm)
            .ToListAsync();
    }

    public Task<Quadro?> ObterAsync(Guid usuarioId, Guid id)
    {
        return _db.Quadros
            .Include(q => q.Atividades)
            .FirstOrDefaultAsync(q => q.Id == id && q.UsuarioId == usuarioId);
    }

    public Task<bool> NomeExisteAsync(Guid usuarioId, string nome, Guid? ignorarId)
    {
        var minusculo = nome.ToLower();
        return _db.Quadros.AnyAsync(q =>
            q.UsuarioId == usuarioId
            && q.Nome.ToLower() == minusculo
            && (ignorarId == null || q.Id != ignorarId));
    }

    public async Task AdicionarAsync(Quadro quadro)
    {
        _db.Quadros.Add(quadro);
        await _db.SaveChangesAsync();
    }

    public async Task AtualizarAsync(Quadro quadro)
    {
        await _db.SaveChangesAsync();
    }

    public async Task RemoverAsync(Quadro quadro)
    {
        _db.Quadros.Remove(quadro);
        await _db.SaveChangesAsync();
    }
}
