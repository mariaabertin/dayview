namespace DayView.Domain.Entities;

public class Usuario
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Nome { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string SenhaHash { get; set; } = string.Empty;
    public DateTime CriadoEm { get; set; } = DateTime.UtcNow;

    // Controle de tentativas de login (RN04 e RN22)
    public int FalhasLogin { get; set; }
    public DateTime? BloqueadoAte { get; set; }

    // Redefinição de senha (RN23)
    public string? TokenRedefinicaoHash { get; set; }
    public DateTime? TokenRedefinicaoExpiraEm { get; set; }
    public DateTime? UltimoEnvioRedefinicao { get; set; }

    public List<Quadro> Quadros { get; set; } = new();
}
