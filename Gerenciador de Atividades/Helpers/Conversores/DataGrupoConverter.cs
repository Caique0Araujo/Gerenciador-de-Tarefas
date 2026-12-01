using System.Windows.Data;

namespace Gerenciador_de_Atividades.Helpers.Conversores;

/// <summary>Data do grupo → "Hoje · seg, 12/10", "Ontem · dom, 11/10", "Sex, 09/10" ou "Sem data" (nula, issue #10).</summary>
public class DataGrupoConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is null)
        {
            return "Sem data";
        }

        if (value is not DateOnly data)
        {
            return value?.ToString() ?? string.Empty;
        }

        var texto = FormatoData.DiaEData(data);
        var hoje = DateOnly.FromDateTime(DateTime.Today);

        if (data == hoje)
        {
            return $"Hoje · {texto}";
        }

        if (data == hoje.AddDays(-1))
        {
            return $"Ontem · {texto}";
        }

        if (data.Year != hoje.Year)
        {
            texto = FormatoData.DiaEDataComAno(data);
        }

        return FormatoData.Capitalizar(texto);
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}
