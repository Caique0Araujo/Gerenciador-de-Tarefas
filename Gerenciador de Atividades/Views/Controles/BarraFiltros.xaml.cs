namespace Gerenciador_de_Atividades.Views.Controles;

/// <summary>Barra de filtros reutilizável (DataContext = FiltrosViewModel).</summary>
public partial class BarraFiltros
{
    private long _painelFechadoEm;

    public BarraFiltros()
    {
        InitializeComponent();

        // Com o painel aberto, clicar no próprio botão "Filtros" fecha o painel (StaysOpen=False) e o mesmo clique o
        // reabriria: ignora o clique que chega logo depois do fechamento.
        PainelFiltros.Closed += (_, _) => _painelFechadoEm = Environment.TickCount64;
        BotaoFiltros.PreviewMouseLeftButtonDown += (_, e) =>
        {
            if (Environment.TickCount64 - _painelFechadoEm < 250)
            {
                e.Handled = true;
            }
        };
    }

    /// <summary>Coloca o cursor na busca (Ctrl+F).</summary>
    public void FocarBusca()
    {
        CampoBusca.Focus();
        CampoBusca.SelectAll();
    }
}
