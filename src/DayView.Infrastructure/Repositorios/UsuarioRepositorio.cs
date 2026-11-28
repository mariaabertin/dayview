using DayView.Application.Interfaces;
using DayView.Domain.Entities;
using DayView.Infrastructure.Persistencia;
using Microsoft.EntityFrameworkCore;

namespace DayView.Infrastructure.Repositorios;

public class UsuarioRepositorio : IUsuarioRepositorio
{
    private readonly AppDbContext _db;

    public UsuarioRepositorio(AppDbContext db)
    {
        _db = db;
    }

    public Task<Usuario?> ObterPorIdAsync(Guid id)
    {
        return _db.Usuarios.FirstOrDefaultAsync(u => u.Id == id);
    }

    public Task<Usuario?> ObterPorEmailAsync(string email)
    {
        return _db.Usuarios.FirstOrDefaultAsync(u => u.Email == email);
    }

    public async Task AdicionarAsync(Usuario usuario)
    {
        _db.Usuarios.Add(usuario);   // salva junto o quadro padrão, numa única transação
        await _db.SaveChangesAsync();
    }

    public async Task AtualizarAsync(Usuario usuario)
    {
        await _db.SaveChangesAsync();
    }

    public async Task RemoverAsync(Usuario usuario)
    {
        _db.Usuarios.Remove(usuario);
        await _db.SaveChangesAsync();
    }
}
