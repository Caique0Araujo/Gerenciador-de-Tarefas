using CommunityToolkit.Mvvm.Messaging;
using Gerenciador_de_Atividades.Data.Repositorios;
using Gerenciador_de_Atividades.Models;
using Gerenciador_de_Atividades.Services;
using Gerenciador_de_Atividades.Testes.Infra;

namespace Gerenciador_de_Atividades.Testes.Services;

public class CronometroServiceTests : IDisposable
{
    private readonly BancoTemporario _bd = new();
    private readonly WeakReferenceMessenger _mensageiro = new();
    private readonly AtividadeRepositorio _atividades;
    private readonly CronometroRepositorio _repositorio;
    private readonly CronometroService _cronometro;
    private readonly int _a1;
    private readonly int _a2;
    private int _alteracoesDeAtividades;

    public CronometroServiceTests()
    {
        _atividades = new AtividadeRepositorio(_bd.Banco, _bd.Relogio);
        _repositorio = new CronometroRepositorio(_bd.Banco, _bd.Relogio);
        _cronometro = new CronometroService(_repositorio, _atividades, _bd.Relogio, _mensageiro);
        _mensageiro.Register<AtividadesAlteradasMensagem>(this, (_, _) => _alteracoesDeAtividades++);

        var ciclo = new CicloService(new CicloRepositorio(_bd.Banco, _bd.Relogio), new WeakReferenceMessenger()).IniciarNovo("Sprint 1").Id;
        var tipo = new TipoRepositorio(_bd.Banco, _bd.Relogio).Listar().First(t => !t.ExigeProjeto).Id;
        _a1 = _atividades.Inserir(new Atividade { Data = new DateOnly(2026, 10, 12), TipoId = tipo, CicloId = ciclo, Descricao = "Daily", DuracaoSegundos = 600 });
        _a2 = _atividades.Inserir(new Atividade { Data = new DateOnly(2026, 10, 12), TipoId = tipo, CicloId = ciclo, Descricao = "Planning" });
    }

    public void Dispose() => _bd.Dispose();

    private void Avancar(TimeSpan tempo) => _bd.Relogio.Agora = _bd.Relogio.Agora.Add(tempo);

    [Fact]
    public void IniciarEPausar_SomaOTempoNaAtividade()
    {
        _cronometro.Iniciar(_a1);
        Avancar(TimeSpan.FromMinutes(25));

        Assert.True(_cronometro.Ativo);
        Assert.Equal(1500, _cronometro.SegundosDecorridos);
        Assert.Equal("Daily", _cronometro.Descricao);

        var somados = _cronometro.Pausar();

        Assert.Equal(1500, somados);
        Assert.False(_cronometro.Ativo);
        Assert.Equal(600 + 1500, _atividades.Obter(_a1)!.DuracaoSegundos);
        Assert.Null(_repositorio.Obter());
        Assert.Equal(1, _alteracoesDeAtividades);
    }

    [Fact]
    public void IniciarOutra_PausaASomaDaAnterior()
    {
        _cronometro.Iniciar(_a1);
        Avancar(TimeSpan.FromMinutes(10));

        _cronometro.Iniciar(_a2);
        Avancar(TimeSpan.FromMinutes(5));
        _cronometro.Pausar();

        Assert.Equal(600 + 600, _atividades.Obter(_a1)!.DuracaoSegundos);
        Assert.Equal(300, _atividades.Obter(_a2)!.DuracaoSegundos);
    }

    [Fact]
    public void FecharEReabrir_RecuperaOCronometro()
    {
        _cronometro.Iniciar(_a1);
        Avancar(TimeSpan.FromMinutes(40));

        // Simula o app reabrindo: nova instância lendo do banco.
        var reaberto = new CronometroService(_repositorio, _atividades, _bd.Relogio, _mensageiro);
        reaberto.Restaurar();

        Assert.True(reaberto.Ativo);
        Assert.Equal(_a1, reaberto.AtividadeId);
        Assert.Equal(2400, reaberto.SegundosDecorridos);

        reaberto.Pausar();
        Assert.Equal(600 + 2400, _atividades.Obter(_a1)!.DuracaoSegundos);
    }

    [Fact]
    public void PausarAte_ContaSoAteOHorarioInformado()
    {
        _cronometro.Iniciar(_a2); // 09:30
        Avancar(TimeSpan.FromHours(2));

        var somados = _cronometro.Pausar(somarTempo: true, ate: new DateTime(2026, 10, 12, 10, 0, 0));

        Assert.Equal(1800, somados);
        Assert.Equal(1800, _atividades.Obter(_a2)!.DuracaoSegundos);
    }

