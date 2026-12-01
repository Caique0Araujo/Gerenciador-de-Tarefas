using Gerenciador_de_Atividades.Helpers;
using Gerenciador_de_Atividades.Models;
using Gerenciador_de_Atividades.Services.Planilha;

namespace Gerenciador_de_Atividades.ViewModels.Pages;

/// <summary>Linha da grade de atividades.</summary>
public partial class AtividadeItemViewModel(AtividadeDetalhe modelo) : ObservableObject
{
    public AtividadeDetalhe Modelo { get; } = modelo;

    public int Id => Modelo.Id;

    /// <summary>Dia da atividade; nulo = "Sem data" (issue #10). Também é a chave do agrupamento da lista.</summary>
    public DateOnly? Data => Modelo.Data;

    /// <summary>Para ordenar por coluna mantendo o grupo "Sem data" no topo (ordem decrescente de dia).</summary>
    public DateOnly DiaParaOrdenar => Modelo.Data ?? DateOnly.MaxValue;

    public bool SemData => Modelo.Data is null;

    /// <summary>"seg, 13/10" ou "Sem data" (cartões do quadro por status).</summary>
    public string DataTexto => Modelo.Data is DateOnly data ? FormatoData.DiaEData(data) : "Sem data";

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

    // ---------------- Subtarefas (tarefa 44) ----------------

    public List<Subtarefa> Subtarefas => Modelo.Subtarefas;

    public bool TemSubtarefas => Modelo.Subtarefas.Count > 0;

    /// <summary>"2/5": subtarefas concluídas / total.</summary>
    public string ResumoSubtarefas => $"{Modelo.Subtarefas.Count(s => s.Concluida)}/{Modelo.Subtarefas.Count}";

    /// <summary>Lista para o tooltip do quadro: "☑ Passo 1" / "☐ Passo 2", uma por linha.</summary>
    public string DicaSubtarefas => string.Join(Environment.NewLine, Modelo.Subtarefas.Select(s => (s.Concluida ? "☑ " : "☐ ") + s.Texto));

    /// <summary>Tem algo para mostrar ao expandir a linha (subtarefas ou anotações); sem nada, a seta fica apagada.</summary>
    public bool TemDetalhes => TemSubtarefas || TemObservacoes;

    /// <summary>Texto da caixa de anotações da linha expandida (grava enquanto digita).</summary>
    [ObservableProperty]
    private string _anotacoesEditadas = modelo.Observacoes ?? string.Empty;

    /// <summary>Depois de gravar as anotações: atualiza o ícone, o tooltip e a seta.</summary>
    public void AtualizarAnotacoes()
    {
        OnPropertyChanged(nameof(Observacoes));
        OnPropertyChanged(nameof(TemObservacoes));
        OnPropertyChanged(nameof(TemDetalhes));
    }

    /// <summary>Linha expandida na lista, mostrando o passo a passo e as observações.</summary>
    [ObservableProperty]
    private bool _expandida;

    /// <summary>Atualiza o progresso exibido depois de marcar/desmarcar uma subtarefa.</summary>
    public void AtualizarSubtarefas()
    {
        OnPropertyChanged(nameof(ResumoSubtarefas));
        OnPropertyChanged(nameof(DicaSubtarefas));
    }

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
