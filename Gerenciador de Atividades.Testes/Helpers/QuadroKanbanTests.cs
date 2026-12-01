using Gerenciador_de_Atividades.Helpers;
using Gerenciador_de_Atividades.Models;

namespace Gerenciador_de_Atividades.Testes.Helpers;

public class QuadroKanbanTests
{
    private sealed record Item(int Id, DateOnly? Data, StatusAtividade Status);

    private static readonly DateOnly Quinta = new(2026, 10, 15);
    private static readonly HashSet<DayOfWeek> SegASex =
        [DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday, DayOfWeek.Friday];

    private static IReadOnlyList<ColunaKanban<Item>> PorStatus(params Item[] itens) =>
        QuadroKanban.PorStatus(itens, i => i.Status, i => i.Data, Quinta);

    private static IReadOnlyList<ColunaKanban<Item>> PorDia(DateOnly inicio, IReadOnlySet<DayOfWeek> uteis, params Item[] itens) =>
        QuadroKanban.PorDia(itens, i => i.Data, inicio, uteis, Quinta);

    [Theory]
    [InlineData("2026-10-12", "2026-10-12")] // segunda
    [InlineData("2026-10-15", "2026-10-12")] // quinta
    [InlineData("2026-10-18", "2026-10-12")] // domingo
    [InlineData("2026-10-19", "2026-10-19")]
    public void InicioDaSemana_EhSegunda(string data, string esperado)
    {
        Assert.Equal(DateOnly.Parse(esperado), QuadroKanban.InicioDaSemana(DateOnly.Parse(data)));
    }

    [Fact]
    public void PorStatus_TresColunas_ConcluidaSoDaSemanaAtual_MantendoAOrdem()
    {
        var colunas = PorStatus(
            new Item(1, Quinta, StatusAtividade.AFazer),
            new Item(2, Quinta, StatusAtividade.Concluida),
            new Item(3, Quinta.AddDays(-3), StatusAtividade.Concluida),   // segunda desta semana
            new Item(4, Quinta.AddDays(-4), StatusAtividade.Concluida),   // domingo passado: fica de fora
            new Item(5, Quinta.AddDays(-10), StatusAtividade.AFazer),     // A fazer antigo continua
            new Item(6, Quinta.AddDays(-1), StatusAtividade.Executando));

        Assert.Equal(new[] { "A fazer", "Executando", "Concluída" }, colunas.Select(c => c.Titulo));
        Assert.Equal(new[] { 1, 5 }, colunas[0].Itens.Select(i => i.Id));
        Assert.Equal(new[] { 6 }, colunas[1].Itens.Select(i => i.Id));
        Assert.Equal(new[] { 2, 3 }, colunas[2].Itens.Select(i => i.Id));
        Assert.Equal("esta semana", colunas[2].Subtitulo);
        Assert.Equal(StatusAtividade.Executando, colunas[1].Status);
        Assert.All(colunas, c => Assert.True(c.AceitaSoltar));
    }

    [Fact]
    public void PorDia_ColunasDosDiasUteis_HojeDestacado()
    {
        var inicio = new DateOnly(2026, 10, 12);
        var colunas = PorDia(inicio, SegASex,
            new Item(1, inicio, StatusAtividade.Concluida),
            new Item(2, Quinta, StatusAtividade.AFazer),
            new Item(3, Quinta, StatusAtividade.Executando),
            new Item(9, inicio.AddDays(-1), StatusAtividade.AFazer)); // semana anterior: ignorada

        Assert.Equal(5, colunas.Count);
        Assert.Equal(new[] { "seg, 12/10", "ter, 13/10", "qua, 14/10", "qui, 15/10", "sex, 16/10" }, colunas.Select(c => c.Titulo));
        Assert.Equal(new[] { 1 }, colunas[0].Itens.Select(i => i.Id));
        Assert.Equal(new[] { 2, 3 }, colunas[3].Itens.Select(i => i.Id));
        Assert.True(colunas[3].EhHoje);
        Assert.Equal(Quinta, colunas[3].Data);
        Assert.False(colunas[0].EhHoje);
    }

