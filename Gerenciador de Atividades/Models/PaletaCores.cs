namespace Gerenciador_de_Atividades.Models;

/// <summary>Cores disponíveis para etiquetas de tipos e projetos (legíveis nos temas claro e escuro).</summary>
public static class PaletaCores
{
    public static IReadOnlyList<string> Cores { get; } =
    [
        "#EF4444", // vermelho
        "#F97316", // laranja
        "#F59E0B", // âmbar
        "#84CC16", // lima
        "#10B981", // esmeralda
        "#059669", // verde
        "#0891B2", // ciano
        "#0EA5E9", // azul-céu
        "#2563EB", // azul
        "#8B5CF6", // violeta
        "#DB2777", // rosa
        "#6B7280", // cinza
    ];
}
