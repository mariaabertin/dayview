namespace DayView.Domain.Entities;

public class Quadro
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Nome { get; set; } = string.Empty;
    public DateTime CriadoEm { get; set; } = DateTime.UtcNow;

    public Guid UsuarioId { get; set; }
    public Usuario? Usuario { get; set; }

    public List<Atividade> Atividades { get; set; } = new();
}
