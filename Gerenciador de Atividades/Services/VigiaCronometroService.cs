using Gerenciador_de_Atividades.Helpers;
using Wpf.Ui.Controls;

namespace Gerenciador_de_Atividades.Services;

/// <summary>
/// Cuida do cronômetro "por fora" (tarefa 42): a hora limite (pergunta ou pausa sozinho) e a pausa ao encerrar o app.
/// </summary>
public interface IVigiaCronometroService
{
    /// <summary>Mostra a janela principal antes de uma pergunta (o app pode estar escondido na bandeja).</summary>
    Action? MostrarJanela { get; set; }

    /// <summary>
    /// Se a hora limite estiver ligada e o cronômetro a tiver atravessado, pergunta ou pausa (contando só até a hora
    /// limite). Trata cada cronômetro uma vez só. Chamada pelo tick do cronômetro e ao abrir o app.
    /// </summary>
    Task VerificarHoraLimiteAsync();

    /// <summary>
    /// O app está encerrando: pausa o cronômetro somando o tempo (até a hora limite, se ela foi atravessada e ainda não
    /// foi tratada). Tempo suspeito que ninguém confirmou fica gravado para decidir na próxima abertura.
    /// </summary>
    void PausarAoEncerrar();
}

public class VigiaCronometroService : IVigiaCronometroService
{
    /// <summary>O tick é de 1 s; a hora limite não precisa ser verificada com essa frequência.</summary>
    public static readonly TimeSpan IntervaloVerificacao = TimeSpan.FromSeconds(15);

    private readonly ICronometroService _cronometro;
    private readonly IConfiguracaoService _configuracoes;
    private readonly IDialogoService _dialogos;
    private readonly INotificacaoService _notificacao;
    private readonly TimeProvider _relogio;

    /// <summary>Cronômetro cuja hora limite já foi tratada (respondida ou pausada), identificado por atividade + início.</summary>
    private (int AtividadeId, DateTime Inicio)? _tratado;
    private bool _perguntando;
    private DateTime _ultimaVerificacao = DateTime.MinValue;

    public VigiaCronometroService(
        ICronometroService cronometro,
        IConfiguracaoService configuracoes,
        IDialogoService dialogos,
        INotificacaoService notificacao,
        TimeProvider relogio)
    {
        _cronometro = cronometro;
        _configuracoes = configuracoes;
        _dialogos = dialogos;
        _notificacao = notificacao;
        _relogio = relogio;
        _cronometro.Tick += AoTick;
    }

    public Action? MostrarJanela { get; set; }

    private DateTime Agora => _relogio.GetLocalNow().DateTime;

    private async void AoTick(object? sender, EventArgs e)
    {
        if ((Agora - _ultimaVerificacao).Duration() < IntervaloVerificacao)
        {
            return;
        }

        try
        {
            await VerificarHoraLimiteAsync();
        }
        catch (Exception ex)
        {
            Log.Erro("Falha ao verificar a hora limite do cronômetro.", ex);
        }
    }

    public async Task VerificarHoraLimiteAsync()
    {
        _ultimaVerificacao = Agora;

        // Hoje só existe um cronômetro por vez; se um dia houver vários, todos os ativos passam por aqui.
        if (_perguntando || !LimiteAtravessado(out var id, out var inicio, out var fim, out var perguntar))
        {
            return;
        }

        if (!perguntar)
        {
            _tratado = (id, inicio);
            PausarNoLimite(fim, automatico: true);
            return;
        }

        _perguntando = true;
        try
        {
            MostrarJanela?.Invoke();
            var hora = TextoHora(fim);
            var escolha = await _dialogos.EscolherAsync(
                "Hora limite do cronômetro",
                $"Chegou a hora limite ({hora}) e o cronômetro de \"{_cronometro.Descricao}\" ainda está correndo. "
                    + $"Quer pausar? O tempo é contado só até {hora}.",
                "Pausar",
                "Continuar contando");

            // O usuário pode ter pausado ou trocado de atividade enquanto a pergunta estava aberta.
            var mesmoCronometro = _cronometro.AtividadeId == id && _cronometro.IniciadoEm == inicio;
            if (escolha == ContentDialogResult.Primary && mesmoCronometro)
            {
                PausarNoLimite(fim, automatico: false);
            }
        }
        finally
        {
            _tratado = (id, inicio);
            _perguntando = false;
        }
    }

    public void PausarAoEncerrar()
    {
        if (!_cronometro.Ativo)
        {
            return;
        }

        try
        {
            DateTime? ate = null;
            if (LimiteAtravessado(out _, out _, out var fim, out _))
            {
                ate = fim;
            }
            else if (!JaTratado() && _cronometro.DuracaoSuspeita(out var motivo))
            {
                Log.Aviso($"Cronômetro mantido ao encerrar (tempo suspeito, decidir na próxima abertura): {motivo}");
                return;
            }

            _cronometro.Pausar(somarTempo: true, ate);
        }
        catch (Exception ex)
        {
            Log.Erro("Falha ao pausar o cronômetro ao encerrar o app.", ex);
        }
    }

    /// <summary>Verdadeiro se a hora limite está ligada, o cronômetro ativo a atravessou e ela ainda não foi tratada.</summary>
    private bool LimiteAtravessado(out int id, out DateTime inicio, out DateTime fim, out bool perguntar)
    {
        id = 0;
        inicio = fim = default;
        perguntar = true;

        if (_cronometro.AtividadeId is not int atividade || _cronometro.IniciadoEm is not DateTime iniciadoEm || JaTratado())
        {
            return false;
        }

        try
        {
            if (!_configuracoes.HoraLimiteCronometroAtiva
                || HoraLimite.Atravessada(iniciadoEm, Agora, _configuracoes.HoraLimiteCronometro) is not DateTime limite)
            {
                return false;
            }

            perguntar = _configuracoes.HoraLimiteCronometroPerguntar;
            id = atividade;
            inicio = iniciadoEm;
            fim = limite;
            return true;
        }
        catch (Exception ex)
        {
            Log.Aviso($"Não foi possível ler a hora limite do cronômetro: {ex.Message}");
            return false;
        }
    }

    private bool JaTratado() =>
        _tratado is { } t && t.AtividadeId == _cronometro.AtividadeId && t.Inicio == _cronometro.IniciadoEm;

    private void PausarNoLimite(DateTime fim, bool automatico)
    {
        var descricao = _cronometro.Descricao;
        var segundos = _cronometro.Pausar(somarTempo: true, fim);
        var mensagem = $"{Tempo.FormatarHHMMSS(segundos)} somados a \"{descricao}\" (contados até {TextoHora(fim)}).";
        if (automatico)
        {
            _notificacao.Info(mensagem, "Cronômetro pausado na hora limite");
        }
        else
        {
            _notificacao.Sucesso(mensagem, "Cronômetro pausado");
        }

        Log.Info($"Cronômetro pausado pela hora limite ({fim:yyyy-MM-dd HH:mm}, {(automatico ? "automático" : "confirmado")}).");
    }

    private string TextoHora(DateTime fim) =>
        fim.Date == Agora.Date ? fim.ToString("HH:mm") : $"{FormatoData.DiaEData(DateOnly.FromDateTime(fim))} às {fim:HH:mm}";
}
