using DayView.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace DayView.Infrastructure.Persistencia;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
    {
    }

    public DbSet<Usuario> Usuarios => Set<Usuario>();
    public DbSet<Quadro> Quadros => Set<Quadro>();
    public DbSet<Atividade> Atividades => Set<Atividade>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Usuario>(e =>
        {
            e.HasKey(x => x.Id);
            e.Property(x => x.Nome).HasMaxLength(30).IsRequired();
            e.Property(x => x.Email).HasMaxLength(60).IsRequired();
            e.Property(x => x.SenhaHash).IsRequired();
            e.HasIndex(x => x.Email).IsUnique();   // RN02

            // Ao excluir o usuário, apaga seus quadros (RN27)
            e.HasMany(x => x.Quadros)
                .WithOne(q => q.Usuario)
                .HasForeignKey(q => q.UsuarioId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<Quadro>(e =>
        {
            e.HasKey(x => x.Id);
            e.Property(x => x.Nome).HasMaxLength(50).IsRequired();
            e.HasIndex(x => new { x.UsuarioId, x.Nome }).IsUnique();   // RN15

            // Ao excluir o quadro, apaga suas atividades (RN18)
            e.HasMany(x => x.Atividades)
                .WithOne(a => a.Quadro)
                .HasForeignKey(a => a.QuadroId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<Atividade>(e =>
        {
            e.HasKey(x => x.Id);
            e.Property(x => x.Titulo).HasMaxLength(100).IsRequired();
            e.Property(x => x.Observacoes).HasMaxLength(500);
        });
    }
}
