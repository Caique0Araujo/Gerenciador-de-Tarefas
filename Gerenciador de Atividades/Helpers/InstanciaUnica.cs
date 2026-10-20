namespace Gerenciador_de_Atividades.Helpers;

/// <summary>
/// Garante uma só instância do app por usuário do Windows (tarefa 43). A primeira instância fica com o mutex e espera
/// um sinal; as seguintes apenas sinalizam ("mostre-se") e encerram.
/// </summary>
public sealed class InstanciaUnica : IDisposable
{
    /// <summary>Mesmo nome usado no <c>AppMutex</c> do instalador (Instalador/GerenciadorAtividades.iss).</summary>
    public const string NomeMutex = "GerenciadorAtividades-8F6B2C1E-5A3D-4E7B-9C2F-1D4A6B8E0F13";

    private const string NomeSinal = NomeMutex + "-Mostrar";

    private readonly Mutex _mutex;
    private readonly EventWaitHandle _sinal;
    private readonly RegisteredWaitHandle? _espera;
    private bool _descartado;

    private InstanciaUnica(Mutex mutex, EventWaitHandle sinal, Action aoPedirParaMostrar)
    {
        _mutex = mutex;
        _sinal = sinal;
        _espera = ThreadPool.RegisterWaitForSingleObject(
            _sinal,
            (_, _) => aoPedirParaMostrar(),
            null,
            Timeout.Infinite,
            executeOnlyOnce: false);
    }

    /// <summary>
    /// Tenta ser a instância principal. Retorna nulo se outra já estiver aberta (ela é avisada para aparecer).
    /// <paramref name="aoPedirParaMostrar"/> roda numa thread de fundo: use o Dispatcher para mexer na janela.
    /// </summary>
    public static InstanciaUnica? Tentar(Action aoPedirParaMostrar)
    {
        // "Local\": um por sessão do Windows (cada usuário logado tem o seu).
        var mutex = new Mutex(initiallyOwned: true, $@"Local\{NomeMutex}", out var criado);
        if (!criado)
        {
            try
            {
                // Mutex abandonado (a outra instância caiu sem liberar): agora ele é nosso.
                if (!mutex.WaitOne(0))
                {
                    mutex.Dispose();
                    AvisarInstanciaAberta();
                    return null;
                }
            }
            catch (AbandonedMutexException)
            {
                // Também significa que agora somos os donos.
            }
        }

        var sinal = new EventWaitHandle(false, EventResetMode.AutoReset, $@"Local\{NomeSinal}");
        return new InstanciaUnica(mutex, sinal, aoPedirParaMostrar);
    }

    private static void AvisarInstanciaAberta()
    {
        try
        {
            if (EventWaitHandle.TryOpenExisting($@"Local\{NomeSinal}", out var sinal))
            {
                using (sinal)
                {
                    sinal.Set();
                }
            }
        }
        catch (Exception ex)
        {
            Log.Aviso($"Não foi possível avisar a instância aberta: {ex.Message}");
        }
    }

    public void Dispose()
    {
        if (_descartado)
        {
            return;
        }

        _descartado = true;
        _espera?.Unregister(null);
        _sinal.Dispose();
        try
        {
            _mutex.ReleaseMutex();
        }
        catch (ApplicationException)
        {
            // Liberado por outra thread ou já liberado: o Windows libera ao encerrar o processo de qualquer forma.
        }

        _mutex.Dispose();
    }
}
