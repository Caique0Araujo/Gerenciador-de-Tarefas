using Gerenciador_de_Atividades.Helpers;
using Gerenciador_de_Atividades.Models;
using Gerenciador_de_Atividades.Services.Planilha;

namespace Gerenciador_de_Atividades.ViewModels.Pages;

/// <summary>Linha da grade de atividades.</summary>
public partial class AtividadeItemViewModel(AtividadeDetalhe modelo) : ObservableObject
{
    public AtividadeDetalhe Modelo { get; } = modelo;

    public int Id => Modelo.Id;

    public DateOnly Data => Modelo.Data;

    /// <summary>"seg, 13/10" (cartões do quadro por status).</summary>
    public string DataTexto => FormatoData.DiaEData(Modelo.Data);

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

    /// <summary>Cartão selecionado no quadro Kanban (tarefa 40; a lista usa a seleção do DataGrid).</summary>
    [ObservableProperty]
    private bool _selecionadoNoQuadro;

    // ---------------- Registro na planilha (tarefa 37) ----------------

    /// <summary>Se o tipo desta atividade tem planilha pronta (preenchido a cada carga da listagem).</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(PodeRegistrarPlanilha), nameof(DicaPlanilha))]
    private SituacaoRegistroPlanilha? _situacaoPlanilha;

    /// <summary>Último envio para a planilha, ou nulo se nunca foi enviada.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(EnviadaPlanilha), nameof(DicaPlanilha))]
    private EnvioPlanilha? _ultimoEnvioPlanilha;

    /// <summary>Envio em andamento (mostra o "carregando" no lugar do botão).</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(PodeRegistrarPlanilha))]
    private bool _enviandoPlanilha;

    public bool PodeRegistrarPlanilha => SituacaoPlanilha?.PodeEnviar == true && !EnviandoPlanilha;

    public bool EnviadaPlanilha => UltimoEnvioPlanilha is not null;

    public string DicaPlanilha
    {
        get
        {
            if (SituacaoPlanilha is not { PodeEnviar: true } situacao)
            {
                return SituacaoPlanilha?.Dica ?? string.Empty;
            }

            if (UltimoEnvioPlanilha is not { } envio)
            {
                return situacao.Dica;
            }

            var linha = envio.Linha is int l ? $", linha {l}" : string.Empty;
            return $"Já registrada em \"{envio.DestinoNome}\" em {envio.EnviadoEm:dd/MM 'às' HH:mm}{linha}. Clique para enviar de novo.";
        }
    }
}