    [Fact]
    public void PausarAte_NuncaContaMaisQueODecorridoNemNegativo()
    {
        _cronometro.Iniciar(_a2);
        Avancar(TimeSpan.FromMinutes(10));
        Assert.Equal(600, _cronometro.Pausar(ate: new DateTime(2026, 10, 12, 18, 0, 0)));

        _cronometro.Iniciar(_a2);
        Assert.Equal(0, _cronometro.Pausar(ate: new DateTime(2026, 10, 12, 8, 0, 0)));
    }

    [Fact]
    public void PausarSemSomar_DescartaOTempo()
    {
        _cronometro.Iniciar(_a1);
        Avancar(TimeSpan.FromHours(3));

        Assert.Equal(0, _cronometro.Pausar(somarTempo: false));
        Assert.Equal(600, _atividades.Obter(_a1)!.DuracaoSegundos);
    }

    [Fact]
    public void ExcluirAtividade_ApagaOCronometroGravado()
    {
        _cronometro.Iniciar(_a2);

        _atividades.Excluir([_a2]);

        Assert.Null(_repositorio.Obter());
        var reaberto = new CronometroService(_repositorio, _atividades, _bd.Relogio, _mensageiro);
        reaberto.Restaurar();
        Assert.False(reaberto.Ativo);
    }

    [Fact]
    public void DuracaoSuspeita_MuitasHoras()
    {
        _cronometro.Iniciar(_a1); // 09:30
        Avancar(TimeSpan.FromHours(9));
        Assert.False(_cronometro.DuracaoSuspeita(out _));

        Avancar(TimeSpan.FromHours(1)); // 10h, ainda no mesmo dia (19:30)
        Assert.True(_cronometro.DuracaoSuspeita(out var motivo));
        Assert.Contains("10:00:00", motivo);
    }

    [Fact]
    public void DuracaoSuspeita_PassouDaMeiaNoite()
    {
        _bd.Relogio.Agora = new DateTime(2026, 10, 12, 23, 50, 0);
        _cronometro.Iniciar(_a1);
        Avancar(TimeSpan.FromMinutes(20));

        Assert.True(_cronometro.DuracaoSuspeita(out var motivo));
        Assert.Contains("meia-noite", motivo);
    }

    [Fact]
    public void Alterado_DisparaAoIniciarEPausar()
    {
        var disparos = 0;
        _cronometro.Alterado += (_, _) => disparos++;

        _cronometro.Iniciar(_a1);
        _cronometro.Pausar();

        Assert.Equal(2, disparos);
    }

    [Fact]
    public void IniciarNaMesmaAtividade_NaoReinicia()
    {
        _cronometro.Iniciar(_a1);
        Avancar(TimeSpan.FromMinutes(5));

        _cronometro.Iniciar(_a1);

        Assert.Equal(300, _cronometro.SegundosDecorridos);
    }

    [Fact]
    public void AposPausar_LembraAUltimaAtividadeParaRetomar()
    {
        Assert.Null(_cronometro.UltimaAtividadeId);

        _cronometro.Iniciar(_a2);
        Avancar(TimeSpan.FromMinutes(1));
        _cronometro.Pausar();

        Assert.Equal(_a2, _cronometro.UltimaAtividadeId);
        Assert.Equal("Planning", _cronometro.UltimaDescricao);
    }

    [Fact]
    public void Iniciar_MarcaExecutando_EPausarMantemOStatus()
    {
        Assert.Equal(StatusAtividade.AFazer, _atividades.Obter(_a2)!.Status);

        _cronometro.Iniciar(_a2);
        Assert.Equal(StatusAtividade.Executando, _atividades.Obter(_a2)!.Status);

        Avancar(TimeSpan.FromMinutes(5));
        _cronometro.Pausar();
        Assert.Equal(StatusAtividade.Executando, _atividades.Obter(_a2)!.Status);
    }

    [Fact]
    public void Iniciar_AtividadeConcluida_VoltaParaExecutando()
    {
        _atividades.DefinirStatus([_a1], StatusAtividade.Concluida);

        _cronometro.Iniciar(_a1);

        Assert.Equal(StatusAtividade.Executando, _atividades.Obter(_a1)!.Status);
    }
}
