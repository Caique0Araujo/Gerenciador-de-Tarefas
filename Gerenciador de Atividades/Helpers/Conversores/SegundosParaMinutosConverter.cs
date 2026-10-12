using System.Windows.Data;

namespace Gerenciador_de_Atividades.Helpers.Conversores;

/// <summary>Segundos (int) ↔ minutos totais arredondados. Na volta, número puro = minutos (ou qualquer formato de tempo).</summary>
[ValueConversion(typeof(int), typeof(string))]
public class SegundosParaMinutosConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        value is int segundos ? Tempo.MinutosArredondados(segundos).ToString(CultureInfo.InvariantCulture) : string.Empty;

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        Tempo.TryParse(value as string, out var segundos) ? segundos : DependencyProperty.UnsetValue;
}
