using System.Collections.ObjectModel;
using Gerenciador_de_Atividades.Data.Repositorios;
using Gerenciador_de_Atividades.Helpers;
using Gerenciador_de_Atividades.Models;
using Gerenciador_de_Atividades.Services;
using Gerenciador_de_Atividades.Services.Planilha;

namespace Gerenciador_de_Atividades.ViewModels.Pages;

/// <summary>Destino na lista das Configurações: nome, tipos atendidos e se está pronto.</summary>
public sealed record DestinoResumoViewModel(DestinoPlanilha Modelo, string Tipos, string? Problema)
{
    public string Nome => Modelo.Nome;

    public bool Pronto => Problema is null;

    public string Situacao => Problema is null ? "Pronto para registrar" : $"Incompleto: {Problema}";
}

/// <summary>
/// Seção "Registro em planilhas" das Configurações (tarefa 37): chave geral, opção de marcar como registrada e a lista
/// de destinos (uma planilha do Google por grupo de tipos), com o editor de destino aberto na própria página.
/// </summary>
public partial class RegistroPlanilhaConfigViewModel : ObservableObject
{
    private readonly IConfiguracaoService _configuracoes;
    private readonly IDestinoPlanilhaRepositorio _destinos;
    private readonly ITipoRepositorio _tipos;
    private readonly IAtividadeRepositorio _atividades;
    private readonly IRegistroPlanilhaService _registro;
    private readonly IDialogoService _dialogos;
    private readonly INotificacaoService _notificacao;
    private bool _carregando;

    public RegistroPlanilhaConfigViewModel(
        IConfiguracaoService configuracoes,
        IDestinoPlanilhaRepositorio destinos,
        ITipoRepositorio tipos,
        IAtividadeRepositorio atividades,
        IRegistroPlanilhaService registro,
        IDialogoService dialogos,
        INotificacaoService notificacao)
    {
        _configuracoes = configuracoes;
        _destinos = destinos;
        _tipos = tipos;
        _atividades = atividades;
        _registro = registro;
        _dialogos = dialogos;
        _notificacao = notificacao;
    }

    public ObservableCollection<DestinoResumoViewModel> Destinos { get; } = [];

    /// <summary>Campos disponíveis nos modelos das colunas (ajuda ao lado do editor).</summary>
    public IReadOnlyList<CampoMapeamento> Campos => MapeamentoPlanilha.Campos;

    [ObservableProperty]
    private bool _ativo;

