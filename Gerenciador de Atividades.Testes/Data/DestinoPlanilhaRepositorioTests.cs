using Gerenciador_de_Atividades.Data.Repositorios;
using Gerenciador_de_Atividades.Models;
using Gerenciador_de_Atividades.Testes.Infra;

namespace Gerenciador_de_Atividades.Testes.Data;

public class DestinoPlanilhaRepositorioTests : IDisposable
{
    private readonly BancoTemporario _bd = new();
    private readonly DestinoPlanilhaRepositorio _repo;
    private readonly TipoRepositorio _tipos;
    private readonly int _implementacao;
    private readonly int _melhorias;
    private readonly int _reunioes;

    public DestinoPlanilhaRepositorioTests()
    {
        _repo = new DestinoPlanilhaRepositorio(_bd.Banco, _bd.Relogio);
        _tipos = new TipoRepositorio(_bd.Banco, _bd.Relogio);
        var tipos = _tipos.Listar();
        _implementacao = tipos.Single(t => t.Nome == "Implementação").Id;
        _melhorias = tipos.Single(t => t.Nome == "Melhorias").Id;
        _reunioes = tipos.Single(t => t.Nome == "Reuniões").Id;
    }

    public void Dispose() => _bd.Dispose();

    private DestinoPlanilha Novo(string nome, params int[] tipos)
    {
        var destino = new DestinoPlanilha
        {
            Nome = nome,
            UrlWebApp = "https://script.google.com/macros/s/abc/exec",
            TokenProtegido = "protegido",
            Mapeamento = "{}",
            TipoIds = tipos.ToList(),
        };
        _repo.Inserir(destino);
        return destino;
    }

    [Fact]
    public void Inserir_EObter_ComTipos()
    {
        var destino = Novo("Horas", _implementacao, _melhorias);

        var salvo = _repo.Obter(destino.Id)!;
        Assert.Equal("Horas", salvo.Nome);
        Assert.Equal("https://script.google.com/macros/s/abc/exec", salvo.UrlWebApp);
        Assert.Equal("protegido", salvo.TokenProtegido);
        Assert.Equal(new[] { _implementacao, _melhorias }.Order(), salvo.TipoIds);
        Assert.Equal(destino.Id, _repo.ObterPorTipo(_melhorias)!.Id);
        Assert.Null(_repo.ObterPorTipo(_reunioes));
    }

    [Fact]
    public void TipoMarcadoEmOutroDestino_PassaParaONovo()
    {
        var horas = Novo("Horas", _implementacao, _reunioes);
        var reunioes = Novo("Reuniões", _reunioes);

        Assert.Equal(reunioes.Id, _repo.ObterPorTipo(_reunioes)!.Id);
        Assert.Equal(new[] { _implementacao }, _repo.Obter(horas.Id)!.TipoIds);
    }

    [Fact]
    public void Atualizar_SubstituiOsTipos()
    {
        var destino = Novo("Horas", _implementacao);
        destino.Nome = "Horas 2026";
        destino.TipoIds = [_melhorias];

        _repo.Atualizar(destino);

        var salvo = Assert.Single(_repo.Listar());
        Assert.Equal("Horas 2026", salvo.Nome);
        Assert.Equal(new[] { _melhorias }, salvo.TipoIds);
        Assert.Null(_repo.ObterPorTipo(_implementacao));
    }

    [Fact]
    public void Excluir_DeixaOsTiposSemPlanilha()
    {
        var destino = Novo("Horas", _implementacao);

        _repo.Excluir(destino.Id);

        Assert.Empty(_repo.Listar());
        Assert.Null(_repo.ObterPorTipo(_implementacao));
    }

    [Fact]
    public void ExcluirTipo_TiraODoDestino()
    {
        var tipo = _tipos.Inserir(new TipoAtividade { Nome = "Suporte" });
        var destino = Novo("Horas", _implementacao, tipo);

        _tipos.Excluir(tipo);

        Assert.Equal(new[] { _implementacao }, _repo.Obter(destino.Id)!.TipoIds);
    }

    [Fact]
    public void UltimosEnvios_TrazOMaisRecenteDeCadaAtividade()
    {
        _repo.RegistrarEnvio(new EnvioPlanilha { AtividadeId = 1, DestinoNome = "Horas", Linha = 10, EnviadoEm = new DateTime(2026, 10, 14, 9, 0, 0) });
        _repo.RegistrarEnvio(new EnvioPlanilha { AtividadeId = 1, DestinoNome = "Horas", Linha = 25, EnviadoEm = new DateTime(2026, 10, 15, 9, 0, 0) });
        _repo.RegistrarEnvio(new EnvioPlanilha { AtividadeId = 2, DestinoNome = "Reuniões", Linha = null, EnviadoEm = new DateTime(2026, 10, 15, 10, 0, 0) });

        var envios = _repo.UltimosEnvios([1, 2, 3]);

        Assert.Equal(2, envios.Count);
        Assert.Equal(25, envios[1].Linha);
        Assert.Equal(new DateTime(2026, 10, 15, 9, 0, 0), envios[1].EnviadoEm);
        Assert.Null(envios[2].Linha);
        Assert.Equal("Reuniões", envios[2].DestinoNome);
        Assert.Empty(_repo.UltimosEnvios([]));
    }
}
