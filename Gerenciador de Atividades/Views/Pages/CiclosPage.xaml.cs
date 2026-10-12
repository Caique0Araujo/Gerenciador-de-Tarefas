using Gerenciador_de_Atividades.ViewModels.Pages;
using Wpf.Ui.Abstractions.Controls;

namespace Gerenciador_de_Atividades.Views.Pages;

public partial class CiclosPage : INavigableView<CiclosViewModel>
{
    public CiclosPage(CiclosViewModel viewModel)
    {
        ViewModel = viewModel;
        DataContext = this;

        InitializeComponent();
    }

    public CiclosViewModel ViewModel { get; }
}
