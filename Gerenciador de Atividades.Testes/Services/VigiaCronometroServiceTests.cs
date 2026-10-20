using CommunityToolkit.Mvvm.Messaging;
using Gerenciador_de_Atividades.Data.Repositorios;
using Gerenciador_de_Atividades.Models;
using Gerenciador_de_Atividades.Services;
using Gerenciador_de_Atividades.Testes.Infra;
using Gerenciador_de_Atividades.ViewModels.Dialogos;
using Wpf.Ui.Controls;

namespace Gerenciador_de_Atividades.Testes.Services;

/// <summary>Hora limite do cronômetro e pausa ao encerrar o app (tarefa 42). Relógio do teste: 12/10/2026 09:30.</summary>
public class VigiaCronometroServiceTests : IDisposable
{
    private readonly BancoTemporario _bd = new();
    private readonly AtividadeRepositorio _atividades;
    private readonly CronometroService _cronometro;
    private readonly ConfiguracaoService _configuracoes;
    private readonly DialogosFalsos _dialogos = new();
    private readonly NotificacoesFalsas _notificacoes = new();
    private readonly VigiaCronometroService _vigia;
    private readonly int _a1;
    private readonly int _a2;

    public VigiaCronometroServiceTests()
    {
        _atividades = new AtividadeRepositorio(_bd.Banco, _bd.Relogio);
        _cronometro = new CronometroService(new CronometroRepositorio(_bd.Banco, _bd.Relogio), _atividades, _bd.Relogio, new WeakReferenceMessenger());
        _configuracoes = new ConfiguracaoService(new ConfiguracaoRepositorio(_bd.Banco, _bd.Relogio));
        _vigia = new VigiaCronometroService(_cronometro, _configuracoes, _dialogos, _notificacoes, _bd.Relogio);

        var ciclo = new CicloService(new CicloRepositorio(_bd.Banco, _bd.Relogio), new WeakReferenceMessenger()).IniciarNovo("Sprint 1").Id;
        var tipo = new TipoRepositorio(_bd.Banco, _bd.Relogio).Listar().First(t => !t.ExigeProjeto).Id;
        _a1 = _atividades.Inserir(new Atividade { Data = new DateOnly(2026, 10, 12), TipoId = tipo, CicloId = ciclo, Descricao = "Daily" });
        _a2 = _atividades.Inserir(new Atividade { Data = new DateOnly(2026, 10, 12), TipoId = tipo, CicloId = ciclo, Descricao = "Planning" });

        _configuracoes.HoraLimiteCronometroAtiva = true;
        _configuracoes.HoraLimiteCronometro = new TimeOnly(18, 0);
    }

    public void Dispose() => _bd.Dispose();

    private void IrPara(int hora, int minuto, int dia = 12) => _bd.Relogio.Agora = new DateTime(2026, 10, dia, hora, minuto, 0);

    private int Duracao(int id) => _atividades.Obter(id)!.DuracaoSegundos;

    [Fact]
    public async Task Desligada_NaoFazNada()
    {
        _configuracoes.HoraLimiteCronometroAtiva = false;
        _cronometro.Iniciar(_a1);
        IrPara(19, 0);

        await _vigia.VerificarHoraLimiteAsync();

        Assert.True(_cronometro.Ativo);
        Assert.Equal(0, _dialogos.Perguntas);
    }

    [Fact]
    public async Task AntesDaHora_NaoFazNada()
    {
        _cronometro.Iniciar(_a1);
        IrPara(17, 59);

        await _vigia.VerificarHoraLimiteAsync();

        Assert.True(_cronometro.Ativo);
        Assert.Equal(0, _dialogos.Perguntas);
    }

    [Fact]
    public async Task SemPerguntar_PausaSozinhoContandoAteAHoraLimite()
    {
        _configuracoes.HoraLimiteCronometroPerguntar = false;
        _cronometro.Iniciar(_a1); // 09:30
        IrPara(18, 10);

        await _vigia.VerificarHoraLimiteAsync();

        Assert.False(_cronometro.Ativo);
        Assert.Equal((int)TimeSpan.FromHours(8.5).TotalSeconds, Duracao(_a1)); // 09:30 → 18:00
        Assert.Equal(0, _dialogos.Perguntas);
        Assert.Single(_notificacoes.Mensagens);
    }

    [Fact]
    public async Task Perguntando_PausarContaAteAHoraLimiteMesmoRespondendoDepois()
    {
        _cronometro.Iniciar(_a1);
        IrPara(18, 0);
        _dialogos.Resposta = () =>
        {
            IrPara(18, 25); // o usuário demorou para responder
            return ContentDialogResult.Primary;
        };

        await _vigia.VerificarHoraLimiteAsync();

        Assert.Equal(1, _dialogos.Perguntas);
        Assert.False(_cronometro.Ativo);
        Assert.Equal((int)TimeSpan.FromHours(8.5).TotalSeconds, Duracao(_a1));
    }

    [Fact]
    public async Task Perguntando_ContinuarNaoPerguntaDeNovo()
    {
        _cronometro.Iniciar(_a1);
        IrPara(18, 0);
        _dialogos.Resposta = () => ContentDialogResult.Secondary;

        await _vigia.VerificarHoraLimiteAsync();
        IrPara(19, 0);
        await _vigia.VerificarHoraLimiteAsync();

        Assert.Equal(1, _dialogos.Perguntas);
        Assert.True(_cronometro.Ativo);
    }

