using System.ComponentModel;
using System.Windows.Data;
using CommunityToolkit.Mvvm.Messaging;
using Gerenciador_de_Atividades.Data.Repositorios;
using Gerenciador_de_Atividades.Helpers;
using Gerenciador_de_Atividades.Models;
using Gerenciador_de_Atividades.Services;
using Gerenciador_de_Atividades.Services.Planilha;

namespace Gerenciador_de_Atividades.ViewModels.Pages;

/// <summary>
/// Página principal: grade de atividades agrupada por dia, filtros, totalizadores e painel de criar/editar.
/// </summary>
public partial class AtividadesViewModel : ViewModelBase
{
    private readonly IAtividadeRepositorio _atividades;
    private readonly IAtividadeService _servico;
    private readonly ITipoRepositorio _tipos;
    private readonly IProjetoRepositorio _projetos;
    private readonly ICicloService _ciclos;
    private readonly INotificacaoService _notificacao;
    private readonly IDialogoService _dialogos;
    private readonly IMessenger _mensageiro;
    private readonly IAgrupamentoService _agrupamento;
    private readonly ICronometroService _cronometro;
    private readonly IFluxoCronometroService _fluxoCronometro;
    private readonly IRegistroPlanilhaService _registroPlanilha;
    private readonly IConfiguracaoService _configuracoes;
    private readonly TimeProvider _relogio;
    private int _versaoCarga;
    private List<Atividade>? _ultimaExclusao;

    public AtividadesViewModel(
        IAtividadeRepositorio atividades,
        IAtividadeService servico,
        ITipoRepositorio tipos,
        IProjetoRepositorio projetos,
        ICicloService ciclos,
        FiltrosViewModel filtros,
        INotificacaoService notificacao,
        IDialogoService dialogos,
        IAgrupamentoService agrupamento,
        ICronometroService cronometro,
        IFluxoCronometroService fluxoCronometro,
        IRegistroPlanilhaService registroPlanilha,
        IConfiguracaoService configuracoes,
        TimeProvider relogio,
        IMessenger mensageiro)
    {
        _registroPlanilha = registroPlanilha;
        _configuracoes = configuracoes;
        _relogio = relogio;
        CarregarPreferenciasDoQuadro();
        _agrupamento = agrupamento;
        _cronometro = cronometro;
        _fluxoCronometro = fluxoCronometro;

        // Tempo ao vivo na linha cronometrada; ao pausar/trocar, recarrega para mostrar o tempo gravado.
        _cronometro.Tick += (_, _) => AtualizarCronometroNasLinhas();
        _cronometro.Alterado += async (_, _) => await RecarregarAsync();
        _atividades = atividades;
        _servico = servico;
        _tipos = tipos;
        _projetos = projetos;
        _ciclos = ciclos;
        _notificacao = notificacao;
        _dialogos = dialogos;
        _mensageiro = mensageiro;

        Filtros = filtros;
        Filtros.Alterado += async (_, _) => await RecarregarAsync();

#pragma warning disable MVVMTK0034 // valores iniciais
        _itens = [];
        _itensView = CriarVisao(_itens);
#pragma warning restore MVVMTK0034
    }

    public FiltrosViewModel Filtros { get; }

    /// <summary>Fornecido pela tela: itens selecionados na grade (seleção múltipla).</summary>
    public Func<IReadOnlyList<AtividadeItemViewModel>>? ObterSelecionadas { get; set; }

    /// <summary>Quantidade de linhas selecionadas (atualizada pela tela); habilita as ações em lote.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(TemSelecao), nameof(TextoSelecao))]
    [NotifyCanExecuteChangedFor(nameof(VerTotalAtividadeCommand))]
    [NotifyCanExecuteChangedFor(nameof(ExcluirCommand), nameof(RepetirHojeCommand), nameof(MarcarRegistradasCommand), nameof(DesmarcarRegistradasCommand), nameof(AlternarRegistroSelecionadasCommand))]
    [NotifyCanExecuteChangedFor(nameof(ConcluirCommand), nameof(MarcarAFazerCommand), nameof(MarcarExecutandoCommand), nameof(MoverParaCimaCommand), nameof(MoverParaBaixoCommand))]
    private int _quantidadeSelecionada;

    public bool TemSelecao => QuantidadeSelecionada > 0;

    public string TextoSelecao => QuantidadeSelecionada == 1 ? "1 selecionada" : $"{QuantidadeSelecionada} selecionadas";

    /// <summary>Pede à tela para rolar até um item (ex.: depois de salvar).</summary>
    public event Action<AtividadeItemViewModel>? RolarParaItem;

