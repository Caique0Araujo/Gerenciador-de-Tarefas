using Gerenciador_de_Atividades.Helpers;
using Gerenciador_de_Atividades.Models;

namespace Gerenciador_de_Atividades.ViewModels.Pages;

/// <summary>Coluna do quadro Kanban (tarefa 40): título, totais e cartões.</summary>
public partial class ColunaQuadroViewModel(ColunaKanban<AtividadeItemViewModel> coluna) : ObservableObject
{
    public ColunaKanban<AtividadeItemViewModel> Modelo { get; } = coluna;

    public string Titulo => Modelo.Titulo;

    public string? Subtitulo => Modelo.Subtitulo;

    public bool TemSubtitulo => !string.IsNullOrEmpty(Modelo.Subtitulo);

    public StatusAtividade? Status => Modelo.Status;

    public DateOnly? Data => Modelo.Data;

    /// <summary>Coluna "Sem data" do quadro por dia (issue #10).</summary>
    public bool SemData => Modelo.SemData;

    public bool EhHoje => Modelo.EhHoje;

    public bool AceitaSoltar => Modelo.AceitaSoltar;

    public IReadOnlyList<AtividadeItemViewModel> Itens => Modelo.Itens;

    public bool Vazia => Itens.Count == 0;

    public int Quantidade => Itens.Count;

    /// <summary>Tempo total da coluna (HH:MM).</summary>
    public string Total => Tempo.FormatarHHMM(Itens.Sum(i => i.DuracaoSegundos));

    /// <summary>"01:30 a registrar", ou vazio se tudo estiver registrado.</summary>
    public string ARegistrar
    {
        get
        {
            var pendente = Itens.Where(i => !i.Registrado).Sum(i => i.DuracaoSegundos);
            return pendente > 0 ? $"{Tempo.FormatarHHMM(pendente)} a registrar" : string.Empty;
        }
    }

    public bool TemARegistrar => ARegistrar.Length > 0;

    /// <summary>Um cartão está sendo arrastado por cima desta coluna.</summary>
    [ObservableProperty]
    private bool _realceArraste;

    /// <summary>Texto da área vazia.</summary>
    public string TextoVazio => AceitaSoltar ? "Arraste atividades para cá" : "Nenhuma atividade";
}
