using Gerenciador_de_Atividades.Models;
using Gerenciador_de_Atividades.Services;

namespace Gerenciador_de_Atividades.Testes.Services;

public class SiglaServiceTests
{
    private static readonly Projeto Fsl = new() { Id = 2, Nome = "FalconSL", Sigla = "FSL" };
    private static readonly Projeto Egw = new() { Id = 3, Nome = "Eagle Gestão WEB", Sigla = "EGW" };
    private static readonly Projeto SemSigla = new() { Id = 5, Nome = "Interno" };
    private static readonly Projeto Inativo = new() { Id = 6, Nome = "Antigo", Sigla = "ANT", Ativo = false };
    private static readonly List<Projeto> Projetos = [Fsl, Egw, SemSigla, Inativo];

    [Theory]
    [InlineData("FSL-123 – Ajuste", 2)]
    [InlineData("fsl-123 - Ajuste", 2)]
    [InlineData("  EGW-45: Relatório", 3)]
    [InlineData("EGW-45", 3)]
    public void DetectarProjeto_PelaSiglaNoInicio(string descricao, int idEsperado)
    {
        Assert.Equal(idEsperado, SiglaService.DetectarProjeto(descricao, Projetos)!.Id);
    }

    [Theory]
    [InlineData("Planejar treinamento")]
    [InlineData("XYZ-10 – Sigla desconhecida")]
    [InlineData("ANT-1 – Projeto inativo")]
    [InlineData("Revisar FSL-123")]
    [InlineData("FSL123")]
    [InlineData("")]
    [InlineData(null)]
    public void DetectarProjeto_SemCorrespondencia(string? descricao)
    {
        Assert.Null(SiglaService.DetectarProjeto(descricao, Projetos));
    }

    [Theory]
    [InlineData("123 Ajuste login", "FSL-123 – Ajuste login")]
    [InlineData("123 - Ajuste login", "FSL-123 – Ajuste login")]
    [InlineData("123: Ajuste login", "FSL-123 – Ajuste login")]
    [InlineData("123", "FSL-123")]
    public void CompletarCodigo_NumeroComProjetoSelecionado(string digitado, string esperado)
    {
        Assert.Equal(esperado, SiglaService.CompletarCodigo(digitado, Fsl, Projetos));
    }

    [Fact]
    public void CompletarCodigo_UsaASiglaDoProjetoSelecionado()
    {
        Assert.Equal("EGW-123 – Ajuste", SiglaService.CompletarCodigo("123 Ajuste", Egw, Projetos));
    }

    [Theory]
    [InlineData("fsl-123 - Ajuste", "FSL-123 – Ajuste")]
    [InlineData("FSL-123 Ajuste", "FSL-123 – Ajuste")]
    [InlineData("FSL-123 – Ajuste", "FSL-123 – Ajuste")]
    public void CompletarCodigo_PadronizaCodigoJaDigitado(string digitado, string esperado)
    {
        Assert.Equal(esperado, SiglaService.CompletarCodigo(digitado, null, Projetos));
    }

    [Theory]
    [InlineData("Planejar treinamento")]
    [InlineData("xyz-1 - sigla desconhecida")]
    [InlineData("2 reuniões com o cliente")]
    public void CompletarCodigo_SemProjetoOuSemCodigo_NaoAltera(string descricao)
    {
        Assert.Equal(descricao, SiglaService.CompletarCodigo(descricao, null, Projetos));
        Assert.Equal(descricao, SiglaService.CompletarCodigo(descricao, SemSigla, Projetos));
    }
}
