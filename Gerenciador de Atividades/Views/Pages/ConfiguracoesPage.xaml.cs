using Gerenciador_de_Atividades.ViewModels.Pages;
using Wpf.Ui.Abstractions.Controls;

namespace Gerenciador_de_Atividades.Views.Pages;

public partial class ConfiguracoesPage : INavigableView<ConfiguracoesViewModel>
{
    public ConfiguracoesPage(ConfiguracoesViewModel viewModel)
    {
        ViewModel = viewModel;
        DataContext = this;

        InitializeComponent();
    }

    public ConfiguracoesViewModel ViewModel { get; }
}