    [ObservableProperty]
    private bool _marcaRegistrada;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(EditorAberto))]
    private DestinoPlanilhaEditorViewModel? _editor;

    public bool EditorAberto => Editor is not null;

    public bool SemDestinos => Destinos.Count == 0;

    /// <summary>Recarrega as opções e a lista de destinos (ao abrir a página).</summary>
    public void Carregar()
    {
        _carregando = true;
        try
        {
            Ativo = _configuracoes.RegistroPlanilhaAtivo;
            MarcaRegistrada = _configuracoes.RegistroPlanilhaMarcaRegistrada;
        }
        finally
        {
            _carregando = false;
        }

        CarregarDestinos();
    }

    partial void OnAtivoChanged(bool value)
    {
        if (!_carregando)
        {
            _configuracoes.RegistroPlanilhaAtivo = value;
            _notificacao.Info(value
                ? "Registro em planilhas ligado. O botão aparece na listagem para os tipos com planilha configurada."
                : "Registro em planilhas desligado.");
        }
    }

    partial void OnMarcaRegistradaChanged(bool value)
    {
        if (!_carregando)
        {
            _configuracoes.RegistroPlanilhaMarcaRegistrada = value;
        }
    }

    [RelayCommand]
    private void NovoDestino()
    {
        var destino = new DestinoPlanilha
        {
            Nome = Destinos.Count == 0 ? "Lançamento de horas" : string.Empty,
            Mapeamento = MapeamentoPlanilha.Exemplo,
        };
        AbrirEditor(destino, TokenPlanilha.Gerar());
    }

    [RelayCommand]
    private void EditarDestino(DestinoResumoViewModel? resumo)
    {
        if (resumo is null || _destinos.Obter(resumo.Modelo.Id) is not { } destino)
        {
            return;
        }

        var token = TokenPlanilha.Desproteger(destino.TokenProtegido);
        AbrirEditor(destino, token ?? TokenPlanilha.Gerar(), tokenRecriado: token is null);
    }

    [RelayCommand]
    private async Task ExcluirDestino(DestinoResumoViewModel? resumo)
    {
        if (resumo is null)
        {
            return;
        }

        var confirmar = await _dialogos.ConfirmarAsync(
            "Excluir planilha?",
            $"\"{resumo.Nome}\" deixa de receber registros e os tipos ligados a ela ({resumo.Tipos}) ficam sem planilha. " +
            "As linhas já enviadas continuam na planilha.",
            "Excluir",
            perigoso: true);
        if (!confirmar)
        {
            return;
        }

        try
        {
            _destinos.Excluir(resumo.Modelo.Id);
            if (Editor?.Id == resumo.Modelo.Id)
            {
                Editor = null;
            }

            CarregarDestinos();
            _notificacao.Sucesso($"Planilha \"{resumo.Nome}\" excluída.");
        }
        catch (Exception ex)
        {
            Log.Erro("Falha ao excluir destino de planilha.", ex);
            _notificacao.Erro($"Não foi possível excluir: {ex.Message}");
        }
    }

    [RelayCommand]
    private void SalvarDestino()
    {
        var editor = Editor;
        if (editor is null || !editor.Validar())
        {
            return;
        }

        var nome = editor.Nome.Trim();
        if (Destinos.Any(d => d.Modelo.Id != editor.Id && string.Equals(d.Nome, nome, StringComparison.OrdinalIgnoreCase)))
        {
            editor.Erro = $"Já existe uma planilha chamada \"{nome}\".";
            return;
        }

        try
        {
            var destino = editor.CriarDestino();
            if (destino.Id == 0)
            {
                _destinos.Inserir(destino);
            }
            else
            {
                _destinos.Atualizar(destino);
            }

            Editor = null;
            CarregarDestinos();
            _notificacao.Sucesso(editor.TokenAlterado
                ? $"Planilha \"{destino.Nome}\" salva. O token mudou: use \"Copiar script\" e cole o script de novo na planilha."
                : $"Planilha \"{destino.Nome}\" salva.");
        }
        catch (Exception ex)
        {
            Log.Erro("Falha ao salvar destino de planilha.", ex);
            editor.Erro = $"Não foi possível salvar: {ex.Message}";
        }
    }

    [RelayCommand]
    private async Task CancelarEdicao()
    {
        if (Editor is { Alterado: true } && !await _dialogos.ConfirmarAsync(
                "Descartar alterações?",
                "A planilha em edição tem alterações que não foram salvas.",
                "Descartar",
                perigoso: true))
        {
            return;
        }

        Editor = null;
    }

    private void AbrirEditor(DestinoPlanilha destino, string token, bool tokenRecriado = false)
    {
        var tipos = _tipos.Listar();
        var outros = _destinos.Listar().Where(d => d.Id != destino.Id).ToList();

        Editor = new DestinoPlanilhaEditorViewModel(destino, token, tipos, outros, _registro, Amostra, _notificacao, tokenRecriado);
        if (tokenRecriado)
        {
            _notificacao.Aviso("O token salvo não pôde ser lido neste computador. Um novo foi gerado: salve e cole o script de novo na planilha.");
        }
    }

    /// <summary>Atividade mais recente de um dos tipos marcados, para a prévia (nulo = usa um exemplo).</summary>
    private AtividadeDetalhe? Amostra(IReadOnlyCollection<int> tipoIds) =>
        tipoIds.Count == 0
            ? null
            : _atividades.Listar(new FiltroAtividades { TipoIds = tipoIds }).FirstOrDefault(a => a.Data is not null); // as sem data vêm primeiro

    private void CarregarDestinos()
    {
        var nomesTipos = _tipos.Listar().ToDictionary(t => t.Id, t => t.Nome);

        Destinos.Clear();
        foreach (var destino in _destinos.Listar())
        {
            var tipos = destino.TipoIds.Count == 0
                ? "nenhum tipo"
                : string.Join(", ", destino.TipoIds.Select(id => nomesTipos.GetValueOrDefault(id, "?")));
            var problema = destino.TipoIds.Count == 0
                ? "nenhum tipo de atividade escolhido"
                : _registro.ValidarDestino(destino, TokenPlanilha.Desproteger(destino.TokenProtegido));

            Destinos.Add(new DestinoResumoViewModel(destino, tipos, problema));
        }

        OnPropertyChanged(nameof(SemDestinos));
    }
}

