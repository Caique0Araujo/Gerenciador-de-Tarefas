using Gerenciador_de_Atividades.Models;
using Gerenciador_de_Atividades.Services.Planilha;

namespace Gerenciador_de_Atividades.Testes.Services;

public class MapeamentoPlanilhaTests
{
    private static AtividadeDetalhe Atividade(
        string descricao = "FSL-123 – Ajuste login",
        int segundos = (4 * 3600) + (32 * 60),
        string? sigla = "FSL",
        string? projeto = "FalconSL") => new()
    {
        Id = 7,
        Data = new DateOnly(2026, 10, 15),
        TipoNome = "Implementação",
        ProjetoNome = projeto,
        ProjetoSigla = sigla,
        Descricao = descricao,
        DuracaoSegundos = segundos,
        CicloNome = "Sprint 43",
        Status = StatusAtividade.Concluida,
        Observacoes = "  Revisar  ",
    };

    private static IReadOnlyList<CelulaPlanilha> Montar(string json, AtividadeDetalhe? atividade = null, string? codigo = "FSL-123") =>
        MapeamentoPlanilha.Montar(MapeamentoPlanilha.Interpretar(json), atividade ?? Atividade(), codigo);

    [Fact]
    public void Exemplo_EhValido()
    {
        Assert.Null(MapeamentoPlanilha.Validar(MapeamentoPlanilha.Exemplo));
    }

    [Fact]
    public void ColunasSequenciais_ComPuloELetraEspecifica()
    {
        var config = MapeamentoPlanilha.Interpretar("""
            {
              "aba": "Lançamentos",
              "colunas": [
                { "valor": "{Data}" },
                { "valor": "" },
                { "valor": "{Descricao}" },
                { "valor": "{Minutos}", "coluna": "F" },
                { "valor": "{Ciclo}" }
              ]
            }
            """);

        Assert.Equal("Lançamentos", config.Aba);
        Assert.Equal(new[] { "A", "C", "F", "G" }, config.Colunas.Select(c => c.Letra));
        Assert.Equal("A", config.ColunaReferencia); // padrão: a primeira coluna preenchida
    }

    [Fact]
    public void Modelos_MisturamTextoCamposFormatosEFixos()
    {
        var celulas = Montar("""
            {
              "aba": "A",
              "fixos": { "Responsavel": "Caique", "Area": 12 },
              "colunas": [
                { "valor": "{Data:dd/MM/yyyy}" },
                { "valor": "{CodigoCard} - {DescricaoSemCodigo}" },
                { "valor": "Sprint: {Ciclo} | {Responsavel} ({Area})" },
                { "valor": "{Tempo} = {Minutos} min = {Horas}h" },
                { "valor": "{ProjetoSigla}/{Projeto}/{ProjetoRotulo}/{Tipo}/{Status}/{Observacoes}" },
                { "valor": "{Data:MM/yyyy}" }
              ]
            }
            """);

        Assert.Equal(new object[]
        {
            "15/10/2026",
            "FSL-123 - Ajuste login",
            "Sprint: Sprint 43 | Caique (12)",
            "04:32:00 = 272 min = 4,53h",
            "FSL/FalconSL/FSL/Implementação/Concluída/Revisar",
            "10/2026",
        }, celulas.Select(c => c.Valor));
        Assert.All(celulas, c => Assert.Equal(TipoCelula.Texto, c.Tipo));
    }

    [Fact]
    public void Numero_EData_SaoConvertidos()
    {
        var celulas = Montar("""
            {
              "aba": "A",
              "fixos": { "Fator": "1,5" },
              "colunas": [
                { "valor": "{Data}", "tipo": "data" },
                { "valor": "{Minutos}", "tipo": "numero" },
                { "valor": "{Horas}", "tipo": "numero" },
                { "valor": "{Fator}", "tipo": "numero" },
                { "valor": "01/02/2026", "tipo": "data" }
              ]
            }
            """);

        Assert.Equal(new CelulaPlanilha("A", "2026-10-15", TipoCelula.Data), celulas[0]);
        Assert.Equal(272m, Convert.ToDecimal(celulas[1].Valor));
        Assert.Equal(TipoCelula.Numero, celulas[1].Tipo);
        Assert.Equal(4.53m, celulas[2].Valor);
        Assert.Equal(1.5m, celulas[3].Valor);
        Assert.Equal("2026-02-01", celulas[4].Valor);
    }

    [Fact]
    public void Agora_ComoCarimboDeDataHora_DePlanilhaDeFormulario()
    {
        var config = MapeamentoPlanilha.Interpretar("""
            {
              "aba": "Respostas ao formulário 1",
              "colunaReferencia": "A",
              "colunas": [
                { "valor": "{Agora}", "tipo": "datahora" },
                { "valor": "{Agora}" },
                { "valor": "{Agora:dd/MM/yyyy}", "tipo": "data" },
                { "valor": "{Data}", "tipo": "datahora" },
                { "valor": "15/10/2026 08:05", "tipo": "datahora" }
              ]
            }
            """);

        var celulas = MapeamentoPlanilha.Montar(config, Atividade(), "FSL-123", new DateTime(2026, 10, 15, 18, 42, 7, 350));

        Assert.Equal(new CelulaPlanilha("A", "2026-10-15T18:42:07", TipoCelula.DataHora), celulas[0]);
        Assert.Equal("15/10/2026 18:42:07", celulas[1].Valor);
        Assert.Equal("2026-10-15", celulas[2].Valor);
        Assert.Equal("2026-10-15T00:00:00", celulas[3].Valor);
        Assert.Equal("2026-10-15T08:05:00", celulas[4].Valor);
    }

