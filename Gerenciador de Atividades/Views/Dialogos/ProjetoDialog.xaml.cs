using Gerenciador_de_Atividades.ViewModels.Dialogos;
using Wpf.Ui.Controls;

namespace Gerenciador_de_Atividades.Views.Dialogos;

public partial class ProjetoDialog : ContentDialog
{
    public ProjetoDialog(ProjetoFormViewModel viewModel)
    {
        ViewModel = viewModel;
        DataContext = viewModel;

        InitializeComponent();
    }

    public ProjetoFormViewModel ViewModel { get; }

    protected override void OnLoaded()
    {
        base.OnLoaded();
        CampoNome.Focus();
        CampoNome.SelectAll();
    }

    protected override void OnButtonClick(ContentDialogButton button)
    {
        // Mantém o diálogo aberto enquanto houver erro de validação.
        if (button == ContentDialogButton.Primary && !ViewModel.Validar())
        {
            CampoNome.Focus();
            return;
        }

        base.OnButtonClick(button);
    }
}
