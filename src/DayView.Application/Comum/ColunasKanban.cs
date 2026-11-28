using DayView.Domain.Enums;

namespace DayView.Application.Comum;

public record InfoColuna(ColunaKanban Coluna, string Nome, string CorPastel, string CorTexto);

/// <summary>Nome e cor de cada coluna do Kanban (RN13 e RN19). A paleta é a do BRD, seção 6.3.</summary>
public static class ColunasKanban
{
    public static readonly IReadOnlyList<InfoColuna> Todas = new List<InfoColuna>
    {
        new(ColunaKanban.AFazer,   "A Fazer",  "#F2C6BC", "#B5503F"),
        new(ColunaKanban.Iniciado, "Iniciado", "#F6DFA4", "#9A6B00"),
        new(ColunaKanban.Revisao,  "Revisão",  "#D9C7EA", "#6E4A93"),
        new(ColunaKanban.Aguardo,  "Aguardo",  "#BFD7E6", "#3F6E8C"),
        new(ColunaKanban.Feito,    "Feito",    "#C9E0C3", "#3F7A4A"),
    };

    public static InfoColuna Obter(ColunaKanban coluna)
    {
        return Todas.First(c => c.Coluna == coluna);
    }
}