    [Fact]
    public void Numero_ComTextoQueNaoEhNumero_DaErroClaro()
    {
        var erro = Assert.Throws<FormatException>(() => Montar("""
            { "aba": "A", "colunas": [ { "valor": "{Data}" }, { "valor": "{Descricao}", "tipo": "numero" } ] }
            """));

        Assert.Contains("coluna B", erro.Message);
    }

    [Fact]
    public void AtividadeSemProjetoNemCodigo()
    {
        var celulas = Montar(
            """{ "aba": "A", "colunas": [ { "valor": "{Data}" }, { "valor": "[{CodigoCard}]" }, { "valor": "{DescricaoSemCodigo}" }, { "valor": "{ProjetoRotulo}|{Projeto}" } ] }""",
            Atividade("Daily", sigla: null, projeto: null),
            codigo: null);

        Assert.Equal(new object[] { "15/10/2026", "[]", "Daily", "Geral|" }, celulas.Select(c => c.Valor));
    }

    [Fact]
    public void ColunaDeReferenciaVazia_NaAtividade_Bloqueia()
    {
        var erro = Assert.Throws<FormatException>(() => Montar(
            """{ "aba": "A", "colunaReferencia": "A", "colunas": [ { "valor": "{CodigoCard}" }, { "valor": "{Descricao}" } ] }""",
            Atividade("Daily"),
            codigo: null));

        Assert.Contains("referência", erro.Message);
    }

    [Theory]
    [InlineData("", "Preencha")]
    [InlineData("{ \"aba\": \"A\", ", "formato")]
    [InlineData("{ \"colunas\": [ { \"valor\": \"x\" } ] }", "aba")]
    [InlineData("{ \"aba\": \"A\", \"colunas\": [] }", "pelo menos uma coluna")]
    [InlineData("{ \"aba\": \"A\", \"colunas\": [ { \"valor\": \"{Inexistente}\" } ] }", "{Inexistente}")]
    [InlineData("{ \"aba\": \"A\", \"colunas\": [ { \"valor\": \"x\", \"tipo\": \"moeda\" } ] }", "Tipo inválido")]
    [InlineData("{ \"aba\": \"A\", \"colunas\": [ { \"valor\": \"x\", \"coluna\": \"1\" } ] }", "Letra de coluna inválida")]
    [InlineData("{ \"aba\": \"A\", \"colunas\": [ { \"valor\": \"x\" }, { \"valor\": \"y\", \"coluna\": \"A\" } ] }", "mais de uma vez")]
    [InlineData("{ \"aba\": \"A\", \"colunaReferencia\": \"C\", \"colunas\": [ { \"valor\": \"x\" } ] }", "referência")]
    [InlineData("{ \"aba\": \"A\", \"fixos\": { \"Data\": \"x\" }, \"colunas\": [ { \"valor\": \"x\" } ] }", "mesmo nome")]
    [InlineData("{ \"aba\": \"A\", \"colunas\": [ { \"valor\": \"\" } ] }", "vazias")]
    public void Invalidos_TrazemMensagem(string json, string trecho)
    {
        var erro = MapeamentoPlanilha.Validar(json);

        Assert.NotNull(erro);
        Assert.Contains(trecho, erro);
    }

    [Fact]
    public void AceitaComentariosVirgulaSobrandoEMaiusculas()
    {
        Assert.Null(MapeamentoPlanilha.Validar("""
            {
              // comentário
              "Aba": "A",
              "COLUNAS": [ { "Valor": "{data}", "Tipo": "Data" }, ],
            }
            """));
    }

    [Theory]
    [InlineData("A", 1)]
    [InlineData("Z", 26)]
    [InlineData("AA", 27)]
    [InlineData("AZ", 52)]
    [InlineData("ba", 53)]
    public void LetrasDeColuna_IdaEVolta(string letra, int indice)
    {
        Assert.Equal(indice, MapeamentoPlanilha.IndiceDaColuna(letra));
        Assert.Equal(letra.ToUpperInvariant(), MapeamentoPlanilha.LetraDaColuna(indice));
    }

    [Theory]
    [InlineData("FSL-123 – Ajuste login", "FSL-123", "Ajuste login")]
    [InlineData("fsl-123 - Ajuste", "FSL-123", "Ajuste")]
    [InlineData("FSL-123: Ajuste", "FSL-123", "Ajuste")]
    [InlineData("Planejar sprint", null, "Planejar sprint")]
    public void RemoverCodigo(string descricao, string? codigo, string esperado)
    {
        Assert.Equal(esperado, MapeamentoPlanilha.RemoverCodigo(descricao, codigo));
    }
}
