using System.Windows.Data;

namespace Gerenciador_de_Atividades.Helpers.Conversores;

/// <summary>Texto preenchido → Visible; nulo/vazio → Collapsed.</summary>
[ValueConversion(typeof(string), typeof(Visibility))]
public class TextoParaVisibilidadeConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        string.IsNullOrWhiteSpace(value as string) ? Visibility.Collapsed : Visibility.Visible;

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}
