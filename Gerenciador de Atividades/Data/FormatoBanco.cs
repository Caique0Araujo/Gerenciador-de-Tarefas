namespace Gerenciador_de_Atividades.Data;

/// <summary>
/// Convenção de gravação no SQLite: datas e datas/horas sempre como texto ISO (ordenáveis e comparáveis).
/// </summary>
public static class FormatoBanco
{
    public const string FormatoData = "yyyy-MM-dd";
    public const string FormatoDataHora = "yyyy-MM-dd HH:mm:ss";

    public static string Data(DateOnly data) => data.ToString(FormatoData, CultureInfo.InvariantCulture);

    public static string? Data(DateOnly? data) => data is null ? null : Data(data.Value);

    public static string DataHora(DateTime dataHora) => dataHora.ToString(FormatoDataHora, CultureInfo.InvariantCulture);

    public static string? DataHora(DateTime? dataHora) => dataHora is null ? null : DataHora(dataHora.Value);
}
