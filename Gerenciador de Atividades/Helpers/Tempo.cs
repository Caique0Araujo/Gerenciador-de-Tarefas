using System.Text.RegularExpressions;

namespace Gerenciador_de_Atividades.Helpers;

/// <summary>
/// Toda a lógica de tempo do app. O tempo é sempre guardado em segundos;
/// HH:MM:SS e minutos são apenas formas de exibir/digitar.
/// </summary>
/// <remarks>
/// Formatos aceitos ao digitar (com ou sem espaços, maiúsculas ou minúsculas):
/// <list type="bullet">
/// <item><c>90</c> → número puro é sempre <b>minutos</b> (90 min)</item>
/// <item><c>1:30</c>, <c>01:30:00</c>, <c>26:15:00</c> → horas:minutos[:segundos]</item>
/// <item><c>90m</c>, <c>90min</c>, <c>1h</c>, <c>1h30</c>, <c>4h 32m</c>, <c>2h05m10s</c>, <c>45s</c></item>
/// <item><c>1,5h</c> ou <c>1.5h</c> → horas decimais</item>
/// </list>
/// Campo vazio é aceito e vale zero.
/// </remarks>
public static partial class Tempo
{
    /// <summary>Limite de segurança: 9.999 horas.</summary>
    public const int MaximoSegundos = 9_999 * 3600;

    [GeneratedRegex(@"^\d+$")]
    private static partial Regex SoNumero();

    [GeneratedRegex(@"^(\d+):(\d{1,2})(?::(\d{1,2}))?$")]
    private static partial Regex FormatoRelogio();

    [GeneratedRegex(@"^(\d+)h(\d{1,2})$")]
    private static partial Regex HorasEMinutosSemUnidade();

    [GeneratedRegex(@"^(?:(\d+(?:\.\d+)?)h)?(?:(\d+(?:\.\d+)?)m(?:in)?)?(?:(\d+)s)?$")]
    private static partial Regex FormatoComUnidades();

    /// <summary>Interpreta o texto digitado. Retorna falso (sem exceção) se não for um tempo válido.</summary>
    public static bool TryParse(string? texto, out int segundos)
    {
        segundos = 0;

        if (string.IsNullOrWhiteSpace(texto))
        {
            return true;
        }

        var t = new string(texto.Where(c => !char.IsWhiteSpace(c)).ToArray())
            .ToLowerInvariant()
            .Replace(',', '.');

        double total;

        if (SoNumero().IsMatch(t))
        {
            if (!double.TryParse(t, NumberStyles.None, CultureInfo.InvariantCulture, out var minutos))
            {
                return false;
            }

            total = minutos * 60;
        }
        else if (FormatoRelogio().Match(t) is { Success: true } relogio)
        {
            var h = int.Parse(relogio.Groups[1].Value, CultureInfo.InvariantCulture);
            var m = int.Parse(relogio.Groups[2].Value, CultureInfo.InvariantCulture);
            var s = relogio.Groups[3].Success ? int.Parse(relogio.Groups[3].Value, CultureInfo.InvariantCulture) : 0;

            if (m > 59 || s > 59)
            {
                return false;
            }

            total = (h * 3600d) + (m * 60) + s;
        }
        else if (HorasEMinutosSemUnidade().Match(t) is { Success: true } hm)
        {
            var h = int.Parse(hm.Groups[1].Value, CultureInfo.InvariantCulture);
            var m = int.Parse(hm.Groups[2].Value, CultureInfo.InvariantCulture);

            if (m > 59)
            {
                return false;
            }

            total = (h * 3600d) + (m * 60);
        }
        else if (FormatoComUnidades().Match(t) is { Success: true } unidades
                 && (unidades.Groups[1].Success || unidades.Groups[2].Success || unidades.Groups[3].Success))
        {
            total = 0;
            if (unidades.Groups[1].Success)
            {
                total += double.Parse(unidades.Groups[1].Value, CultureInfo.InvariantCulture) * 3600;
            }

            if (unidades.Groups[2].Success)
            {
                total += double.Parse(unidades.Groups[2].Value, CultureInfo.InvariantCulture) * 60;
            }

            if (unidades.Groups[3].Success)
            {
                total += double.Parse(unidades.Groups[3].Value, CultureInfo.InvariantCulture);
            }
        }
        else
        {
            return false;
        }

        if (total < 0 || total > MaximoSegundos)
        {
            return false;
        }

        segundos = (int)Math.Round(total, MidpointRounding.AwayFromZero);
        return true;
    }

    /// <summary>Formato HH:MM:SS (horas podem passar de 24, ex.: 26:15:00).</summary>
    public static string FormatarHHMMSS(int segundos)
    {
        segundos = Math.Max(0, segundos);
        var horas = segundos / 3600;
        var minutos = segundos % 3600 / 60;
        var resto = segundos % 60;
        return $"{horas:00}:{minutos:00}:{resto:00}";
    }

    /// <summary>Formato HH:MM, a partir dos minutos arredondados (usado no resumo da daily).</summary>
    public static string FormatarHHMM(int segundos)
    {
        var minutos = MinutosArredondados(segundos);
        return $"{minutos / 60:00}:{minutos % 60:00}";
    }

    /// <summary>Minutos totais arredondados ao mais próximo: 30 segundos ou mais arredondam para cima.</summary>
    public static int MinutosArredondados(int segundos) => (Math.Max(0, segundos) + 30) / 60;

    public static int SegundosDeMinutos(int minutos) => Math.Max(0, minutos) * 60;
}