/// <summary>Tipo de atividade marcável no editor de destino.</summary>
public partial class OpcaoTipoDestino(int id, string nome, string? outroDestino) : ObservableObject
{
    public int Id { get; } = id;

    public string Nome { get; } = nome;

    /// <summary>Destino que hoje atende este tipo (marcar aqui tira de lá).</summary>
    public string? OutroDestino { get; } = outroDestino;

    public string Rotulo => OutroDestino is null ? Nome : $"{Nome} (hoje em \"{OutroDestino}\")";

    [ObservableProperty]
    private bool _marcado;
}

/// <summary>Editor de um destino de planilha: nome, URL do App da Web, tipos, mapeamento (com prévia), token e teste.</summary>
public partial class DestinoPlanilhaEditorViewModel : ObservableObject
{
    private readonly DestinoPlanilha _original;
    private readonly IRegistroPlanilhaService _registro;
    private readonly Func<IReadOnlyCollection<int>, AtividadeDetalhe?> _amostra;
    private readonly INotificacaoService _notificacao;
    private readonly bool _carregando;
    private string _token;
    private string? _chaveAmostra;
    private AtividadeDetalhe? _amostraEmCache;

    public DestinoPlanilhaEditorViewModel(
        DestinoPlanilha destino,
        string token,
        IReadOnlyList<TipoAtividade> tipos,
        IReadOnlyList<DestinoPlanilha> outrosDestinos,
        IRegistroPlanilhaService registro,
        Func<IReadOnlyCollection<int>, AtividadeDetalhe?> amostra,
        INotificacaoService notificacao,
        bool tokenRecriado = false)
    {
        _carregando = true;
        _original = destino;
        _registro = registro;
        _amostra = amostra;
        _notificacao = notificacao;
        _token = token;
        TokenAlterado = tokenRecriado;

        Tipos = tipos
            .Where(t => t.Ativo || destino.TipoIds.Contains(t.Id))
            .Select(t =>
            {
                var opcao = new OpcaoTipoDestino(t.Id, t.Nome, outrosDestinos.FirstOrDefault(d => d.TipoIds.Contains(t.Id))?.Nome)
                {
                    Marcado = destino.TipoIds.Contains(t.Id),
                };
                opcao.PropertyChanged += (_, _) => AoMudarTipos();
                return opcao;
            })
            .ToList();

        Nome = destino.Nome;
        UrlWebApp = destino.UrlWebApp;
        Mapeamento = destino.Mapeamento;

        _carregando = false;
        Atualizar();
    }

    public int Id => _original.Id;

    public bool EhNovo => _original.Id == 0;

    public string Titulo => EhNovo ? "Nova planilha" : $"Editar \"{_original.Nome}\"";

    public IReadOnlyList<OpcaoTipoDestino> Tipos { get; }

    /// <summary>Houve alteração desde que o editor foi aberto.</summary>
    public bool Alterado { get; private set; }

