namespace Gerenciador_de_Atividades.Views.Controles;

/// <summary>Barra de filtros reutilizável (DataContext = FiltrosViewModel).</summary>
public partial class BarraFiltros
{
    public BarraFiltros()
    {
        InitializeComponent();
    }

    /// <summary>Coloca o cursor na busca (Ctrl+F).</summary>
    public void FocarBusca()
    {
        CampoBusca.Focus();
        CampoBusca.SelectAll();
    }
}