    /// <summary>Pede à tela para focar a busca (Ctrl+F).</summary>
    public event Action? FocarBusca;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(SemAtividades), nameof(MostrarEstadoVazio))]
    private List<AtividadeItemViewModel> _itens;

    /// <summary>Visão agrupada por dia usada pela grade.</summary>
    [ObservableProperty]
    private ICollectionView _itensView;

    [ObservableProperty]
    private AtividadeItemViewModel? _selecionada;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(SemAtividades), nameof(MostrarEstadoVazio))]
    private bool _carregando;

    [ObservableProperty]
    private string _resumoQuantidade = string.Empty;

    [ObservableProperty]
    private string _resumoTotal = string.Empty;

    [ObservableProperty]
    private string _resumoPendente = string.Empty;

    [ObservableProperty]
    private bool _temPendentes;

    /// <summary>Alguma atividade da listagem tem tempo previsto (a coluna só aparece nesse caso).</summary>
    [ObservableProperty]
    private bool _temPrevisto;

    /// <summary>Registro em planilhas ligado: mostra a coluna do botão "Registrar na planilha".</summary>
    [ObservableProperty]
    private bool _mostrarColunaPlanilha;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(PainelAberto))]
    [NotifyCanExecuteChangedFor(nameof(SalvarCommand), nameof(SalvarECriarOutraCommand), nameof(CancelarEdicaoCommand), nameof(CopiarMinutosCommand))]
    [NotifyCanExecuteChangedFor(nameof(CronometrarFormularioCommand))]
    private AtividadeFormViewModel? _formulario;

    public bool PainelAberto => Formulario is not null;

    public bool SemAtividades => !Carregando && Itens.Count == 0;

    public string TextoEstadoVazio => Filtros.EhPadrao
        ? "Nenhuma atividade neste ciclo ainda."
        : "Nenhuma atividade encontrada com esses filtros.";

    protected override async void AoEntrar()
    {
        Filtros.Carregar();
        await RecarregarAsync();
    }

    /// <summary>Busca as atividades conforme os filtros e recalcula os totais.</summary>
    public async Task RecarregarAsync(int? selecionarId = null)
    {
        var versao = ++_versaoCarga;
        var filtro = Filtros.CriarFiltro();
        AjustarFiltroDoQuadro(filtro);
        var idSelecionado = selecionarId ?? Selecionada?.Id;

        Carregando = true;
        try
        {
            var (lista, situacoesPlanilha, enviosPlanilha) = await Task.Run(() =>
            {
                var atividades = _atividades.Listar(filtro);
                var situacoes = _registroPlanilha.Ativo ? _registroPlanilha.SituacoesPorTipo() : null;
                var envios = situacoes is null
                    ? new Dictionary<int, EnvioPlanilha>()
                    : _registroPlanilha.UltimosEnvios(atividades.Select(a => a.Id));
                return (atividades, situacoes, envios);
            });
            if (versao != _versaoCarga)
            {
                return; // uma carga mais nova já foi pedida
            }

            var expandidas = Itens.Where(i => i.Expandida).Select(i => i.Id).ToHashSet();
            var itens = lista.Select(a => new AtividadeItemViewModel(a) { Expandida = expandidas.Contains(a.Id) }).ToList();
            MostrarColunaPlanilha = situacoesPlanilha is not null;
            if (situacoesPlanilha is not null)
            {
                foreach (var linha in itens)
                {
                    linha.SituacaoPlanilha = situacoesPlanilha.TryGetValue(linha.Modelo.TipoId, out var situacao) ? situacao : null;
                    linha.UltimoEnvioPlanilha = enviosPlanilha.TryGetValue(linha.Id, out var envio) ? envio : null;
                }
            }

            Itens = itens;
            AtualizarCronometroNasLinhas();
            ItensView = CriarVisao(itens);
            AtualizarQuadro();
            AtualizarResumo();
            OnPropertyChanged(nameof(TextoEstadoVazio));

            if (idSelecionado is int id && itens.FirstOrDefault(i => i.Id == id) is { } item)
            {
                Selecionada = item;
                if (ModoQuadro)
                {
                    SelecionarNoQuadro(item, alternar: false);
                }

                if (selecionarId is not null)
                {
                    RolarParaItem?.Invoke(item);
                }
            }
        }
        catch (Exception ex)
        {
            Log.Erro("Falha ao carregar atividades.", ex);
            _notificacao.Erro($"Não foi possível carregar as atividades: {ex.Message}");
        }
        finally
        {
            if (versao == _versaoCarga)
            {
                Carregando = false;
            }
        }
    }

    // ---------------- Painel de criar/editar ----------------

    [RelayCommand]
    private async Task NovaAtividade()
    {
        if (!await PodeDescartarEdicaoAsync())
        {
            return;
        }

        AbrirPainel(_servico.CriarNova());
    }

    [RelayCommand]
    private async Task Editar(AtividadeItemViewModel? item)
    {
        item ??= Selecionada;
        if (item is null || !await PodeDescartarEdicaoAsync())
        {
            return;
        }

        var atual = _atividades.Obter(item.Id);
        if (atual is null)
        {
            _notificacao.Aviso("Esta atividade não existe mais.");
            await RecarregarAsync();
            return;
        }

        AbrirPainel(atual);
    }

    [RelayCommand(CanExecute = nameof(PainelAberto))]
    private Task Salvar() => SalvarFormularioAsync(criarOutra: false);

    [RelayCommand(CanExecute = nameof(PainelAberto))]
    private Task SalvarECriarOutra() => SalvarFormularioAsync(criarOutra: true);

    [RelayCommand(CanExecute = nameof(PainelAberto))]
    private async Task CancelarEdicao()
    {
        if (await PodeDescartarEdicaoAsync())
        {
            Formulario = null;
        }
    }

    [RelayCommand(CanExecute = nameof(PainelAberto))]
    private void CopiarMinutos()
    {
        if (Formulario is null)
        {
            return;
        }

        if (CopiarParaAreaDeTransferencia(Formulario.MinutosTexto))
        {
            _notificacao.Sucesso($"{Formulario.MinutosTexto} minutos copiados.", "Copiado");
        }
    }

    // ---------------- Copiar da grade ----------------

    /// <summary>Botão 📋 da célula Descrição: copia a da linha ou, se ela estiver na seleção, as de todas as selecionadas.</summary>
    [RelayCommand]
    private void CopiarDescricaoDaLinha(AtividadeItemViewModel? item) =>
        CopiarDaGrade(
            item,
            i => i.Descricao.Trim(),
            itens => itens.Count == 1 ? "Descrição copiada." : $"{itens.Count} descrições copiadas.");

    /// <summary>Botão 📋 da célula Minutos: mesmo valor exibido na coluna (arredondado, com o tempo ao vivo do cronômetro).</summary>
    [RelayCommand]
    private void CopiarMinutosDaLinha(AtividadeItemViewModel? item) =>
        CopiarDaGrade(
            item,
            i => i.Minutos.ToString(CultureInfo.InvariantCulture),
            itens => itens.Count == 1 ? $"{itens[0].Minutos} minutos copiados." : $"{itens.Count} minutagens copiadas.");

    private void CopiarDaGrade(
        AtividadeItemViewModel? clicado,
        Func<AtividadeItemViewModel, string> valor,
        Func<IReadOnlyList<AtividadeItemViewModel>, string> mensagem)
    {
        clicado ??= Selecionada; // menu de contexto: a linha clicada com o botão direito já fica selecionada
        if (clicado is null)
        {
            return;
        }

        var selecionadas = ObterSelecionadas?.Invoke() ?? Array.Empty<AtividadeItemViewModel>();
        var itens = CopiaListagem.ItensParaCopiar(clicado, selecionadas, ItensView.Cast<AtividadeItemViewModel>());

        if (CopiarParaAreaDeTransferencia(CopiaListagem.Montar(itens.Select(valor))))
        {
            _notificacao.Sucesso(mensagem(itens), "Copiado");
        }
    }

    /// <summary>Copia o texto; se outro programa estiver segurando a área de transferência, tenta mais uma vez.</summary>
    private bool CopiarParaAreaDeTransferencia(string texto)
    {
        for (var tentativa = 1; ; tentativa++)
        {
            try
            {
                Clipboard.SetText(texto);
                return true;
            }
            catch (System.Runtime.InteropServices.COMException) when (tentativa < 2)
            {
                Thread.Sleep(100);
            }
            catch (Exception ex)
            {
                Log.Aviso($"Falha ao copiar para a área de transferência: {ex.Message}");
                _notificacao.Erro("Não foi possível copiar: a área de transferência está em uso por outro programa. Tente de novo.");
                return false;
            }
        }
    }

    [RelayCommand]
    private void SolicitarFocoBusca() => FocarBusca?.Invoke();

    private void AbrirPainel(Atividade atividade, bool focarTempo = false)
    {
        Formulario = new AtividadeFormViewModel(
            atividade,
            _tipos.Listar(),
            _projetos.Listar(),
            _ciclos.Listar(),
            _atividades.ListarDescricoesRecentes())
        {
            FocarTempoAoAbrir = focarTempo,
        };
    }

    private async Task SalvarFormularioAsync(bool criarOutra)
    {
        var formulario = Formulario;
        if (formulario is null || !formulario.Validar())
        {
            return;
        }

        try
        {
            var atividade = formulario.CriarAtividade();

            // Registrar conclui (tarefa 39): com o cronômetro nesta atividade, pausa e soma antes de salvar,
            // levando junto os segundos que o cronômetro acabou de somar no banco.
            if (atividade.Registrado && atividade.Id != 0 && _cronometro.AtividadeId == atividade.Id
                && _atividades.Obter(atividade.Id) is { Registrado: false } antes)
            {
                await _fluxoCronometro.PausarAsync();
                if (_cronometro.AtividadeId == atividade.Id)
                {
                    return; // o usuário cancelou a pausa
                }

                var depois = _atividades.Obter(atividade.Id)?.DuracaoSegundos ?? antes.DuracaoSegundos;
                atividade.DuracaoSegundos += Math.Max(0, depois - antes.DuracaoSegundos);
            }

            var salva = _servico.Salvar(atividade);
            NotificarAlteracao();
            _notificacao.Sucesso(formulario.EhNova ? "Atividade criada." : "Atividade salva.");

            if (criarOutra)
            {
                AbrirPainel(_servico.CriarNova());
            }
            else
            {
                Formulario = null;
            }

            await RecarregarAsync(salva.Id);
        }
        catch (InvalidOperationException ex)
        {
            formulario.Erro = ex.Message; // regra de negócio violada: mostra no painel
        }
        catch (Exception ex)
        {
            Log.Erro("Falha ao salvar atividade.", ex);
            _notificacao.Erro($"Não foi possível salvar: {ex.Message}");
        }
    }

    private async Task<bool> PodeDescartarEdicaoAsync()
    {
        if (Formulario is not { Alterado: true })
        {
            return true;
        }

        return await _dialogos.ConfirmarAsync(
            "Descartar alterações?",
            "A atividade em edição tem alterações que não foram salvas.",
            "Descartar",
            perigoso: true);
    }

    // ---------------- Cronômetro ----------------

    /// <summary>Botão ▶/⏸ da linha.</summary>
    [RelayCommand]
    private async Task AlternarCronometro(AtividadeItemViewModel? item)
    {
        item ??= Selecao().FirstOrDefault();
        if (item is null)
        {
            return;
        }

        try
        {
            await _fluxoCronometro.AlternarAsync(item.Modelo);
        }
        catch (Exception ex)
        {
            Log.Erro("Falha no cronômetro.", ex);
            _notificacao.Erro(ex.Message);
        }
    }

    /// <summary>Painel: salva a atividade e liga o cronômetro nela.</summary>
    [RelayCommand(CanExecute = nameof(PainelAberto))]
    private async Task CronometrarFormulario()
    {
        var formulario = Formulario;
        if (formulario is null || !formulario.Validar())
        {
            return;
        }

        try
        {
            var salva = _servico.Salvar(formulario.CriarAtividade());
            NotificarAlteracao();
            Formulario = null;

            if (_cronometro.AtividadeId != salva.Id)
            {
                await _fluxoCronometro.AlternarAsync(salva);
            }

            await RecarregarAsync(salva.Id);
        }
        catch (InvalidOperationException ex)
        {
            formulario.Erro = ex.Message;
        }
        catch (Exception ex)
        {
            Log.Erro("Falha ao salvar e cronometrar.", ex);
            _notificacao.Erro($"Não foi possível salvar: {ex.Message}");
        }
    }

    /// <summary>Seleciona e mostra a atividade, se ela estiver na listagem atual.</summary>
    public void SelecionarPorId(int id)
    {
        if (Itens.FirstOrDefault(i => i.Id == id) is { } item)
        {
            Selecionada = item;
            RolarParaItem?.Invoke(item);
        }
        else
        {
            _notificacao.Info("A atividade cronometrada não está na listagem com os filtros atuais.");
        }
    }

    private void AtualizarCronometroNasLinhas()
    {
        var id = _cronometro.AtividadeId;
        var segundos = _cronometro.SegundosDecorridos;
        foreach (var item in Itens)
        {
            var ativo = item.Id == id;
            item.CronometroAtivo = ativo;
            item.DefinirTempoAoVivo(ativo ? segundos : 0);
        }
    }

    // ---------------- Excluir / desfazer ----------------

    [RelayCommand(CanExecute = nameof(TemSelecao))]
    private void Excluir()
    {
        var selecao = Selecao();
        if (selecao.Count == 0)
        {
            return;
        }

        try
        {
            if (_cronometro.AtividadeId is int cronometrada && selecao.Any(i => i.Id == cronometrada))
            {
                _cronometro.Pausar(somarTempo: true);
            }

            // Guarda uma cópia completa (lida do banco) para poder desfazer.
            var copias = selecao
                .Select(i => (Atividade?)_atividades.Obter(i.Id))
                .Where(a => a is not null)
                .Select(a => a!)
                .ToList();
            _atividades.Excluir(copias.Select(a => a.Id));
            _ultimaExclusao = copias;

            if (Formulario is { EhNova: false } && copias.Any(c => c.Id == Formulario.CriarAtividade().Id))
            {
                Formulario = null; // a atividade em edição foi excluída
            }

            var texto = copias.Count == 1 ? "1 atividade excluída." : $"{copias.Count} atividades excluídas.";
            _notificacao.ComAcao(texto, "Desfazer", () => _ = DesfazerExclusaoAsync());
            NotificarAlteracao();
            _ = RecarregarAsync();
        }
        catch (Exception ex)
        {
            Log.Erro("Falha ao excluir atividades.", ex);
            _notificacao.Erro($"Não foi possível excluir: {ex.Message}");
        }
    }

    /// <summary>Desfaz a última exclusão (Ctrl+Z ou botão da notificação).</summary>
    [RelayCommand]
    private async Task DesfazerExclusaoAsync()
    {
        var copias = _ultimaExclusao;
        if (copias is null || copias.Count == 0)
        {
            return;
        }

        _ultimaExclusao = null;
        try
        {
            foreach (var atividade in copias)
            {
                _atividades.Restaurar(atividade);
            }

            _notificacao.Sucesso(copias.Count == 1 ? "Atividade restaurada." : $"{copias.Count} atividades restauradas.");
            NotificarAlteracao();
            await RecarregarAsync(copias[0].Id);
        }
        catch (Exception ex)
        {
            Log.Erro("Falha ao desfazer exclusão.", ex);
            _notificacao.Erro($"Não foi possível restaurar: {ex.Message}");
        }
    }

    // ---------------- Repetir hoje ----------------

    [RelayCommand(CanExecute = nameof(TemSelecao))]
    private async Task RepetirHoje()
    {
        var selecao = Selecao();
        if (selecao.Count == 0)
        {
            return;
        }

        if (selecao.Count == 1)
        {
            if (!await PodeDescartarEdicaoAsync()
                || await _dialogos.PerguntarCopiarSubtarefasAsync([selecao[0].Modelo]) is not bool comSubtarefas)
            {
                return;
            }

            var copia = _servico.CriarCopiaParaHoje(selecao[0].Modelo, out var aviso, comSubtarefas);
            AbrirPainel(copia, focarTempo: aviso is null);
            if (aviso is not null)
            {
                _notificacao.Aviso(aviso);
            }

            return;
        }

        // Várias: cria todas direto, com tempo zerado. Cada nova entra no topo do dia, então cria de baixo para
        // cima (na ordem exibida) para as cópias manterem a mesma ordem relativa das originais.
        if (await _dialogos.PerguntarCopiarSubtarefasAsync(selecao.Select(i => i.Modelo)) is not bool comSubtarefasTodas)
        {
            return;
        }

        var criadas = new List<Atividade>();
        var ignoradas = 0;
        foreach (var item in selecao.OrderByDescending(i => Itens.IndexOf(i)))
        {
            var copia = _servico.CriarCopiaParaHoje(item.Modelo, out var aviso, comSubtarefasTodas);
            if (aviso is not null || _servico.Validar(copia) is not null)
            {
                ignoradas++;
                continue;
            }

            criadas.Add(_servico.Salvar(copia));
        }

        if (criadas.Count > 0)
        {
            var texto = criadas.Count == 1 ? "1 atividade criada para hoje." : $"{criadas.Count} atividades criadas para hoje.";
            if (ignoradas > 0)
            {
                texto += $" {ignoradas} ignorada(s): tipo ou projeto desativado.";
            }

            _notificacao.ComAcao(texto, "Desfazer", () =>
            {
                _atividades.Excluir(criadas.Select(c => c.Id));
                NotificarAlteracao();
                _ = RecarregarAsync();
            });
            NotificarAlteracao();
            await RecarregarAsync(criadas[^1].Id);
        }
        else
        {
            _notificacao.Aviso("Nenhuma atividade foi criada: os tipos ou projetos estão desativados.");
        }
    }

    // ---------------- Subtarefas (tarefa 44) ----------------

    /// <summary>Subtarefa marcada/desmarcada direto na listagem ou no quadro: grava na hora.</summary>
    [RelayCommand]
    private void SalvarSubtarefas(AtividadeItemViewModel? item)
    {
        if (item is null)
        {
            return;
        }

        _atividades.DefinirSubtarefas(item.Id, item.Subtarefas);
        item.AtualizarSubtarefas();
    }

    /// <summary>Anotações digitadas na linha expandida: grava a cada alteração (sem abrir a edição).</summary>
    public void SalvarAnotacoes(AtividadeItemViewModel item)
    {
        var texto = string.IsNullOrWhiteSpace(item.AnotacoesEditadas) ? null : item.AnotacoesEditadas;
        if (texto == item.Modelo.Observacoes)
        {
            return;
        }

        _atividades.DefinirObservacoes(item.Id, texto);
        item.Modelo.Observacoes = texto;
        item.AtualizarAnotacoes();
    }

    /// <summary>Espaço na grade: expande/recolhe a linha (subtarefas e anotações).</summary>
    public void AlternarExpansaoSelecionada()
    {
        if (Selecionada is { } item)
        {
            item.Expandida = !item.Expandida;
        }
    }

    // ---------------- Registro na planilha (tarefa 37) ----------------

    /// <summary>
    /// Botão da linha: envia a atividade para a planilha do seu tipo. Pergunta antes se o cronômetro estiver nela
    /// (pausa e soma), se o tempo estiver zerado ou se ela já foi enviada. Uma por vez.
    /// </summary>
    [RelayCommand]
    private async Task RegistrarNaPlanilha(AtividadeItemViewModel? item)
    {
        item ??= Selecionada;
        if (item is null || item.EnviandoPlanilha)
        {
            return;
        }

        if (item.SituacaoPlanilha is not { PodeEnviar: true } situacao)
        {
            _notificacao.Aviso(item.SituacaoPlanilha?.Dica ?? "O registro em planilhas está desligado. " + RegistroPlanilhaService.DicaConfigurar);
            return;
        }

        try
        {
            if (_cronometro.AtividadeId == item.Id)
            {
                var pausar = await _dialogos.ConfirmarAsync(
                    "Cronômetro ligado",
                    "O cronômetro está ligado nesta atividade. Pausar (somando o tempo) e registrar na planilha?",
                    "Pausar e registrar");
                if (!pausar)
                {
                    return;
                }

                await _fluxoCronometro.PausarAsync();
                if (_cronometro.AtividadeId == item.Id)
                {
                    return; // o usuário cancelou a pausa
                }
            }

            var atual = _atividades.Obter(item.Id);
            if (atual is null)
            {
                _notificacao.Aviso("Esta atividade não existe mais.");
                await RecarregarAsync();
                return;
            }

            if (atual.Data is null)
            {
                // A coluna de referência da planilha costuma ser a {Data}: sem ela, a próxima linha vazia sairia errada.
                _notificacao.Aviso("Esta atividade está sem data. Escolha o dia antes de registrar na planilha.");
                return;
            }

            if (atual.DuracaoSegundos == 0 && !await _dialogos.ConfirmarAsync(
                    "Tempo zerado",
                    "Esta atividade está com o tempo zerado. Registrar na planilha mesmo assim?",
                    "Registrar"))
            {
                return;
            }

            if (item.UltimoEnvioPlanilha is { } envio && !await _dialogos.ConfirmarAsync(
                    "Já registrada",
                    $"Esta atividade já foi enviada para \"{envio.DestinoNome}\" em {envio.EnviadoEm:dd/MM 'às' HH:mm}" +
                    (envio.Linha is int linha ? $" (linha {linha})" : string.Empty) +
                    ". Enviar de novo vai criar outra linha na planilha.",
                    "Enviar de novo"))
            {
                return;
            }

            item.EnviandoPlanilha = true;
            ResultadoRegistroPlanilha resultado;
            try
            {
                resultado = await _registroPlanilha.RegistrarAsync(item.Id);
            }
            finally
            {
                item.EnviandoPlanilha = false;
            }

            if (resultado.Sucesso)
            {
                _notificacao.Sucesso(
                    resultado.MarcouRegistrada ? $"{resultado.Mensagem} Marcada como registrada." : resultado.Mensagem,
                    "Planilha");
                NotificarAlteracao();
                await RecarregarAsync(item.Id);
            }
            else
            {
                _notificacao.Erro(resultado.Mensagem, $"Planilha \"{situacao.Destino?.Nome}\"");
            }
        }
        catch (Exception ex)
        {
            Log.Erro("Falha ao registrar na planilha.", ex);
            _notificacao.Erro($"Não foi possível registrar na planilha: {ex.Message}");
        }
    }

    // ---------------- Status ----------------

    /// <summary>Ctrl+Enter: marca como Concluída; se o cronômetro estiver nela, pausa e soma o tempo antes.</summary>
    [RelayCommand(CanExecute = nameof(TemSelecao))]
    private Task Concluir() => ConcluirAsync(Selecao());

    /// <summary>
    /// Seletor de status da linha (cartão 39): aplica na linha clicada ou, se ela fizer parte de uma seleção com várias,
    /// em todas as selecionadas. Concluída segue o "Concluir" (pausa e soma o cronômetro).
    /// </summary>
    [RelayCommand]
    private Task EscolherStatus(EscolhaStatus? escolha)
    {
        if (escolha?.Item is not AtividadeItemViewModel clicado)
        {
            return Task.CompletedTask;
        }

        var selecionadas = ObterSelecionadas?.Invoke() ?? Array.Empty<AtividadeItemViewModel>();
        var itens = CopiaListagem.ItensParaCopiar(clicado, selecionadas, ItensView.Cast<AtividadeItemViewModel>())
            .Where(i => i.Status != escolha.Status)
            .ToList();

        return escolha.Status == StatusAtividade.Concluida
            ? ConcluirAsync(itens)
            : DefinirStatusAsync(itens, escolha.Status);
    }

    private async Task ConcluirAsync(IReadOnlyList<AtividadeItemViewModel> selecao)
    {
        if (selecao.Count == 0)
        {
            return;
        }

        try
        {
            if (_cronometro.AtividadeId is int cronometrada && selecao.Any(i => i.Id == cronometrada))
            {
                await _fluxoCronometro.PausarAsync();
                if (_cronometro.AtividadeId == cronometrada)
                {
                    return; // o usuário cancelou a pausa
                }
            }

            await DefinirStatusAsync(selecao, StatusAtividade.Concluida);
        }
        catch (Exception ex)
        {
            Log.Erro("Falha ao concluir atividade.", ex);
            _notificacao.Erro($"Não foi possível concluir: {ex.Message}");
        }
    }

    [RelayCommand(CanExecute = nameof(TemSelecao))]
    private Task MarcarAFazer() => DefinirStatusAsync(Selecao(), StatusAtividade.AFazer);

    [RelayCommand(CanExecute = nameof(TemSelecao))]
    private Task MarcarExecutando() => DefinirStatusAsync(Selecao(), StatusAtividade.Executando);

    private async Task DefinirStatusAsync(IReadOnlyList<AtividadeItemViewModel> itens, StatusAtividade status)
    {
        if (itens.Count == 0)
        {
            return;
        }

        try
        {
            _atividades.DefinirStatus(itens.Select(i => i.Id), status);
            NotificarAlteracao();
            if (itens.Count > 1)
            {
                _notificacao.Sucesso($"{itens.Count} atividades marcadas como \"{status.Nome()}\".");
            }

            await RecarregarAsync(Selecionada?.Id ?? itens[0].Id);
        }
        catch (Exception ex)
        {
            Log.Erro("Falha ao alterar status.", ex);
            _notificacao.Erro($"Não foi possível alterar o status: {ex.Message}");
        }
    }

    // ---------------- Ordem manual (prioridade) ----------------

    /// <summary>Alt+↑: sobe a atividade uma posição dentro do dia.</summary>
    [RelayCommand(CanExecute = nameof(TemSelecao))]
    private Task MoverParaCima() => MoverAsync(-1);

    /// <summary>Alt+↓: desce a atividade uma posição dentro do dia.</summary>
    [RelayCommand(CanExecute = nameof(TemSelecao))]
    private Task MoverParaBaixo() => MoverAsync(+1);

    /// <summary>
    /// Troca a atividade selecionada de lugar com a vizinha visível do mesmo dia e grava a nova ordem.
    /// Retorna verdadeiro se a ordem mudou.
    /// </summary>
    public async Task<bool> MoverAsync(int direcao)
    {
        var item = Selecionada ?? Selecao().FirstOrDefault();
        if (item is null)
        {
            return false;
        }

        // Itens está sempre na ordem manual (a ordenação por coluna é só da visão).
        var indice = Itens.IndexOf(item);
        var vizinhoIndice = indice + Math.Sign(direcao);
        if (indice < 0 || vizinhoIndice < 0 || vizinhoIndice >= Itens.Count || Itens[vizinhoIndice].Data != item.Data)
        {
            return false; // já é a primeira/última do dia
        }

        try
        {
            var ordemDoDia = _atividades.ListarIdsDoDia(item.Data);
            var nova = OrdemManual.Mover(ordemDoDia, item.Id, Itens[vizinhoIndice].Id, depois: direcao > 0);
            if (nova is null)
            {
                return false;
            }

            _atividades.Reordenar(nova);
            NotificarAlteracao();
            await RecarregarAsync(item.Id);
            return true;
        }
        catch (Exception ex)
        {
            Log.Erro("Falha ao reordenar atividades.", ex);
            _notificacao.Erro($"Não foi possível mudar a ordem: {ex.Message}");
            return false;
        }
    }

    // ---------------- Total da atividade ----------------

    /// <summary>Soma todas as atividades "iguais" à selecionada (mesmo card, ou mesma descrição e projeto).</summary>
    [RelayCommand(CanExecute = nameof(TemSelecao))]
    private async Task VerTotalAtividade()
    {
        var item = Selecao().FirstOrDefault();
        if (item is null)
        {
            return;
        }

        var chave = _agrupamento.ObterChave(item.Modelo);
        var codigo = _agrupamento.ExtrairCodigo(item.Descricao);

        // Busca ampla pelo texto e confirma pela chave de agrupamento.
        var todas = _atividades.Listar(new FiltroAtividades { Texto = codigo ?? item.Descricao.Trim() })
            .Where(a => _agrupamento.ObterChave(a) == chave)
            .ToList();
        var nestaLista = Itens.Where(i => _agrupamento.ObterChave(i.Modelo) == chave).ToList();

        static string Linha(string titulo, int quantidade, int segundos) =>
            $"{titulo}: {quantidade} lançamento(s) · {Tempo.FormatarHHMMSS(segundos)} ({Tempo.MinutosArredondados(segundos):N0} min)";

        var mensagem = new System.Text.StringBuilder()
            .AppendLine(Linha("Nesta listagem", nestaLista.Count, nestaLista.Sum(i => i.DuracaoSegundos)))
            .AppendLine(Linha("Em todos os ciclos", todas.Count, todas.Sum(a => a.DuracaoSegundos)));

        if (todas.Any(a => a.Data is not null)) // Min/Max ignoram as sem data
        {
            mensagem.Append($"Primeiro lançamento: {todas.Min(a => a.Data):dd/MM/yyyy} · último: {todas.Max(a => a.Data):dd/MM/yyyy}");
        }

        await _dialogos.AlertarAsync(codigo ?? item.Descricao, mensagem.ToString().TrimEnd());
    }

    // ---------------- Registro ----------------

    /// <summary>Checkbox "Registrado" da grade: salva na hora (cliques em outras linhas não esperam este terminar).</summary>
    [RelayCommand(AllowConcurrentExecutions = true)]
    private Task AlternarRegistrado(AtividadeItemViewModel? item)
    {
        if (item is null)
        {
            return Task.CompletedTask;
        }

        // O CheckBox já inverteu o valor exibido; grava o novo estado.
        return DefinirRegistroAsync([item], item.Registrado);
    }

    [RelayCommand(CanExecute = nameof(TemSelecao))]
    private Task MarcarRegistradas() => DefinirRegistroAsync(Selecao(), true);

    [RelayCommand(CanExecute = nameof(TemSelecao))]
    private Task DesmarcarRegistradas() => DefinirRegistroAsync(Selecao(), false);

    /// <summary>Ctrl+R: se alguma selecionada estiver pendente, marca todas; senão, desmarca todas.</summary>
    [RelayCommand(CanExecute = nameof(TemSelecao))]
    private Task AlternarRegistroSelecionadas()
    {
        var selecao = Selecao();
        return DefinirRegistroAsync(selecao, selecao.Any(i => !i.Registrado));
    }

    /// <summary>
    /// Marca/desmarca como registradas. Marcar também conclui as que ainda não estavam registradas (cartão 39);
    /// se o cronômetro estiver numa delas, pausa e soma o tempo antes (como o "Concluir").
    /// </summary>
    private async Task DefinirRegistroAsync(IReadOnlyList<AtividadeItemViewModel> itens, bool registrado)
    {
        if (itens.Count == 0)
        {
            return;
        }

        try
        {
            var concluiAlguma = registrado && itens.Any(i => !i.Modelo.Registrado && i.Status != StatusAtividade.Concluida);

            if (registrado && _cronometro.AtividadeId is int cronometrada
                && itens.Any(i => i.Id == cronometrada && !i.Modelo.Registrado))
            {
                await _fluxoCronometro.PausarAsync();
                if (_cronometro.AtividadeId == cronometrada)
                {
                    // O usuário cancelou a pausa: nada é marcado (desfaz o clique do checkbox).
                    foreach (var item in itens)
                    {
                        item.Registrado = item.Modelo.Registrado;
                    }

                    return;
                }
            }

            _atividades.DefinirRegistrado(itens.Select(i => i.Id), registrado);
            foreach (var item in itens)
            {
                item.Registrado = registrado;
                item.Modelo.Registrado = registrado;
            }

            AtualizarResumo();
            NotificarAlteracao();

            if (itens.Count > 1)
            {
                _notificacao.Sucesso(registrado
                    ? $"{itens.Count} atividades marcadas como registradas."
                    : $"{itens.Count} atividades desmarcadas.");
            }

            // Atualiza a lista se o status mudou (registrar conclui) ou se ela estiver filtrada por registro.
            if (concluiAlguma || Filtros.Registrado.Valor != FiltroRegistrado.Todos)
            {
                await RecarregarAsync();
            }
        }
        catch (Exception ex)
        {
            Log.Erro("Falha ao alterar registro.", ex);
            _notificacao.Erro($"Não foi possível salvar: {ex.Message}");
            _ = RecarregarAsync();
        }
    }

    private IReadOnlyList<AtividadeItemViewModel> Selecao()
    {
        var lista = ObterSelecionadas?.Invoke();
        if (lista is { Count: > 0 })
        {
            return lista;
        }

        return Selecionada is null
            ? Array.Empty<AtividadeItemViewModel>()
            : new[] { Selecionada };
    }

    private void NotificarAlteracao() => _mensageiro.Send(new AtividadesAlteradasMensagem());

    // ---------------- Totais ----------------

    private void AtualizarResumo()
    {
        var total = Itens.Sum(i => i.DuracaoSegundos);
        var pendente = Itens.Where(i => !i.Registrado).Sum(i => i.DuracaoSegundos);

        ResumoQuantidade = Itens.Count == 1 ? "1 atividade" : $"{Itens.Count} atividades";
        ResumoTotal = $"Total {Tempo.FormatarHHMMSS(total)} ({Tempo.MinutosArredondados(total):N0} min)";
        ResumoPendente = $"Não registrado {Tempo.FormatarHHMMSS(pendente)}";
        TemPendentes = pendente > 0;
        TemPrevisto = Itens.Any(i => i.TemPrevisto);
    }

    private static ICollectionView CriarVisao(List<AtividadeItemViewModel> itens)
    {
        // A lista já vem ordenada do banco (data mais recente primeiro e, no dia, a ordem manual); agrupa por dia.
        var visao = new ListCollectionView(itens);
        visao.GroupDescriptions.Add(new PropertyGroupDescription(nameof(AtividadeItemViewModel.Data)));
        return visao;
    }
}