    /// <summary>Um novo token foi gerado (o script precisa ser colado de novo na planilha).</summary>
    public bool TokenAlterado { get; private set; }

    public string TokenResumo => TokenPlanilha.Resumo(_token);

    [ObservableProperty]
    private string _nome = string.Empty;

    [ObservableProperty]
    private string _urlWebApp = string.Empty;

    [ObservableProperty]
    private string _mapeamento = string.Empty;

    /// <summary>Problema atual da configuração (validação ao vivo), ou nulo.</summary>
    [ObservableProperty]
    private string? _erro;

    /// <summary>Prévia da linha que seria gravada.</summary>
    [ObservableProperty]
    private string _previa = string.Empty;

    [ObservableProperty]
    private string _origemPrevia = string.Empty;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(TestarCommand))]
    private bool _testando;

    partial void OnNomeChanged(string value) => AoAlterar();

    partial void OnUrlWebAppChanged(string value) => AoAlterar();

    partial void OnMapeamentoChanged(string value) => AoAlterar();

    /// <summary>Valida tudo (inclui ter ao menos um tipo). Retorna verdadeiro se pode salvar.</summary>
    public bool Validar()
    {
        Atualizar();
        if (Erro is null && !Tipos.Any(t => t.Marcado))
        {
            Erro = "Marque pelo menos um tipo de atividade que vai para esta planilha.";
        }

        return Erro is null;
    }

    public DestinoPlanilha CriarDestino() => new()
    {
        Id = _original.Id,
        Nome = Nome.Trim(),
        UrlWebApp = UrlWebApp.Trim(),
        TokenProtegido = TokenPlanilha.Proteger(_token),
        Mapeamento = Mapeamento,
        TipoIds = Tipos.Where(t => t.Marcado).Select(t => t.Id).ToList(),
        CriadoEm = _original.CriadoEm,
    };

    [RelayCommand]
    private void RestaurarExemplo() => Mapeamento = MapeamentoPlanilha.Exemplo;

    [RelayCommand]
    private void CopiarScript()
    {
        try
        {
            Clipboard.SetText(ScriptPlanilha.Gerar(_token));
            _notificacao.Sucesso(
                EhNovo || TokenAlterado
                    ? "Script copiado. Cole na planilha (Extensões → Apps Script), publique e salve esta planilha aqui no app."
                    : "Script copiado. Cole na planilha em Extensões → Apps Script e publique.",
                "Copiado");
        }
        catch (Exception ex)
        {
            Log.Aviso($"Falha ao copiar o script: {ex.Message}");
            _notificacao.Erro("Não foi possível copiar: a área de transferência está em uso por outro programa. Tente de novo.");
        }
    }

    [RelayCommand]
    private void GerarNovoToken()
    {
        _token = TokenPlanilha.Gerar();
        TokenAlterado = true;
        Alterado = true;
        OnPropertyChanged(nameof(TokenResumo));
        _notificacao.Aviso("Novo token gerado. Salve, use \"Copiar script\" e cole o script de novo na planilha (o antigo para de funcionar).");
    }

    private bool PodeTestar() => !Testando;

    /// <summary>Confere URL, token e aba sem gravar nada (só roda quando o usuário clica).</summary>
    [RelayCommand(CanExecute = nameof(PodeTestar))]
    private async Task Testar()
    {
        Atualizar();
        if (Erro is not null)
        {
            _notificacao.Aviso(Erro, "Confira a configuração");
            return;
        }

        Testando = true;
        try
        {
            var resultado = await _registro.TestarAsync(CriarDestino(), _token);
            if (resultado.Sucesso)
            {
                var aba = MapeamentoPlanilha.Interpretar(Mapeamento).Aba;
                _notificacao.Sucesso($"Conexão OK: a próxima linha livre da aba \"{aba}\" é a {resultado.Linha}.", "Teste da planilha");
            }
            else
            {
                _notificacao.Erro(resultado.Erro ?? "A planilha não respondeu como esperado.", "Teste da planilha");
            }
        }
        catch (Exception ex)
        {
            Log.Erro("Falha ao testar a planilha.", ex);
            _notificacao.Erro($"Não foi possível testar: {ex.Message}", "Teste da planilha");
        }
        finally
        {
            Testando = false;
        }
    }

    private void AoAlterar()
    {
        if (_carregando)
        {
            return;
        }

        Alterado = true;
        Atualizar();
    }

    private void AoMudarTipos()
    {
        if (_carregando)
        {
            return;
        }

        Alterado = true;
        AtualizarPrevia();
    }

    private void Atualizar()
    {
        var destino = new DestinoPlanilha { Nome = Nome, UrlWebApp = UrlWebApp, Mapeamento = Mapeamento };
        Erro = _registro.ValidarDestino(destino, _token);
        AtualizarPrevia();
    }

    private void AtualizarPrevia()
    {
        ConfiguracaoMapeamento mapeamento;
        try
        {
            mapeamento = MapeamentoPlanilha.Interpretar(Mapeamento);
        }
        catch (FormatException ex)
        {
            Previa = ex.Message;
            OrigemPrevia = string.Empty;
            return;
        }

        // A atividade da prévia só é buscada de novo quando os tipos marcados mudam (não a cada tecla no JSON).
        var marcados = Tipos.Where(t => t.Marcado).Select(t => t.Id).ToList();
        var chave = string.Join(',', marcados);
        if (chave != _chaveAmostra)
        {
            _chaveAmostra = chave;
            try
            {
                _amostraEmCache = _amostra(marcados);
            }
            catch (Exception ex)
            {
                _amostraEmCache = null;
                Log.Aviso($"Falha ao buscar atividade para a prévia: {ex.Message}");
            }
        }

        var amostra = _amostraEmCache;

        OrigemPrevia = amostra is null
            ? "Prévia com uma atividade de exemplo:"
            : $"Prévia com a atividade mais recente desses tipos ({amostra.Data:dd/MM}):";
        amostra ??= Exemplo();

        try
        {
            var celulas = _registro.MontarCelulas(mapeamento, amostra);
            var linhas = celulas.Select(c => c.Tipo switch
            {
                TipoCelula.Numero => $"{c.Coluna}:  {Convert.ToString(c.Valor, CultureInfo.GetCultureInfo("pt-BR"))}   (número)",
                TipoCelula.Data => $"{c.Coluna}:  {DateOnly.ParseExact((string)c.Valor, "yyyy-MM-dd", CultureInfo.InvariantCulture):dd/MM/yyyy}   (data)",
                TipoCelula.DataHora => $"{c.Coluna}:  {DateTime.ParseExact((string)c.Valor, "yyyy-MM-dd'T'HH:mm:ss", CultureInfo.InvariantCulture):dd/MM/yyyy HH:mm:ss}   (data e hora)",
                _ => $"{c.Coluna}:  {c.Valor}",
            });

            Previa = $"Aba \"{mapeamento.Aba}\" · próxima linha vazia pela coluna {mapeamento.ColunaReferencia}{Environment.NewLine}" +
                     string.Join(Environment.NewLine, linhas);
        }
        catch (FormatException ex)
        {
            Previa = ex.Message;
        }
    }

    private static AtividadeDetalhe Exemplo() => new()
    {
        Data = DateOnly.FromDateTime(DateTime.Today),
        TipoNome = "Implementação",
        ProjetoNome = "FalconSL",
        ProjetoSigla = "FSL",
        Descricao = "FSL-123 – Ajuste na tela de login",
        DuracaoSegundos = (4 * 3600) + (32 * 60),
        TempoPrevistoSegundos = 4 * 3600,
        CicloNome = "Sprint 43",
        Status = StatusAtividade.Concluida,
        Observacoes = "Revisado com o time",
    };
}
