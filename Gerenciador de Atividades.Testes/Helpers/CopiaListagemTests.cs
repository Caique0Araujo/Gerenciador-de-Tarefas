using Gerenciador_de_Atividades.Helpers;
using Gerenciador_de_Atividades.Models;
using Gerenciador_de_Atividades.ViewModels.Pages;

namespace Gerenciador_de_Atividades.Testes.Helpers;

public class CopiaListagemTests
{
    private static AtividadeItemViewModel Item(int id, string descricao = "Atividade", int segundos = 0) =>
        new(new AtividadeDetalhe { Id = id, Descricao = descricao, DuracaoSegundos = segundos, Data = new DateOnly(2026, 10, 14) });

    [Fact]
    public void SemSelecaoMultipla_CopiaSoALinhaClicada()
    {
        var a = Item(1);
        var b = Item(2);

        Assert.Equal(new[] { b }, CopiaListagem.ItensParaCopiar(b, new[] { a }, new[] { a, b }));
        Assert.Equal(new[] { b }, CopiaListagem.ItensParaCopiar(b, Array.Empty<AtividadeItemViewModel>(), new[] { a, b }));
    }

    [Fact]
    public void LinhaClicadaNaSelecao_CopiaTodasNaOrdemDaGrade()
    {
        var a = Item(1);
        var b = Item(2);
        var c = Item(3);
        var d = Item(4);

        // Selecionadas fora de ordem (ordem do clique); o resultado segue a grade.
        var itens = CopiaListagem.ItensParaCopiar(b, new[] { c, a, b }, new[] { a, b, c, d });

        Assert.Equal(new[] { a, b, c }, itens);
    }

    [Fact]
    public void LinhaClicadaForaDaSelecao_CopiaSoEla()
    {
        var a = Item(1);
        var b = Item(2);
        var c = Item(3);

        Assert.Equal(new[] { c }, CopiaListagem.ItensParaCopiar(c, new[] { a, b }, new[] { a, b, c }));
    }

    [Fact]
    public void Montar_UmValorPorLinha()
    {
        Assert.Equal($"FSL-1 – Tela{Environment.NewLine}Daily", CopiaListagem.Montar(new[] { "FSL-1 – Tela", "Daily" }));
        Assert.Equal("272", CopiaListagem.Montar(new[] { "272" }));
    }

    [Fact]
    public void MinutosCopiados_SaoOsArredondadosDaColuna_InclusiveComCronometro()
    {
        var item = Item(1, segundos: (4 * 3600) + (32 * 60) + 29); // 04:32:29 → 272
        Assert.Equal(272, item.Minutos);

        item.DefinirTempoAoVivo(1); // cronômetro ligado: 04:32:30 → 273
        Assert.Equal(273, item.Minutos);
    }
}