    [Fact]
    public void PorDia_LancamentoNoFimDeSemana_GanhaColunaExtraQueNaoAceitaSoltar()
    {
        var inicio = new DateOnly(2026, 10, 12);
        var sabado = inicio.AddDays(5);

        var colunas = PorDia(inicio, SegASex, new Item(1, sabado, StatusAtividade.Concluida));

        Assert.Equal(6, colunas.Count);
        Assert.Equal("Fim de semana", colunas[^1].Titulo);
        Assert.Equal("sáb, 17/10", colunas[^1].Subtitulo);
        Assert.False(colunas[^1].AceitaSoltar);
        Assert.Equal(new[] { 1 }, colunas[^1].Itens.Select(i => i.Id));

        Assert.Equal(5, PorDia(inicio, SegASex).Count); // sem lançamentos no fim de semana, sem coluna extra
    }

    [Fact]
    public void PorDia_SegueOsDiasUteisDasConfiguracoes()
    {
        var inicio = new DateOnly(2026, 10, 12);
        HashSet<DayOfWeek> semSexta = [DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday];

        var colunas = PorDia(inicio, semSexta, new Item(1, inicio.AddDays(4), StatusAtividade.AFazer));

        Assert.Equal(new[] { "seg, 12/10", "ter, 13/10", "qua, 14/10", "qui, 15/10", "Outros dias" }, colunas.Select(c => c.Titulo));
    }

    [Theory]
    [InlineData(0, new[] { 9, 1, 2, 3 })]  // topo
    [InlineData(1, new[] { 1, 9, 2, 3 })]
    [InlineData(3, new[] { 1, 2, 3, 9 })]  // fim
    [InlineData(99, new[] { 1, 2, 3, 9 })] // além do fim
    public void OrdemAoSoltar_PosicionaEntreOsVisiveis(int indice, int[] esperado)
    {
        var resultado = QuadroKanban.OrdemAoSoltar([9, 1, 2, 3], visiveis: [9, 1, 2, 3], id: 9, indice);

        if (esperado.SequenceEqual(new[] { 9, 1, 2, 3 }))
        {
            Assert.Null(resultado); // nada mudou
        }
        else
        {
            Assert.Equal(esperado, resultado);
        }
    }

    [Fact]
    public void OrdemAoSoltar_ComItensEscondidos_MantemAPosicaoDeles()
    {
        // 5 está escondido pelo filtro entre 1 e 2; soltar 9 depois de 1 (índice 1 entre os visíveis 1, 2).
        var resultado = QuadroKanban.OrdemAoSoltar([9, 1, 5, 2], visiveis: [1, 2], id: 9, indice: 1);

        Assert.Equal(new[] { 1, 5, 9, 2 }, resultado);
    }

    [Fact]
    public void OrdemAoSoltar_ColunaSemOutrosCartoes_RetornaNulo()
    {
        Assert.Null(QuadroKanban.OrdemAoSoltar([9], visiveis: [], id: 9, indice: 0));
    }

    [Fact]
    public void PorDia_SemData_GanhaColunaSemDataNoInicio_QueAceitaSoltar()
    {
        var segunda = QuadroKanban.InicioDaSemana(Quinta);
        var colunas = PorDia(segunda, SegASex,
            new Item(1, null, StatusAtividade.AFazer),
            new Item(2, Quinta, StatusAtividade.AFazer),
            new Item(3, null, StatusAtividade.Concluida));

        var semData = colunas[0];
        Assert.True(semData.SemData);
        Assert.True(semData.AceitaSoltar);
        Assert.Null(semData.Data);
        Assert.Equal([1, 3], semData.Itens.Select(i => i.Id));
        Assert.Equal(6, colunas.Count); // Sem data + 5 dias úteis
        Assert.Equal([2], colunas.Single(c => c.Data == Quinta).Itens.Select(i => i.Id));

        // Sem atividades sem data, a coluna não aparece.
        Assert.DoesNotContain(PorDia(segunda, SegASex, new Item(2, Quinta, StatusAtividade.AFazer)), c => c.SemData);
    }

    [Fact]
    public void PorStatus_ConcluidaSemData_ContinuaVisivel()
    {
        var colunas = PorStatus(new Item(1, null, StatusAtividade.Concluida), new Item(2, null, StatusAtividade.AFazer));

        Assert.Equal([1], colunas.Single(c => c.Status == StatusAtividade.Concluida).Itens.Select(i => i.Id));
        Assert.Equal([2], colunas.Single(c => c.Status == StatusAtividade.AFazer).Itens.Select(i => i.Id));
    }
}
