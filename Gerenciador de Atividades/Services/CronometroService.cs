using System.Windows.Threading;
using CommunityToolkit.Mvvm.Messaging;
using Gerenciador_de_Atividades.Data.Repositorios;
using Gerenciador_de_Atividades.Helpers;
using Gerenciador_de_Atividades.Models;

namespace Gerenciador_de_Atividades.Services;

public interface ICronometroService
{
    bool Ativo { get; }

    int? AtividadeId { get; }

    /// <summary>Descrição da atividade cronometrada (para a barra superior).</summary>
    string? Descricao { get; }

    DateTime? IniciadoEm { get; }

    /// <summary>Última atividade cronometrada nesta sessão (para "Retomar"), ou nulo.</summary>
    int? UltimaAtividadeId { get; }

    string? UltimaDescricao { get; }

    /// <summary>Segundos desde o início do cronômetro atual (ainda não somados à atividade).</summary>
    int SegundosDecorridos { get; }

    /// <summary>A cada segundo, enquanto houver cronômetro ativo (somente no app; não dispara em testes).</summary>
    event EventHandler? Tick;

    /// <summary>Cronômetro iniciado, pausado ou trocado.</summary>
    event EventHandler? Alterado;

    /// <summary>Recupera o cronômetro gravado (ex.: o app foi fechado com ele ligado).</summary>
    void Restaurar();

    /// <summary>
    /// Inicia na atividade e a marca como "Executando". Se outro estiver ativo, ele é pausado e o tempo somado
    /// (pausar não muda o status).
    /// </summary>
    void Iniciar(int atividadeId);

    /// <summary>
    /// Pausa o cronômetro; se <paramref name="somarTempo"/>, soma o tempo à atividade. Retorna os segundos somados.
    /// Com <paramref name="ate"/>, conta só até esse horário (ex.: a hora limite), nunca mais que o decorrido.
    /// </summary>
    int Pausar(bool somarTempo = true, DateTime? ate = null);

    /// <summary>Verdadeiro se o tempo parece esquecido (muitas horas ou atravessou a meia-noite).</summary>
    bool DuracaoSuspeita(out string motivo);
}

/// <summary>
/// Cronômetro único: o horário de início fica no banco (tabela Cronometro), então sobrevive a fechar o app.
/// O tempo só é somado à atividade ao pausar.
/// </summary>
public class CronometroService : ICronometroService
{
    /// <summary>Acima disso o tempo é considerado suspeito (provavelmente esquecido ligado).</summary>
    public static readonly TimeSpan LimiteSuspeito = TimeSpan.FromHours(10);

    private readonly ICronometroRepositorio _repositorio;
    private readonly IAtividadeRepositorio _atividades;
    private readonly TimeProvider _relogio;
    private readonly IMessenger _mensageiro;
    private readonly DispatcherTimer? _timer;

    public CronometroService(
        ICronometroRepositorio repositorio,
        IAtividadeRepositorio atividades,
        TimeProvider relogio,
        IMessenger mensageiro)
    {
        _repositorio = repositorio;
        _atividades = atividades;
        _relogio = relogio;
        _mensageiro = mensageiro;

        if (Application.Current?.Dispatcher is { } dispatcher)
        {
            _timer = new DispatcherTimer(TimeSpan.FromSeconds(1), DispatcherPriority.Background, (_, _) => Tick?.Invoke(this, EventArgs.Empty), dispatcher);
            _timer.Stop();
        }
    }

    public event EventHandler? Tick;

    public event EventHandler? Alterado;

    public bool Ativo => AtividadeId is not null;

    public int? AtividadeId { get; private set; }

    public string? Descricao { get; private set; }

    public DateTime? IniciadoEm { get; private set; }

    public int? UltimaAtividadeId { get; private set; }

    public string? UltimaDescricao { get; private set; }

    private DateTime Agora => _relogio.GetLocalNow().DateTime;

    public int SegundosDecorridos =>
        IniciadoEm is { } inicio ? Math.Max(0, (int)(Agora - inicio).TotalSeconds) : 0;

    public void Restaurar()
    {
        var gravado = _repositorio.Obter();
        var atividade = gravado is null ? null : _atividades.Obter(gravado.AtividadeId);

        if (gravado is null || atividade is null)
        {
            DefinirEstado(null, null, null);
            return;
        }

        DefinirEstado(atividade.Id, atividade.Descricao, gravado.IniciadoEm);
    }

    public void Iniciar(int atividadeId)
    {
        if (AtividadeId == atividadeId)
        {
            return;
        }

        var atividade = _atividades.Obter(atividadeId)
            ?? throw new InvalidOperationException("Atividade não encontrada.");

        if (Ativo)
        {
            Pausar(somarTempo: true);
        }

        var inicio = Agora;
        _repositorio.Salvar(atividadeId, inicio);
        _atividades.DefinirStatus([atividadeId], StatusAtividade.Executando);
        DefinirEstado(atividade.Id, atividade.Descricao, inicio);
        Log.Info($"Cronômetro iniciado na atividade {atividadeId}.");
    }

    public int Pausar(bool somarTempo = true, DateTime? ate = null)
    {
        if (AtividadeId is not int id)
        {
            return 0;
        }

        var segundos = SegundosDecorridos;
        if (ate is { } fim && IniciadoEm is { } inicio)
        {
            segundos = Math.Clamp((int)(fim - inicio).TotalSeconds, 0, segundos);
        }

        UltimaAtividadeId = id;
        UltimaDescricao = Descricao;
        if (somarTempo)
        {
            _atividades.AdicionarTempo(id, segundos);
        }

        _repositorio.Limpar();
        DefinirEstado(null, null, null);
        _mensageiro.Send(new AtividadesAlteradasMensagem());
        Log.Info($"Cronômetro pausado na atividade {id}: {segundos}s {(somarTempo ? "somados" : "descartados")}.");
        return somarTempo ? segundos : 0;
    }

    public bool DuracaoSuspeita(out string motivo)
    {
        motivo = string.Empty;
        if (IniciadoEm is not { } inicio)
        {
            return false;
        }

        var decorrido = TimeSpan.FromSeconds(SegundosDecorridos);
        var inicioTexto = $"{FormatoData.DiaEData(DateOnly.FromDateTime(inicio))} às {inicio:HH:mm}";

        if (inicio.Date != Agora.Date)
        {
            motivo = $"O cronômetro está ligado desde {inicioTexto} ({Tempo.FormatarHHMMSS(SegundosDecorridos)}): passou da meia-noite.";
            return true;
        }

        if (decorrido >= LimiteSuspeito)
        {
            motivo = $"O cronômetro está ligado há {Tempo.FormatarHHMMSS(SegundosDecorridos)} (desde {inicioTexto}).";
            return true;
        }

        return false;
    }

    private void DefinirEstado(int? atividadeId, string? descricao, DateTime? inicio)
    {
        AtividadeId = atividadeId;
        Descricao = descricao;
        IniciadoEm = inicio;

        if (_timer is not null)
        {
            if (atividadeId is null)
            {
                _timer.Stop();
            }
            else
            {
                _timer.Start();
            }
        }

        Alterado?.Invoke(this, EventArgs.Empty);
    }
}
