using Gerenciador_de_Atividades.Helpers;
using Gerenciador_de_Atividades.Models;

namespace Gerenciador_de_Atividades.ViewModels.Pages;

/// <summary>Linha da grade de atividades.</summary>
public partial class AtividadeItemViewModel(AtividadeDetalhe modelo) : ObservableObject
{
    public AtividadeDetalhe Modelo { get; } = modelo;

    public int Id => Modelo.Id;

    public DateOnly Data => Modelo.Data;

    public string Descricao => Modelo.Descricao;

    private int _segundosAoVivo;

    /// <summary>Tempo gravado + tempo do cronômetro em andamento (quando é esta a atividade cronometrada).</summary>
    public int DuracaoSegundos => Modelo.DuracaoSegundos + _segundosAoVivo;

    public string TempoFormatado => Tempo.FormatarHHMMSS(DuracaoSegundos);

    public int Minutos => Tempo.MinutosArredondados(DuracaoSegundos);

    /// <summary>Esta atividade está com o cronômetro ligado.</summary>
    [ObservableProperty]
    private bool _cronometroAtivo;

    /// <summary>Atualiza o tempo exibido enquanto o cronômetro corre.</summary>
    public void DefinirTempoAoVivo(int segundos)
    {
        if (_segundosAoVivo == segundos)
        {
            return;
        }

        _segundosAoVivo = segundos;
        OnPropertyChanged(nameof(DuracaoSegundos));
        OnPropertyChanged(nameof(TempoFormatado));
        OnPropertyChanged(nameof(Minutos));
    }

    public string TipoNome => Modelo.TipoNome;

    public string TipoCor => Modelo.TipoCor;

    public bool TemProjeto => Modelo.ProjetoId is not null;

    public string ProjetoRotulo => Modelo.ProjetoRotulo;

    public string? ProjetoCor => Modelo.ProjetoCor;

    public string ProjetoDica => Modelo.ProjetoNome ?? "Geral: atividade sem projeto específico";

    public string CicloNome => Modelo.CicloNome;

    public string? Observacoes => Modelo.Observacoes;

    public bool TemObservacoes => !string.IsNullOrWhiteSpace(Modelo.Observacoes);

    [ObservableProperty]
    private bool _registrado = modelo.Registrado;

    public StatusAtividade Status => Modelo.Status;

    public string StatusNome => Modelo.Status.Nome();

    public bool Executando => Modelo.Status == StatusAtividade.Executando;

    public bool Concluida => Modelo.Status == StatusAtividade.Concluida;

    public bool TemPrevisto => Modelo.TempoPrevistoSegundos is not null;

    /// <summary>Tempo previsto em HH:MM:SS, ou vazio quando não houver.</summary>
    public string TempoPrevistoFormatado =>
        Modelo.TempoPrevistoSegundos is int previsto ? Tempo.FormatarHHMMSS(previsto) : string.Empty;
}
