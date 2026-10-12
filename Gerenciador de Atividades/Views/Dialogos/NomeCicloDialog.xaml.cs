using Gerenciador_de_Atividades.ViewModels.Dialogos;
using Wpf.Ui.Controls;

namespace Gerenciador_de_Atividades.Views.Dialogos;

public partial class NomeCicloDialog : ContentDialog
{
    public NomeCicloDialog(NomeCicloFormViewModel viewModel, bool permiteCancelar = true)
    {
        ViewModel = viewModel;
        PermiteCancelar = permiteCancelar;
        DataContext = viewModel;

        InitializeComponent();
    }

    public NomeCicloFormViewModel ViewModel { get; }

    /// <summary>Quando falso (primeiro ciclo), o botão Cancelar fica oculto e o Esc é ignorado.</summary>
    public bool PermiteCancelar { get; }

    public override void OnApplyTemplate()
    {
        base.OnApplyTemplate();

        if (!PermiteCancelar && GetTemplateChild("CloseButton") is UIElement botaoFechar)
        {
            botaoFechar.Visibility = Visibility.Collapsed;
        }
    }

    protected override void OnLoaded()
    {
        base.OnLoaded();
        CampoNome.Focus();
        CampoNome.SelectAll();
    }

    protected override void OnButtonClick(ContentDialogButton button)
    {
        if (button == ContentDialogButton.Close && !PermiteCancelar)
        {
            return;
        }

        if (button == ContentDialogButton.Primary && !ViewModel.Validar())
        {
            CampoNome.Focus();
            return;
        }

        base.OnButtonClick(button);
    }
}
