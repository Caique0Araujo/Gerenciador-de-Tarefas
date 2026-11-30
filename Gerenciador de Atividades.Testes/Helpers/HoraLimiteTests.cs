using Gerenciador_de_Atividades.Helpers;

namespace Gerenciador_de_Atividades.Testes.Helpers;

public class HoraLimiteTests
{
    private static readonly TimeOnly Limite = new(18, 0);

    [Fact]
    public void IniciadoAntes_DisparaSoAoChegarNaHora()
    {
        var inicio = new DateTime(2026, 10, 12, 9, 0, 0);

        Assert.Null(HoraLimite.Atravessada(inicio, new DateTime(2026, 10, 12, 17, 59, 59), Limite));
        Assert.Equal(new DateTime(2026, 10, 12, 18, 0, 0), HoraLimite.Atravessada(inicio, new DateTime(2026, 10, 12, 18, 0, 0), Limite));
        Assert.Equal(new DateTime(2026, 10, 12, 18, 0, 0), HoraLimite.Atravessada(inicio, new DateTime(2026, 10, 13, 8, 0, 0), Limite));
    }

    [Fact]
    public void IniciadoDepoisDaHora_SoNoDiaSeguinte()
    {
        var inicio = new DateTime(2026, 10, 12, 19, 0, 0);

        Assert.Null(HoraLimite.Atravessada(inicio, new DateTime(2026, 10, 12, 23, 0, 0), Limite));
        Assert.Null(HoraLimite.Atravessada(inicio, new DateTime(2026, 10, 13, 17, 0, 0), Limite));
        Assert.Equal(new DateTime(2026, 10, 13, 18, 0, 0), HoraLimite.Atravessada(inicio, new DateTime(2026, 10, 13, 18, 30, 0), Limite));
    }

    [Fact]
    public void IniciadoExatamenteNaHora_ContaComoDepois()
    {
        var inicio = new DateTime(2026, 10, 12, 18, 0, 0);
        Assert.Equal(new DateTime(2026, 10, 13, 18, 0, 0), HoraLimite.ProximaApos(inicio, Limite));
    }

    [Theory]
    [InlineData("18:00", 18, 0)]
    [InlineData(" 8:30 ", 8, 30)]
    [InlineData("08:05", 8, 5)]
    [InlineData("23:59", 23, 59)]
    public void TentarLer_FormatosValidos(string texto, int hora, int minuto)
    {
        Assert.True(HoraLimite.TentarLer(texto, out var lida));
        Assert.Equal(new TimeOnly(hora, minuto), lida);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("18")]
    [InlineData("18:3")]
    [InlineData("24:00")]
    [InlineData("18h00")]
    public void TentarLer_Invalidos(string? texto) => Assert.False(HoraLimite.TentarLer(texto, out _));

    [Fact]
    public void Formatar_DuasCasas() => Assert.Equal("08:05", HoraLimite.Formatar(new TimeOnly(8, 5)));
}
