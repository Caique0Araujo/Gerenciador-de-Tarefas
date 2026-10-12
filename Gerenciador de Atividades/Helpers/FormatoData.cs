namespace Gerenciador_de_Atividades.Helpers;

/// <summary>
/// Formatação de datas em português, igual em qualquer Windows.
/// (Dependendo da versão/ICU, "ddd" em pt-BR vem com ponto: "sex." — aqui ele é removido.)
/// </summary>
public static class FormatoData
{
    private static readonly CultureInfo PtBr = CultureInfo.GetCultureInfo("pt-BR");

    /// <summary>"seg", "ter", "qua", "qui", "sex", "sáb", "dom".</summary>
    public static string DiaSemanaCurto(DateOnly data) =>
        PtBr.DateTimeFormat.GetAbbreviatedDayName(data.DayOfWeek).TrimEnd('.');

    /// <summary>"segunda-feira", "terça-feira"...</summary>
    public static string DiaSemanaLongo(DateOnly data) => PtBr.DateTimeFormat.GetDayName(data.DayOfWeek);

    /// <summary>"sex, 09/10".</summary>
    public static string DiaEData(DateOnly data) =>
        $"{DiaSemanaCurto(data)}, {data.ToString("dd'/'MM", CultureInfo.InvariantCulture)}";

    /// <summary>"sex, 09/10/2025".</summary>
    public static string DiaEDataComAno(DateOnly data) =>
        $"{DiaSemanaCurto(data)}, {data.ToString("dd'/'MM'/'yyyy", CultureInfo.InvariantCulture)}";

    /// <summary>"sexta-feira, 09/10".</summary>
    public static string DiaLongoEData(DateOnly data) =>
        $"{DiaSemanaLongo(data)}, {data.ToString("dd'/'MM", CultureInfo.InvariantCulture)}";

    /// <summary>Primeira letra maiúscula ("Sex, 09/10").</summary>
    public static string Capitalizar(string texto) =>
        string.IsNullOrEmpty(texto) ? texto : char.ToUpper(texto[0], PtBr) + texto[1..];
}