    [Fact]
    public async Task OutroCronometroDepoisDeContinuar_NaoEIncomodadoNoMesmoDia()
    {
        _cronometro.Iniciar(_a1);
        IrPara(18, 0);
        _dialogos.Resposta = () => ContentDialogResult.Secondary;
        await _vigia.VerificarHoraLimiteAsync();

        IrPara(18, 30);
        _cronometro.Iniciar(_a2); // começou depois da hora limite
        IrPara(20, 0);
        await _vigia.VerificarHoraLimiteAsync();

        Assert.Equal(1, _dialogos.Perguntas);
        Assert.True(_cronometro.Ativo);
    }

    [Fact]
    public async Task UsuarioPausouEnquantoAPerguntaEstavaAberta_NaoPausaDeNovo()
    {
        _cronometro.Iniciar(_a1);
        IrPara(18, 0);
        _dialogos.Resposta = () =>
        {
            _cronometro.Pausar(); // pela barra superior, por exemplo
            _cronometro.Iniciar(_a2);
            return ContentDialogResult.Primary;
        };

        await _vigia.VerificarHoraLimiteAsync();

        Assert.True(_cronometro.Ativo);
        Assert.Equal(_a2, _cronometro.AtividadeId);
    }

    [Fact]
    public async Task MostraAJanelaAntesDePerguntar()
    {
        var mostrou = false;
        _vigia.MostrarJanela = () => mostrou = true;
        _cronometro.Iniciar(_a1);
        IrPara(18, 0);
        _dialogos.Resposta = () => ContentDialogResult.Secondary;

        await _vigia.VerificarHoraLimiteAsync();

        Assert.True(mostrou);
    }

    [Fact]
    public void Encerrar_PausaESomaAteAgora()
    {
        _configuracoes.HoraLimiteCronometroAtiva = false;
        _cronometro.Iniciar(_a1);
        IrPara(10, 0);

        _vigia.PausarAoEncerrar();

        Assert.False(_cronometro.Ativo);
        Assert.Equal(1800, Duracao(_a1));
    }

    [Fact]
    public void Encerrar_DepoisDaHoraLimiteNaoTratada_SomaSoAteEla()
    {
        _cronometro.Iniciar(_a1);
        IrPara(18, 40);

        _vigia.PausarAoEncerrar();

        Assert.Equal((int)TimeSpan.FromHours(8.5).TotalSeconds, Duracao(_a1));
    }

    [Fact]
    public async Task Encerrar_DepoisDeEscolherContinuar_SomaAteAgora()
    {
        _cronometro.Iniciar(_a1);
        IrPara(18, 0);
        _dialogos.Resposta = () => ContentDialogResult.Secondary;
        await _vigia.VerificarHoraLimiteAsync();

        IrPara(19, 30);
        _vigia.PausarAoEncerrar();

        Assert.Equal((int)TimeSpan.FromHours(10).TotalSeconds, Duracao(_a1));
    }

    [Fact]
    public void Encerrar_TempoSuspeitoSemHoraLimite_MantemParaDecidirDepois()
    {
        _configuracoes.HoraLimiteCronometroAtiva = false;
        _cronometro.Iniciar(_a1);
        IrPara(9, 0, dia: 13); // passou da meia-noite

        _vigia.PausarAoEncerrar();

        Assert.True(_cronometro.Ativo);
        Assert.Equal(0, Duracao(_a1));
    }

    [Fact]
    public void Encerrar_SemCronometro_NaoFazNada()
    {
        _vigia.PausarAoEncerrar();
        Assert.False(_cronometro.Ativo);
    }

    private sealed class DialogosFalsos : IDialogoService
    {
        public int Perguntas { get; private set; }

        public Func<ContentDialogResult> Resposta { get; set; } = () => ContentDialogResult.None;

        public Task<ContentDialogResult> EscolherAsync(string titulo, string mensagem, string opcaoPrincipal, string opcaoSecundaria)
        {
            Perguntas++;
            return Task.FromResult(Resposta());
        }

        public Task<bool> ConfirmarAsync(string titulo, string mensagem, string textoConfirmar = "Confirmar", bool perigoso = false) => throw new NotSupportedException();

        public Task AlertarAsync(string titulo, string mensagem) => throw new NotSupportedException();

        public Task<TipoAtividade?> EditarTipoAsync(TipoAtividade? tipo, IReadOnlyList<TipoAtividade> existentes, bool emUso) => throw new NotSupportedException();

        public Task<Projeto?> EditarProjetoAsync(Projeto? projeto, IReadOnlyList<Projeto> existentes, bool emUso) => throw new NotSupportedException();

        public Task MostrarAtalhosAsync() => throw new NotSupportedException();

        public Task<bool> MostrarResumoDailyAsync(ResumoDailyViewModel resumo) => throw new NotSupportedException();

        public Task<string?> PedirNomeCicloAsync(string titulo, string descricao, string nomeInicial, string textoConfirmar, Func<string, string?> validar, bool permiteCancelar = true) =>
            throw new NotSupportedException();
    }

    private sealed class NotificacoesFalsas : INotificacaoService
    {
        public List<string> Mensagens { get; } = [];

        public void Sucesso(string mensagem, string titulo = "Pronto") => Mensagens.Add(mensagem);

        public void Info(string mensagem, string titulo = "Informação") => Mensagens.Add(mensagem);

        public void Aviso(string mensagem, string titulo = "Atenção") => Mensagens.Add(mensagem);

        public void Erro(string mensagem, string titulo = "Erro") => Mensagens.Add(mensagem);

        public void ComAcao(string mensagem, string textoAcao, Action acao, string titulo = "Pronto") => Mensagens.Add(mensagem);
    }
}
