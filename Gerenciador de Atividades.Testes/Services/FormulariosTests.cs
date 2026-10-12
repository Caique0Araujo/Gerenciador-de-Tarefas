using Gerenciador_de_Atividades.Models;
using Gerenciador_de_Atividades.ViewModels.Dialogos;

namespace Gerenciador_de_Atividades.Testes.Services;

public class FormulariosTests
{
    [Fact]
    public void TipoNovo_SugereCorAindaNaoUsada()
    {
        var existentes = new List<TipoAtividade> { new() { Id = 1, Nome = "A", Cor = PaletaCores.Cores[0] } };

        var formulario = new TipoFormViewModel(null, existentes, emUso: false);

        Assert.Equal(PaletaCores.Cores[1], formulario.Cor);
        Assert.True(formulario.Ativo);
    }

    [Fact]
    public void Tipo_AvisoExigeProjeto_SoQuandoEmUsoEMudou()
    {
        var original = new TipoAtividade { Id = 1, Nome = "Melhorias", ExigeProjeto = false };

        var emUso = new TipoFormViewModel(original, [original], emUso: true);
        Assert.False(emUso.MostrarAvisoExigeProjeto);
        emUso.ExigeProjeto = true;
        Assert.True(emUso.MostrarAvisoExigeProjeto);

        var semUso = new TipoFormViewModel(original, [original], emUso: false) { ExigeProjeto = true };
        Assert.False(semUso.MostrarAvisoExigeProjeto);
    }

    [Fact]
    public void Tipo_ValidarECriarResultado()
    {
        var formulario = new TipoFormViewModel(null, [], emUso: false) { Nome = "  " };
        Assert.False(formulario.Validar());
        Assert.NotNull(formulario.Erro);

        formulario.Nome = " Estudo ";
        Assert.Null(formulario.Erro); // erro some ao digitar
        Assert.True(formulario.Validar());
        Assert.Equal("Estudo", formulario.CriarResultado().Nome);
    }

    [Fact]
    public void Projeto_CriarResultado_NormalizaSigla()
    {
        var formulario = new ProjetoFormViewModel(null, [], emUso: false) { Nome = "Novo", Sigla = " nv " };

        Assert.True(formulario.Validar());
        Assert.Equal("NV", formulario.CriarResultado().Sigla);
    }

    [Fact]
    public void Projeto_SemSigla_ResultadoComSiglaNula()
    {
        var formulario = new ProjetoFormViewModel(null, [], emUso: false) { Nome = "Interno", Sigla = "" };

        Assert.True(formulario.Validar());
        Assert.Null(formulario.CriarResultado().Sigla);
    }

    [Fact]
    public void Projeto_AvisoSigla_QuandoEmUsoETrocouSigla()
    {
        var original = new Projeto { Id = 1, Nome = "FalconSL", Sigla = "FSL" };
        var formulario = new ProjetoFormViewModel(original, [original], emUso: true);

        Assert.False(formulario.MostrarAvisoSigla);
        formulario.Sigla = "fsl";
        Assert.False(formulario.MostrarAvisoSigla);
        formulario.Sigla = "FAL";
        Assert.True(formulario.MostrarAvisoSigla);
    }
}
