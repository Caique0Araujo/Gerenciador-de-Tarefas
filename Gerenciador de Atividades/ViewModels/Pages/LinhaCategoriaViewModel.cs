using Gerenciador_de_Atividades.Services;

namespace Gerenciador_de_Atividades.ViewModels.Pages;

/// <summary>Linha de projeto/tipo no relatório, com a barra proporcional ao maior total.</summary>
public sealed class LinhaCategoriaViewModel(LinhaRelatorioCategoria linha, int maiorTotal)
{
    public LinhaRelatorioCategoria Linha { get; } = linha;

    public bool TemCor => !string.IsNullOrEmpty(Linha.Cor);

    /// <summary>Largura relativa da barra (o maior total ocupa a largura toda).</summary>
    public GridLength PesoBarra { get; } = new(maiorTotal == 0 ? 0 : Math.Max(0.002, (double)linha.TotalSegundos / maiorTotal), GridUnitType.Star);

    public GridLength PesoRestante { get; } = new(maiorTotal == 0 ? 1 : 1 - Math.Min(1, (double)linha.TotalSegundos / maiorTotal), GridUnitType.Star);
}
