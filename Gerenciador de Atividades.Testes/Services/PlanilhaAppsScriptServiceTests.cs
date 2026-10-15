using System.Text.Json;
using Gerenciador_de_Atividades.Services.Planilha;

namespace Gerenciador_de_Atividades.Testes.Services;

public class PlanilhaAppsScriptServiceTests
{
    [Theory]
    [InlineData("https://script.google.com/macros/s/AKfycbx_1-abc/exec")]
    [InlineData("https://script.google.com/a/macros/empresa.com.br/s/AKfycbx_1-abc/exec")]
    [InlineData("  https://script.google.com/macros/s/AKfycbx/exec/  ")]
    public void UrlValida(string url) => Assert.Null(PlanilhaAppsScriptService.ValidarUrl(url));

    [Theory]
    [InlineData("")]
    [InlineData("https://docs.google.com/spreadsheets/d/1abc/edit")]
    [InlineData("https://script.google.com/macros/s/AKfycbx/dev")]
    [InlineData("http://script.google.com/macros/s/AKfycbx/exec")]
    [InlineData("https://script.google.com/macros/s/AKfycbx/exec?x=1")]
    public void UrlInvalida(string url) => Assert.NotNull(PlanilhaAppsScriptService.ValidarUrl(url));

    [Fact]
    public void Corpo_SegueOContratoComOScript()
    {
        var corpo = PlanilhaAppsScriptService.MontarCorpo(new PedidoPlanilha(
            "https://x",
            "segredo",
            "Lançamentos",
            "A",
            [new CelulaPlanilha("A", "2026-10-15", TipoCelula.Data), new CelulaPlanilha("E", 272m, TipoCelula.Numero), new CelulaPlanilha("B", "Daily", TipoCelula.Texto), new CelulaPlanilha("C", "2026-10-15T18:42:07", TipoCelula.DataHora)]));

        using var json = JsonDocument.Parse(corpo);
        var raiz = json.RootElement;
        Assert.Equal("segredo", raiz.GetProperty("token").GetString());
        Assert.Equal("Lançamentos", raiz.GetProperty("aba").GetString());
        Assert.Equal("A", raiz.GetProperty("colunaReferencia").GetString());
        Assert.False(raiz.GetProperty("teste").GetBoolean());

        var celulas = raiz.GetProperty("celulas").EnumerateArray().ToList();
        Assert.Equal("data", celulas[0].GetProperty("tipo").GetString());
        Assert.Equal(272, celulas[1].GetProperty("valor").GetInt32()); // número de verdade, não texto
        Assert.Equal("numero", celulas[1].GetProperty("tipo").GetString());
        Assert.Equal("texto", celulas[2].GetProperty("tipo").GetString());
        Assert.Equal("datahora", celulas[3].GetProperty("tipo").GetString());
    }

    [Fact]
    public void Resposta_Ok_TrazALinha()
    {
        var resultado = PlanilhaAppsScriptService.InterpretarResposta(200, """{"ok":true,"linha":154}""");

        Assert.True(resultado.Sucesso);
        Assert.Equal(154, resultado.Linha);
    }

    [Theory]
    [InlineData(200, """{"ok":false,"erro":"token_invalido"}""", "token")]
    [InlineData(200, """{"ok":false,"erro":"aba_nao_encontrada","detalhe":"Horas"}""", "\"Horas\"")]
    [InlineData(200, """{"ok":false,"erro":"falha","detalhe":"TypeError"}""", "TypeError")]
    [InlineData(403, "<html>Você precisa de permissão</html>", "Qualquer pessoa")]
    [InlineData(200, "<html><a href=\"https://accounts.google.com/ServiceLogin\">Login</a></html>", "Qualquer pessoa")]
    [InlineData(404, "<html>Not found</html>", "/exec")]
    [InlineData(500, "erro estranho", "HTTP 500")]
    public void Resposta_Falha_TraduzOMotivo(int status, string corpo, string trecho)
    {
        var resultado = PlanilhaAppsScriptService.InterpretarResposta(status, corpo);

        Assert.False(resultado.Sucesso);
        Assert.Contains(trecho, resultado.Erro);
    }

    [Fact]
    public void Token_ProtegidoNaoFicaLegivel_EVoltaIgual()
    {
        var token = TokenPlanilha.Gerar();
        var protegido = TokenPlanilha.Proteger(token);

        Assert.True(token.Length >= 40);
        Assert.DoesNotContain(token, protegido);
        Assert.Equal(token, TokenPlanilha.Desproteger(protegido));
        Assert.Null(TokenPlanilha.Desproteger("lixo que não é base64 válido!"));
        Assert.Null(TokenPlanilha.Desproteger(null));
        Assert.NotEqual(token, TokenPlanilha.Gerar());
    }

    [Fact]
    public void Script_LevaOToken()
    {
        var script = ScriptPlanilha.Gerar("abc123");

        Assert.Contains("const TOKEN = 'abc123';", script);
        Assert.DoesNotContain("{{TOKEN}}", script);
        Assert.Contains("function doPost(e)", script);
    }
}
