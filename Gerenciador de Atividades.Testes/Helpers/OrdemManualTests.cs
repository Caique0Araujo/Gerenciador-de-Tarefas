using Gerenciador_de_Atividades.Helpers;

namespace Gerenciador_de_Atividades.Testes.Helpers;

public class OrdemManualTests
{
    [Fact]
    public void Subir_ColocaAntesDoVizinho()
    {
        Assert.Equal(new[] { 1, 3, 2, 4 }, OrdemManual.Mover([1, 2, 3, 4], id: 3, vizinhoId: 2, depois: false));
    }

    [Fact]
    public void Descer_ColocaDepoisDoVizinho()
    {
        Assert.Equal(new[] { 2, 1, 3 }, OrdemManual.Mover([1, 2, 3], id: 1, vizinhoId: 2, depois: true));
    }

    [Fact]
    public void ComItensEscondidosPeloFiltro_PulaParaAlemDoVizinhoVisivel()
    {
        // 2 e 3 estão escondidos; 4 sobe acima do vizinho visível 1.
        Assert.Equal(new[] { 4, 1, 2, 3 }, OrdemManual.Mover([1, 2, 3, 4], id: 4, vizinhoId: 1, depois: false));
    }

    [Theory]
    [InlineData(9, 1)]
    [InlineData(1, 9)]
    [InlineData(1, 1)]
    public void IdsForaDoDiaOuIguais_RetornaNulo(int id, int vizinho)
    {
        Assert.Null(OrdemManual.Mover([1, 2, 3], id, vizinho, depois: false));
    }

    [Fact]
    public void SemMudanca_RetornaNulo()
    {
        Assert.Null(OrdemManual.Mover([1, 2, 3], id: 1, vizinhoId: 2, depois: false));
    }
}
