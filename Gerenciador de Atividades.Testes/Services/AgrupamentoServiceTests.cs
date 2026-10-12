using Gerenciador_de_Atividades.Models;
using Gerenciador_de_Atividades.Services;

namespace Gerenciador_de_Atividades.Testes.Services;

public class AgrupamentoServiceTests
{
    private readonly AgrupamentoService _servico = new();

    private static AtividadeDetalhe A(string descricao, int? projeto = null, int segundos = 3600, DateOnly? data = null, int id = 0, bool registrado = false) => new()
    {
        Id = id,
        Descricao = descricao,
        ProjetoId = projeto,
        DuracaoSegundos = segundos,
        Data = data ?? new DateOnly(2026, 10, 12),
        Registrado = registrado,
    };

    [Fact]
    public void MesmoCodigo_ComTextosECaixasDiferentes_MesmaChave()
    {
        Assert.Equal(
            _servico.ObterChave(A("FSL-123 – Ajuste", 2)),
            _servico.ObterChave(A("fsl-123 - Testes", 2)));
    }

    [Fact]
    public void CodigosDiferentes_ChavesDiferentes()
    {
        Assert.NotEqual(_servico.ObterChave(A("FSL-123 – A")), _servico.ObterChave(A("FSL-1234 – A")));
    }

    [Fact]
    public void SemCodigo_IgnoraMaiusculasAcentosEEspacos()
    {
        Assert.Equal(
            _servico.ObterChave(A("Planejar treinamento")),
            _servico.ObterChave(A("  planejar   TREINAMENTO ")));
        Assert.Equal(
            _servico.ObterChave(A("Reunião de alinhamento")),
            _servico.ObterChave(A("reuniao de alinhamento")));
    }

    [Fact]
    public void SemCodigo_MesmaDescricaoEmProjetosDiferentes_ChavesDiferentes()
    {
        Assert.NotEqual(_servico.ObterChave(A("Code review", 1)), _servico.ObterChave(A("Code review", 2)));
        Assert.NotEqual(_servico.ObterChave(A("Code review", 1)), _servico.ObterChave(A("Code review")));
    }

    [Theory]
    [InlineData("fsl-123 - x", "FSL-123")]
    [InlineData("  EGW-7 texto", "EGW-7")]
    [InlineData("Planejar treinamento", null)]
    [InlineData("Revisar FSL-123", null)]
    public void ExtrairCodigo(string descricao, string? esperado)
    {
        Assert.Equal(esperado, _servico.ExtrairCodigo(descricao));
    }

    [Fact]
    public void Agrupar_SomaOrdenaEUsaADescricaoMaisRecenteComoRotulo()
    {
        var grupos = _servico.Agrupar(
        [
            A("FSL-123 – Ajuste login", 2, 3600, new DateOnly(2026, 10, 9), id: 1),
            A("fsl-123 - Testes", 2, 5400, new DateOnly(2026, 10, 12), id: 2, registrado: true),
            A("Daily", null, 900, id: 3),
            A("daily", null, 900, id: 4),
        ]);

        Assert.Equal(2, grupos.Count);
        var card = grupos[0];
        Assert.Equal("FSL-123", card.Codigo);
        Assert.Equal(9000, card.TotalSegundos);
        Assert.Equal(3600, card.PendenteSegundos);
        Assert.Equal(2, card.Quantidade);
        Assert.Equal("fsl-123 - Testes", card.Rotulo);
        Assert.Equal(new DateOnly(2026, 10, 9), card.PrimeiroDia);
        Assert.Equal(new DateOnly(2026, 10, 12), card.UltimoDia);
        Assert.Equal(1800, grupos[1].TotalSegundos);
    }

    [Fact]
    public void PadraoPersonalizado_EhRespeitado()
    {
        var servico = new AgrupamentoService(@"#\d+");

        Assert.Equal("#42", servico.ExtrairCodigo("#42 corrigir bug"));
        Assert.Null(servico.ExtrairCodigo("FSL-1 algo"));
    }

    [Fact]
    public void PadraoInvalido_UsaOPadrao()
    {
        var servico = new AgrupamentoService("([");

        Assert.Equal("FSL-1", servico.ExtrairCodigo("FSL-1 algo"));
        Assert.NotNull(AgrupamentoService.ValidarPadrao("(["));
        Assert.Null(AgrupamentoService.ValidarPadrao(AgrupamentoService.PadraoCodigoPadrao));
    }
}
