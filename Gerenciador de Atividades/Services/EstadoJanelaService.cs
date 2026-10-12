using System.Text.Json;
using Gerenciador_de_Atividades.Helpers;

namespace Gerenciador_de_Atividades.Services;

public interface IEstadoJanelaService
{
    void Restaurar(Window janela);

    void Salvar(Window janela);
}

/// <summary>
/// Lembra tamanho, posição e estado (maximizada) da janela entre execuções (arquivo janela.json).
/// </summary>
public class EstadoJanelaService : IEstadoJanelaService
{
    private sealed record EstadoJanela(double Esquerda, double Topo, double Largura, double Altura, bool Maximizada);

    public void Restaurar(Window janela)
    {
        try
        {
            if (!File.Exists(CaminhosApp.ArquivoEstadoJanela))
            {
                return;
            }

            var estado = JsonSerializer.Deserialize<EstadoJanela>(File.ReadAllText(CaminhosApp.ArquivoEstadoJanela));
            if (estado is null || !EstaVisivelNaTela(estado))
            {
                return;
            }

            janela.WindowStartupLocation = WindowStartupLocation.Manual;
            janela.Left = estado.Esquerda;
            janela.Top = estado.Topo;
            janela.Width = Math.Max(estado.Largura, janela.MinWidth);
            janela.Height = Math.Max(estado.Altura, janela.MinHeight);

            if (estado.Maximizada)
            {
                janela.WindowState = WindowState.Maximized;
            }
        }
        catch (Exception ex)
        {
            Log.Aviso($"Não foi possível restaurar o estado da janela: {ex.Message}");
        }
    }

    public void Salvar(Window janela)
    {
        try
        {
            // RestoreBounds guarda o tamanho "normal" mesmo quando a janela está maximizada.
            var limites = janela.WindowState == WindowState.Normal
                ? new Rect(janela.Left, janela.Top, janela.Width, janela.Height)
                : janela.RestoreBounds;

            if (limites.IsEmpty)
            {
                return;
            }

            var estado = new EstadoJanela(
                limites.Left,
                limites.Top,
                limites.Width,
                limites.Height,
                janela.WindowState == WindowState.Maximized);

            Directory.CreateDirectory(CaminhosApp.PastaDados);
            File.WriteAllText(CaminhosApp.ArquivoEstadoJanela, JsonSerializer.Serialize(estado));
        }
        catch (Exception ex)
        {
            Log.Aviso($"Não foi possível salvar o estado da janela: {ex.Message}");
        }
    }

    /// <summary>Evita reabrir a janela fora da tela (ex.: monitor externo desconectado).</summary>
    private static bool EstaVisivelNaTela(EstadoJanela estado)
    {
        var tela = new Rect(
            SystemParameters.VirtualScreenLeft,
            SystemParameters.VirtualScreenTop,
            SystemParameters.VirtualScreenWidth,
            SystemParameters.VirtualScreenHeight);

        var janela = new Rect(estado.Esquerda, estado.Topo, estado.Largura, estado.Altura);
        var intersecao = Rect.Intersect(tela, janela);

        return estado.Largura > 0 && estado.Altura > 0
            && !intersecao.IsEmpty
            && intersecao.Width >= 100 && intersecao.Height >= 50;
    }
}
