using DayView.Domain.Enums;

namespace DayView.Domain.Entities;

public class Atividade
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Titulo { get; set; } = string.Empty;

    // Toda atividade nova começa em "A Fazer" (RN09)
    public ColunaKanban Coluna { get; set; } = ColunaKanban.AFazer;

    public DateOnly? DataInicio { get; set; }
    public DateOnly? DataFim { get; set; }
    public string? Observacoes { get; set; }
    public DateTime CriadoEm { get; set; } = DateTime.UtcNow;

    public Guid QuadroId { get; set; }
    public Quadro? Quadro { get; set; }
}
