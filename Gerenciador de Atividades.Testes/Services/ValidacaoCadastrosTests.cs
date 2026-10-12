using Gerenciador_de_Atividades.Models;
using Gerenciador_de_Atividades.Services;

namespace Gerenciador_de_Atividades.Testes.Services;

public class ValidacaoCadastrosTests
{
    private static readonly List<TipoAtividade> Tipos =
    [
        new() { Id = 1, Nome = "Implementação" },
        new() { Id = 2, Nome = "Reuniões" },
    ];

    private static readonly List<Projeto> Projetos =
    [
        new() { Id = 1, Nome = "FalconSL", Sigla = "FSL" },
        new() { Id = 2, Nome = "Interno", Sigla = null },
    ];

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Tipo_NomeVazio_EhInvalido(string? nome)
    {
        Assert.NotNull(ValidacaoCadastros.ValidarTipo(nome, Tipos, null));
    }

    [Fact]
    public void Tipo_NomeRepetido_IgnorandoMaiusculas_EhInvalido()
    {
        Assert.Contains("Já existe", ValidacaoCadastros.ValidarTipo("  reuniões ", Tipos, null));
    }

    [Fact]
    public void Tipo_EditarMantendoOMesmoNome_EhValido()
    {
        Assert.Null(ValidacaoCadastros.ValidarTipo("Reuniões", Tipos, idAtual: 2));
    }

    [Fact]
    public void Tipo_NomeMuitoLongo_EhInvalido()
    {
        Assert.NotNull(ValidacaoCadastros.ValidarTipo(new string('a', 51), Tipos, null));
    }

    [Fact]
    public void Projeto_SemSigla_EhValido()
    {
        Assert.Null(ValidacaoCadastros.ValidarProjeto("Eagle Gestão", null, Projetos, null));
        Assert.Null(ValidacaoCadastros.ValidarProjeto("Eagle Gestão", "  ", Projetos, null));
    }

    [Fact]
    public void Projeto_SiglaRepetida_InformaQuemUsa()
    {
        var erro = ValidacaoCadastros.ValidarProjeto("Outro", "fsl", Projetos, null);

        Assert.NotNull(erro);
        Assert.Contains("FalconSL", erro);
    }

    [Fact]
    public void Projeto_EditarMantendoAMesmaSigla_EhValido()
    {
        Assert.Null(ValidacaoCadastros.ValidarProjeto("FalconSL", "FSL", Projetos, idAtual: 1));
    }

    [Theory]
    [InlineData("FS-L")]
    [InlineData("SÃO")]
    [InlineData("F.S")]
    [InlineData("ABCDEFGHIJK")]
    public void Projeto_SiglaComFormatoInvalido(string sigla)
    {
        Assert.NotNull(ValidacaoCadastros.ValidarProjeto("Novo", sigla, Projetos, null));
    }

    [Theory]
    [InlineData("EG")]
    [InlineData("egw")]
    [InlineData("SGI2")]
    public void Projeto_SiglaValida(string sigla)
    {
        Assert.Null(ValidacaoCadastros.ValidarProjeto("Novo", sigla, Projetos, null));
    }

    [Fact]
    public void Projeto_NomeRepetido_EhInvalido()
    {
        Assert.NotNull(ValidacaoCadastros.ValidarProjeto("falconsl", null, Projetos, null));
    }

    [Fact]
    public void Ciclo_NomeVazioOuRepetido_EhInvalido()
    {
        var ciclos = new List<Ciclo> { new() { Id = 1, Nome = "Sprint 42" } };

        Assert.NotNull(ValidacaoCadastros.ValidarNomeCiclo("", ciclos, null));
        Assert.NotNull(ValidacaoCadastros.ValidarNomeCiclo("sprint 42", ciclos, null));
        Assert.Null(ValidacaoCadastros.ValidarNomeCiclo("Sprint 42", ciclos, idAtual: 1));
        Assert.Null(ValidacaoCadastros.ValidarNomeCiclo("Sprint 43", ciclos, null));
    }
}
