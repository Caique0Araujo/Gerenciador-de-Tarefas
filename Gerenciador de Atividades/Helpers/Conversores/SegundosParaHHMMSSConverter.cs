using System.Windows.Data;

namespace Gerenciador_de_Atividades.Helpers.Conversores;

/// <summary>Segundos (int) ↔ texto "HH:MM:SS". Na volta aceita todos os formatos de <see cref="Tempo.TryParse"/>.</summary>
[ValueConversion(typeof(int), typeof(string))]
public class SegundosParaHHMMSSConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        value is int segundos ? Tempo.FormatarHHMMSS(segundos) : string.Empty;

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        Tempo.TryParse(value as string, out var segundos) ? segundos : DependencyProperty.UnsetValue;
}
