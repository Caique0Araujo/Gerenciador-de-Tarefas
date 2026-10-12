using Gerenciador_de_Atividades.Helpers;

namespace Gerenciador_de_Atividades.Testes.Helpers;

public class TempoTests
{
    [Theory]
    [InlineData("4h 32m", 16320)]
    [InlineData("4h32m", 16320)]
    [InlineData("4:32", 16320)]
    [InlineData("04:32:00", 16320)]
    [InlineData("272", 16320)]
    [InlineData("272m", 16320)]
    [InlineData("272min", 16320)]
    [InlineData("4H 32M", 16320)]
    [InlineData("1:30", 5400)]
    [InlineData("01:30:00", 5400)]
    [InlineData("90", 5400)]
    [InlineData("90m", 5400)]
    [InlineData("1h", 3600)]
    [InlineData("1h30", 5400)]
    [InlineData("1h 30m", 5400)]
    [InlineData("1,5h", 5400)]
    [InlineData("1.5h", 5400)]
    [InlineData("2h05m10s", 7510)]
    [InlineData("45s", 45)]
    [InlineData("26:15:00", 94500)]
    [InlineData("0", 0)]
    [InlineData("", 0)]
    [InlineData("   ", 0)]
    [InlineData(null, 0)]
    public void TryParse_FormatosValidos(string? entrada, int segundosEsperados)
    {
        Assert.True(Tempo.TryParse(entrada, out var segundos));
        Assert.Equal(segundosEsperados, segundos);
    }

    [Theory]
    [InlineData("abc")]
    [InlineData("1:75")]
    [InlineData("1:30:75")]
    [InlineData("1h75")]
    [InlineData("1.5")]
    [InlineData("h")]
    [InlineData("-10")]
    [InlineData("10x")]
    [InlineData("99999999999")]
    public void TryParse_EntradasInvalidas_RetornaFalsoSemExcecao(string entrada)
    {
        Assert.False(Tempo.TryParse(entrada, out var segundos));
        Assert.Equal(0, segundos);
    }

    [Theory]
    [InlineData(16320, 272)]   // 04:32:00
    [InlineData(16349, 272)]   // 04:32:29 → arredonda para baixo
    [InlineData(16350, 273)]   // 04:32:30 → arredonda para cima
    [InlineData(29, 0)]
    [InlineData(30, 1)]
    [InlineData(0, 0)]
    public void MinutosArredondados_AoMaisProximo(int segundos, int minutosEsperados)
    {
        Assert.Equal(minutosEsperados, Tempo.MinutosArredondados(segundos));
    }

    [Theory]
    [InlineData(0, "00:00:00")]
    [InlineData(16320, "04:32:00")]
    [InlineData(7510, "02:05:10")]
    [InlineData(94500, "26:15:00")]
    [InlineData(360000, "100:00:00")]
    public void FormatarHHMMSS(int segundos, string esperado)
    {
        Assert.Equal(esperado, Tempo.FormatarHHMMSS(segundos));
    }

    [Theory]
    [InlineData(9000, "02:30")]
    [InlineData(16350, "04:33")]
    public void FormatarHHMM_UsaMinutosArredondados(int segundos, string esperado)
    {
        Assert.Equal(esperado, Tempo.FormatarHHMM(segundos));
    }

    [Fact]
    public void IdaEVolta_HHMMSS()
    {
        Assert.True(Tempo.TryParse(Tempo.FormatarHHMMSS(16349), out var segundos));
        Assert.Equal(16349, segundos);
    }
}
