namespace Gerenciador_de_Atividades.Helpers;

/// <summary>
/// Regras puras da hora limite do cronômetro (tarefa 42): o cronômetro só é interrompido quando <b>atravessa</b> a hora
/// limite. Quem inicia depois dela (hora extra consciente) só será lembrado na hora limite do dia seguinte.
/// </summary>
public static class HoraLimite
{
    public static readonly TimeOnly Padrao = new(18, 0);

    private static readonly string[] Formatos = ["HH:mm", "H:mm"];

    /// <summary>Primeira hora limite depois do início: no mesmo dia, se começou antes dela; senão, no dia seguinte.</summary>
    public static DateTime ProximaApos(DateTime inicio, TimeOnly limite)
    {
        var mesmoDia = inicio.Date + limite.ToTimeSpan();
        return inicio < mesmoDia ? mesmoDia : mesmoDia.AddDays(1);
    }

    /// <summary>A hora limite que o cronômetro iniciado em <paramref name="inicio"/> já atravessou, ou nulo.</summary>
    public static DateTime? Atravessada(DateTime inicio, DateTime agora, TimeOnly limite)
    {
        var alvo = ProximaApos(inicio, limite);
        return agora >= alvo ? alvo : null;
    }

    /// <summary>Lê "18:00" ou "8:30".</summary>
    public static bool TentarLer(string? texto, out TimeOnly hora) =>
        TimeOnly.TryParseExact(texto?.Trim(), Formatos, CultureInfo.InvariantCulture, DateTimeStyles.None, out hora);

    public static string Formatar(TimeOnly hora) => hora.ToString("HH:mm", CultureInfo.InvariantCulture);
}
