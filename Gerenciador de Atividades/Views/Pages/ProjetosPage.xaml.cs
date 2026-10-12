using Gerenciador_de_Atividades.ViewModels.Pages;
using Wpf.Ui.Abstractions.Controls;

namespace Gerenciador_de_Atividades.Views.Pages;

public partial class ProjetosPage : INavigableView<ProjetosViewModel>
{
    public ProjetosPage(ProjetosViewModel viewModel)
    {
        ViewModel = viewModel;
        DataContext = this;

        InitializeComponent();
    }

    public ProjetosViewModel ViewModel { get; }
}
