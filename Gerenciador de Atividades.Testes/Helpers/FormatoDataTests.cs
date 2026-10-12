using Gerenciador_de_Atividades.Helpers;

namespace Gerenciador_de_Atividades.Testes.Helpers;

public class FormatoDataTests
{
    [Theory]
    [InlineData("2026-10-09", "sex, 09/10")]
    [InlineData("2026-10-07", "qua, 07/10")]
    [InlineData("2026-10-10", "sáb, 10/10")]
    public void DiaEData_SemPontoNaAbreviacao(string data, string esperado)
    {
        Assert.Equal(esperado, FormatoData.DiaEData(DateOnly.Parse(data)));
    }

    [Fact]
    public void DiaEDataComAno()
    {
        Assert.Equal("seg, 12/10/2026", FormatoData.DiaEDataComAno(new DateOnly(2026, 10, 12)));
    }

    [Fact]
    public void DiaLongoEData()
    {
        Assert.Equal("sexta-feira, 09/10", FormatoData.DiaLongoEData(new DateOnly(2026, 10, 9)));
    }

    [Fact]
    public void Capitalizar()
    {
        Assert.Equal("Sex, 09/10", FormatoData.Capitalizar("sex, 09/10"));
        Assert.Equal(string.Empty, FormatoData.Capitalizar(string.Empty));
    }
}
