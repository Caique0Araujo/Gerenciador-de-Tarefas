using Gerenciador_de_Atividades.Helpers;
using Gerenciador_de_Atividades.Models;
using Gerenciador_de_Atividades.Services;

namespace Gerenciador_de_Atividades.ViewModels.Pages;

/// <summary>Quadro Kanban (tarefa 40): alternância lista/quadro, agrupamento por status ou por dia, semana e arrastar.</summary>
public partial class AtividadesViewModel
{
    /// <summary>Mostrando o quadro (verdadeiro) ou a lista (falso).</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ModoLista), nameof(ModoQuadroBotao), nameof(MostrarEstadoVazio))]
    private bool _modoQuadro;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(PorDia), nameof(PorStatus))]
    private AgrupamentoQuadro _tipoAgrupamento;

    /// <summary>Segunda-feira da semana mostrada no quadro por dia.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(TituloSemana), nameof(EhEstaSemana))]
    private DateOnly _semanaInicio;

    [ObservableProperty]
    private List<ColunaQuadroViewModel> _colunas = [];

    // Propriedades dos botões de alternância (ToggleButton): clicar no que já está marcado não desmarca.

    /// <summary>Botão "Lista" (e visibilidade da grade).</summary>
    public bool ModoLista
    {
        get => !ModoQuadro;
        set => Escolher(value, () => ModoQuadro = false, nameof(ModoLista));
    }

    /// <summary>Botão "Quadro".</summary>
    public bool ModoQuadroBotao
    {
        get => ModoQuadro;
        set => Escolher(value, () => ModoQuadro = true, nameof(ModoQuadroBotao));
    }

    public bool PorDia
    {
        get => TipoAgrupamento == AgrupamentoQuadro.Dia;
        set => Escolher(value, () => TipoAgrupamento = AgrupamentoQuadro.Dia, nameof(PorDia));
    }

    public bool PorStatus
    {
        get => TipoAgrupamento == AgrupamentoQuadro.Status;
        set => Escolher(value, () => TipoAgrupamento = AgrupamentoQuadro.Status, nameof(PorStatus));
    }

    public string TituloSemana => QuadroKanban.TituloDaSemana(SemanaInicio);

    public bool EhEstaSemana => SemanaInicio == QuadroKanban.InicioDaSemana(Hoje);

    /// <summary>A lista mostra o "estado vazio"; o quadro mostra as colunas vazias.</summary>
    public bool MostrarEstadoVazio => SemAtividades && !ModoQuadro;

    private DateOnly Hoje => DateOnly.FromDateTime(_relogio.GetLocalNow().DateTime);

    /// <summary>Marcou: aplica. Desmarcou o que já estava escolhido: devolve a marcação ao botão.</summary>
    private void Escolher(bool marcado, Action aplicar, string propriedade)
    {
        if (marcado)
        {
            aplicar();
            return;
        }

        if (Application.Current?.Dispatcher is { } dispatcher)
        {
            dispatcher.BeginInvoke(() => OnPropertyChanged(propriedade));
        }
    }

    /// <summary>Lê a última visualização/agrupamento (no construtor, sem disparar recargas).</summary>
    private void CarregarPreferenciasDoQuadro()
    {
#pragma warning disable MVVMTK0034 // valores iniciais sem notificações nem gravação
        _modoQuadro = _configuracoes.Visualizacao == VisualizacaoAtividades.Quadro;
        _tipoAgrupamento = _configuracoes.AgrupamentoDoQuadro;
        _semanaInicio = QuadroKanban.InicioDaSemana(Hoje);
#pragma warning restore MVVMTK0034
    }

    partial void OnModoQuadroChanged(bool value)
    {
        _configuracoes.Visualizacao = value ? VisualizacaoAtividades.Quadro : VisualizacaoAtividades.Lista;
        LimparSelecaoDoQuadro();
        _ = RecarregarAsync();
    }

    partial void OnTipoAgrupamentoChanged(AgrupamentoQuadro value)
    {
        _configuracoes.AgrupamentoDoQuadro = value;
        _ = RecarregarAsync();
    }

    partial void OnSemanaInicioChanged(DateOnly value)
    {
        if (ModoQuadro && PorDia)
        {
            _ = RecarregarAsync();
        }
    }

    /// <summary>Ctrl+L: alterna entre lista e quadro.</summary>
    [RelayCommand]
    private void AlternarVisualizacao() => ModoQuadro = !ModoQuadro;

    [RelayCommand]
    private void SemanaAnterior() => SemanaInicio = SemanaInicio.AddDays(-7);

    [RelayCommand]
    private void ProximaSemana() => SemanaInicio = SemanaInicio.AddDays(7);

    [RelayCommand]
    private void EstaSemana() => SemanaInicio = QuadroKanban.InicioDaSemana(Hoje);

    /// <summary>
    /// No quadro por dia, a semana escolhida substitui o período dos filtros; as sem data vêm sempre, para a coluna
    /// "Sem data" (de onde se arrasta para o dia certo, issue #10).
    /// </summary>
    private void AjustarFiltroDoQuadro(FiltroAtividades filtro)
    {
        if (ModoQuadro && PorDia)
        {
            filtro.SomenteSemData = false;
            filtro.DataInicio = SemanaInicio;
            filtro.DataFim = SemanaInicio.AddDays(6);
            filtro.IncluirSemData = true;
        }
    }

    /// <summary>Remonta as colunas a partir dos itens carregados.</summary>
    private void AtualizarQuadro()
    {
        OnPropertyChanged(nameof(MostrarEstadoVazio));
        OnPropertyChanged(nameof(EhEstaSemana));

        if (!ModoQuadro)
        {
            Colunas = [];
            return;
        }

        QuantidadeSelecionada = 0; // os itens foram recriados; a seleção (se houver) é restaurada logo depois

        var colunas = PorDia
            ? QuadroKanban.PorDia(Itens, i => i.Data, SemanaInicio, _configuracoes.DiasUteis, Hoje)
            : QuadroKanban.PorStatus(Itens, i => i.Status, i => i.Data, Hoje);

        Colunas = colunas.Select(c => new ColunaQuadroViewModel(c)).ToList();
    }

    // ---------------- Seleção no quadro ----------------

    /// <summary>Clique num cartão: seleciona só ele, ou (com Ctrl) inclui/tira da seleção.</summary>
    public void SelecionarNoQuadro(AtividadeItemViewModel item, bool alternar)
    {
        if (!alternar)
        {
            foreach (var outro in Itens.Where(i => i.SelecionadoNoQuadro && i != item))
            {
                outro.SelecionadoNoQuadro = false;
            }

            item.SelecionadoNoQuadro = true;
        }
        else
        {
            item.SelecionadoNoQuadro = !item.SelecionadoNoQuadro;
        }

        Selecionada = item.SelecionadoNoQuadro ? item : Itens.FirstOrDefault(i => i.SelecionadoNoQuadro);
        QuantidadeSelecionada = Itens.Count(i => i.SelecionadoNoQuadro);
    }

    /// <summary>Cartões selecionados no quadro, na ordem da listagem.</summary>
    public IReadOnlyList<AtividadeItemViewModel> SelecionadasNoQuadro() =>
        Itens.Where(i => i.SelecionadoNoQuadro).ToList();

    private void LimparSelecaoDoQuadro()
    {
        foreach (var item in Itens)
        {
            item.SelecionadoNoQuadro = false;
        }
    }

    /// <summary>Setas no quadro: ↑/↓ dentro da coluna, ←/→ entre colunas.</summary>
    public AtividadeItemViewModel? Navegar(int colunas, int linhas)
    {
        if (Colunas.Count == 0)
        {
            return null;
        }

        var atual = Selecionada;
        var indiceColuna = atual is null ? -1 : Colunas.FindIndex(c => c.Itens.Contains(atual));
        if (indiceColuna < 0)
        {
            var primeira = Colunas.SelectMany(c => c.Itens).FirstOrDefault();
            if (primeira is not null)
            {
                SelecionarNoQuadro(primeira, alternar: false);
            }

            return primeira;
        }

        var indiceItem = Colunas[indiceColuna].Itens.ToList().IndexOf(atual!);
        if (colunas != 0)
        {
            // Próxima coluna (na direção) que tenha cartões; mantém a "altura" quando dá.
            for (var c = indiceColuna + colunas; c >= 0 && c < Colunas.Count; c += colunas)
            {
                if (Colunas[c].Itens.Count > 0)
                {
                    var destino = Colunas[c].Itens[Math.Min(indiceItem, Colunas[c].Itens.Count - 1)];
                    SelecionarNoQuadro(destino, alternar: false);
                    return destino;
                }
            }

            return null;
        }

        var novo = indiceItem + linhas;
        if (novo < 0 || novo >= Colunas[indiceColuna].Itens.Count)
        {
            return null;
        }

        var alvo = Colunas[indiceColuna].Itens[novo];
        SelecionarNoQuadro(alvo, alternar: false);
        return alvo;
    }

    // ---------------- Criar e soltar ----------------

    /// <summary>Botão + da coluna: nova atividade já com o status (por status) ou a data (por dia) da coluna.</summary>
    [RelayCommand]
    private async Task NovaAtividadeNaColuna(ColunaQuadroViewModel? coluna)
    {
        if (coluna is null || !await PodeDescartarEdicaoAsync())
        {
            return;
        }

        var nova = _servico.CriarNova();
        if (coluna.Data is DateOnly data)
        {
            nova.Data = data;
        }
        else if (coluna.SemData)
        {
            nova.Data = null;
        }

        if (coluna.Status is StatusAtividade status)
        {
            nova.Status = status;
        }

        AbrirPainel(nova);
    }

    /// <summary>Alt+←/→ no quadro: leva a atividade selecionada para a coluna ao lado.</summary>
    public async Task<bool> MoverDeColunaAsync(int direcao)
    {
        var item = Selecionada;
        if (item is null || Colunas.Count == 0)
        {
            return false;
        }

        var atual = Colunas.FindIndex(c => c.Itens.Contains(item));
        var alvo = atual + Math.Sign(direcao);
        while (alvo >= 0 && alvo < Colunas.Count && !Colunas[alvo].AceitaSoltar)
        {
            alvo += Math.Sign(direcao);
        }

        if (atual < 0 || alvo < 0 || alvo >= Colunas.Count)
        {
            return false;
        }

        await SoltarNoQuadroAsync(item, Colunas[alvo], indice: 0, copiar: false);
        return true;
    }

    /// <summary>
    /// Cartão solto numa coluna. Por status: muda o status (Concluída pausa e soma o cronômetro). Por dia: muda a data
    /// (ou, com <paramref name="copiar"/>, cria uma cópia zerada naquele dia) e coloca na posição <paramref name="indice"/>
    /// entre os cartões visíveis da coluna (sem contar o próprio cartão).
    /// </summary>
    public async Task SoltarNoQuadroAsync(AtividadeItemViewModel item, ColunaQuadroViewModel coluna, int indice, bool copiar)
    {
        if (!coluna.AceitaSoltar)
        {
            return;
        }

        try
        {
            if (coluna.Status is StatusAtividade status)
            {
                if (status != item.Status)
                {
                    await (status == StatusAtividade.Concluida
                        ? ConcluirAsync([item])
                        : DefinirStatusAsync([item], status));
                }

                return;
            }

            if (coluna.Data is null && !coluna.SemData)
            {
                return;
            }

            var data = coluna.Data; // nulo na coluna "Sem data"

            var idAlvo = item.Id;
            if (copiar)
            {
                if (await _dialogos.PerguntarCopiarSubtarefasAsync([item.Modelo]) is not bool comSubtarefas)
                {
                    return;
                }

                var copia = _servico.CriarCopia(item.Modelo, data, out var aviso, comSubtarefas);
                var problema = aviso ?? _servico.Validar(copia);
                if (problema is not null)
                {
                    _notificacao.Aviso(problema);
                    return;
                }

                idAlvo = _servico.Salvar(copia).Id;
                _notificacao.Sucesso(data is DateOnly dia ? $"Cópia criada em {FormatoData.DiaEData(dia)}." : "Cópia criada sem data.");
            }
            else if (item.Data != data)
            {
                var atual = _atividades.Obter(item.Id);
                if (atual is null)
                {
                    _notificacao.Aviso("Esta atividade não existe mais.");
                    await RecarregarAsync();
                    return;
                }

                atual.Data = data;
                _atividades.Atualizar(atual); // vai para o topo do novo dia
            }

            var visiveis = coluna.Itens.Select(i => i.Id).ToList();
            var novaOrdem = QuadroKanban.OrdemAoSoltar(_atividades.ListarIdsDoDia(data), visiveis, idAlvo, indice);
            if (novaOrdem is not null)
            {
                _atividades.Reordenar(novaOrdem);
            }

            NotificarAlteracao();
            await RecarregarAsync(idAlvo);
        }
        catch (Exception ex)
        {
            Log.Erro("Falha ao mover cartão no quadro.", ex);
            _notificacao.Erro($"Não foi possível mover: {ex.Message}");
        }
    }
}
