using Wpf.Ui.Appearance;

namespace Gerenciador_de_Atividades.Services;

public enum TemaApp
{
    Sistema,
    Claro,
    Escuro,
}

public interface ITemaService
{
    TemaApp TemaAtual { get; }

    /// <summary>Deve ser chamado uma vez pela janela principal, antes de ser exibida.</summary>
    void Inicializar(Window janela);

    void Aplicar(TemaApp tema);
}

/// <summary>
/// Controla o tema claro/escuro. "Sistema" acompanha o tema do Windows em tempo real.
/// </summary>
public class TemaService(IConfiguracaoService configuracoes) : ITemaService
{
    private Window? _janela;

    public TemaApp TemaAtual { get; private set; } = TemaApp.Sistema;

    public void Inicializar(Window janela)
    {
        _janela = janela;
        Aplicar(LerTemaSalvo(), salvar: false);
    }

    public void Aplicar(TemaApp tema) => Aplicar(tema, salvar: true);

    private TemaApp LerTemaSalvo()
    {
        try
        {
            return configuracoes.Tema;
        }
        catch (Exception ex)
        {
            Helpers.Log.Aviso($"Não foi possível ler o tema salvo: {ex.Message}");
            return TemaApp.Sistema;
        }
    }

    private void Aplicar(TemaApp tema, bool salvar)
    {
        TemaAtual = tema;
        if (salvar)
        {
            configuracoes.Tema = tema;
        }

        if (_janela is null)
        {
            return;
        }

        if (tema == TemaApp.Sistema)
        {
            if (_janela.IsLoaded)
            {
                SystemThemeWatcher.UnWatch(_janela); // evita registrar o mesmo observador duas vezes
            }

            SystemThemeWatcher.Watch(_janela);
            ApplicationThemeManager.ApplySystemTheme();
            return;
        }

        // Tema fixo: para de acompanhar o Windows (só é possível com a janela carregada).
        if (_janela.IsLoaded)
        {
            SystemThemeWatcher.UnWatch(_janela);
        }

        ApplicationThemeManager.Apply(tema == TemaApp.Escuro ? ApplicationTheme.Dark : ApplicationTheme.Light);
    }
}
