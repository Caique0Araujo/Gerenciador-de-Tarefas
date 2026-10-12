using Gerenciador_de_Atividades.ViewModels.Dialogos;
using Wpf.Ui.Controls;

namespace Gerenciador_de_Atividades.Views.Dialogos;

public partial class ResumoDailyDialog : ContentDialog
{
    public ResumoDailyDialog(ResumoDailyViewModel viewModel)
    {
        ViewModel = viewModel;
        DataContext = viewModel;

        InitializeComponent();
    }

    public ResumoDailyViewModel ViewModel { get; }

    protected override void OnLoaded()
    {
        base.OnLoaded();
        CampoTexto.Focus();
        CampoTexto.CaretIndex = CampoTexto.Text.Length;
    }
}
