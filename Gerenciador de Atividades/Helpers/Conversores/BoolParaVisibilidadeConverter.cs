using System.Windows.Data;

namespace Gerenciador_de_Atividades.Helpers.Conversores;

/// <summary>true → Visible, false → Collapsed. Com <see cref="Inverter"/> = true, o contrário.</summary>
[ValueConversion(typeof(bool), typeof(Visibility))]
public class BoolParaVisibilidadeConverter : IValueConverter
{
    public bool Inverter { get; set; }

    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        var visivel = value is true;
        return visivel ^ Inverter ? Visibility.Visible : Visibility.Collapsed;
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        (value is Visibility.Visible) ^ Inverter;
}
