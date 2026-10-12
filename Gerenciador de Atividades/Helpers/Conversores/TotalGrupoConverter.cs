using System.Collections;
using System.Windows.Data;
using Gerenciador_de_Atividades.ViewModels.Pages;

namespace Gerenciador_de_Atividades.Helpers.Conversores;

/// <summary>Itens de um grupo da grade → "3 atividades · 07:45:00".</summary>
public class TotalGrupoConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is not IEnumerable itens)
        {
            return string.Empty;
        }

        var lista = itens.OfType<AtividadeItemViewModel>().ToList();
        var total = lista.Sum(i => i.DuracaoSegundos);
        var quantidade = lista.Count == 1 ? "1 atividade" : $"{lista.Count} atividades";
        return $"{quantidade} · {Tempo.FormatarHHMMSS(total)}";
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}
