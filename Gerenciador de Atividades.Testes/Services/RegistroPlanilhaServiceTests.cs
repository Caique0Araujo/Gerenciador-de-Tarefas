using Gerenciador_de_Atividades.Data.Repositorios;
using Gerenciador_de_Atividades.Models;
using Gerenciador_de_Atividades.Services;
using Gerenciador_de_Atividades.Services.Planilha;
using Gerenciador_de_Atividades.Testes.Infra;

namespace Gerenciador_de_Atividades.Testes.Services;

public class RegistroPlanilhaServiceTests : IDisposable
{
    private const string Url = "https://script.google.com/macros/s/AKfycbx/exec";

    private const string Mapeamento = """
        {
          "aba": "Lançamentos",
          "fixos": { "Responsavel": "Caique" },
          "colunas": [
            { "valor": "{Data}", "tipo": "data" },
            { "valor": "{Responsavel}" },
            { "valor": "{Descricao}" },
            { "valor": "{Minutos}", "tipo": "numero" }
          ]
        }
        """;

    private readonly BancoTemporario _bd = new();
    private readonly PlanilhaFalsa _planilha = new();
    private readonly DestinoPlanilhaRepositorio _destinos;
    private readonly AtividadeRepositorio _atividades;
    private readonly ConfiguracaoService _configuracoes;
    private readonly RegistroPlanilhaService _servico;
    private readonly int _implementacao;
    private readonly int _reunioes;
    private readonly int _outros;
    private readonly int _ciclo;
    private readonly int _fsl;

    public RegistroPlanilhaServiceTests()
    {
        var tipos = new TipoRepositorio(_bd.Banco, _bd.Relogio);
        var configuracaoRepositorio = new ConfiguracaoRepositorio(_bd.Banco, _bd.Relogio);
        _destinos = new DestinoPlanilhaRepositorio(_bd.Banco, _bd.Relogio);
        _atividades = new AtividadeRepositorio(_bd.Banco, _bd.Relogio);
        _configuracoes = new ConfiguracaoService(configuracaoRepositorio);
        _servico = new RegistroPlanilhaService(
            _destinos,
            tipos,
            _atividades,
            _configuracoes,
            new AgrupamentoService(configuracaoRepositorio),
            _planilha,
            _bd.Relogio);

        var lista = tipos.Listar();
        _implementacao = lista.Single(t => t.Nome == "Implementação").Id;
        _reunioes = lista.Single(t => t.Nome == "Reuniões").Id;
        _outros = lista.Single(t => t.Nome == "Outros").Id;
        _ciclo = new CicloRepositorio(_bd.Banco, _bd.Relogio).Inserir(new Ciclo { Nome = "Sprint 43", Atual = true });
        _fsl = new ProjetoRepositorio(_bd.Banco, _bd.Relogio).ObterPorSigla("FSL")!.Id;

        _configuracoes.RegistroPlanilhaAtivo = true;
    }

    public void Dispose() => _bd.Dispose();

    private int NovaAtividade(int tipo, string descricao = "FSL-123 – Ajuste login", int segundos = 16320, int? projeto = null) =>
        _atividades.Inserir(new Atividade
        {
            Data = new DateOnly(2026, 10, 15),
            TipoId = tipo,
            ProjetoId = projeto,
            Descricao = descricao,
            DuracaoSegundos = segundos,
            CicloId = _ciclo,
        });

    private DestinoPlanilha NovoDestino(string nome, string? token = "segredo", string url = Url, string mapeamento = Mapeamento, params int[] tipos)
    {
        var destino = new DestinoPlanilha
        {
            Nome = nome,
            UrlWebApp = url,
            TokenProtegido = token is null ? null : TokenPlanilha.Proteger(token),
            Mapeamento = mapeamento,
            TipoIds = tipos.ToList(),
        };
        _destinos.Inserir(destino);
        return destino;
    }

    [Fact]
    public async Task Sucesso_EnviaParaAPlanilhaDoTipo_GravaEnvio_EMarcaRegistrada()
    {
        NovoDestino("Horas", tipos: [_implementacao]);
        NovoDestino("Reuniões", token: "outro", url: "https://script.google.com/macros/s/OUTRA/exec", tipos: [_reunioes]);
        var id = NovaAtividade(_implementacao, projeto: _fsl);
        _planilha.Resposta = ResultadoPlanilha.Ok(154);

        var resultado = await _servico.RegistrarAsync(id);

        Assert.True(resultado.Sucesso);
        Assert.Equal(154, resultado.Linha);
        Assert.True(resultado.MarcouRegistrada);
        Assert.Contains("linha 154", resultado.Mensagem);

        var pedido = Assert.Single(_planilha.Pedidos);
        Assert.Equal(Url, pedido.Url);
        Assert.Equal("segredo", pedido.Token);
        Assert.Equal("Lançamentos", pedido.Aba);
        Assert.Equal("A", pedido.ColunaReferencia);
        Assert.False(pedido.Teste);
        Assert.Equal(new object[] { "2026-10-15", "Caique", "FSL-123 – Ajuste login", 272m }, pedido.Celulas.Select(c => c.Valor));

        Assert.True(_atividades.Obter(id)!.Registrado);
        Assert.Equal(StatusAtividade.Concluida, _atividades.Obter(id)!.Status); // registrar conclui (tarefa 39)
        var envio = _servico.UltimosEnvios([id])[id];
        Assert.Equal("Horas", envio.DestinoNome);
        Assert.Equal(154, envio.Linha);
    }

    [Fact]
    public async Task TiposDiferentes_VaoParaPlanilhasDiferentes()
    {
        NovoDestino("Horas", tipos: [_implementacao]);
        NovoDestino("Reuniões", token: "outro", url: "https://script.google.com/macros/s/OUTRA/exec", tipos: [_reunioes]);
        var reuniao = NovaAtividade(_reunioes, "Daily");

        await _servico.RegistrarAsync(reuniao);

        var pedido = Assert.Single(_planilha.Pedidos);
        Assert.Equal("https://script.google.com/macros/s/OUTRA/exec", pedido.Url);
        Assert.Equal("outro", pedido.Token);
    }

    [Fact]
    public async Task Falha_NaoMarcaNemGravaEnvio()
    {
        NovoDestino("Horas", tipos: [_implementacao]);
        var id = NovaAtividade(_implementacao, projeto: _fsl);
        _planilha.Resposta = ResultadoPlanilha.Falha("A aba \"X\" não existe na planilha.");

        var resultado = await _servico.RegistrarAsync(id);

        Assert.False(resultado.Sucesso);
        Assert.Contains("não existe", resultado.Mensagem);
        Assert.False(_atividades.Obter(id)!.Registrado);
        Assert.Empty(_servico.UltimosEnvios([id]));
    }

    [Fact]
    public async Task OpcaoDesligada_NaoMarcaRegistrada()
    {
        _configuracoes.RegistroPlanilhaMarcaRegistrada = false;
        NovoDestino("Horas", tipos: [_implementacao]);
        var id = NovaAtividade(_implementacao, projeto: _fsl);

        var resultado = await _servico.RegistrarAsync(id);

        Assert.True(resultado.Sucesso);
        Assert.False(resultado.MarcouRegistrada);
        Assert.False(_atividades.Obter(id)!.Registrado);
    }

    [Fact]
    public async Task TipoSemPlanilha_OuFuncionalidadeDesligada_NaoEnvia()
    {
        NovoDestino("Horas", tipos: [_implementacao]);
        var outros = NovaAtividade(_outros, "Organizar e-mails");

        var semDestino = await _servico.RegistrarAsync(outros);
        Assert.False(semDestino.Sucesso);
        Assert.Contains("Outros", semDestino.Mensagem);

        _configuracoes.RegistroPlanilhaAtivo = false;
        var desligado = await _servico.RegistrarAsync(NovaAtividade(_implementacao, projeto: _fsl));
        Assert.False(desligado.Sucesso);

        Assert.Empty(_planilha.Pedidos);
    }

    [Fact]
    public void Situacoes_PorTipo()
    {
        NovoDestino("Horas", tipos: [_implementacao]);
        NovoDestino("Quebrada", url: "https://exemplo.com", tipos: [_reunioes]);

        var situacoes = _servico.SituacoesPorTipo();

        Assert.Equal(EstadoRegistroPlanilha.Pronto, situacoes[_implementacao].Estado);
        Assert.Equal("Horas", situacoes[_implementacao].Destino!.Nome);
        Assert.Equal(EstadoRegistroPlanilha.DestinoInvalido, situacoes[_reunioes].Estado);
        Assert.Contains("Quebrada", situacoes[_reunioes].Dica);
        Assert.Equal(EstadoRegistroPlanilha.SemDestino, situacoes[_outros].Estado);

        _configuracoes.RegistroPlanilhaAtivo = false;
        Assert.All(_servico.SituacoesPorTipo().Values, s => Assert.Equal(EstadoRegistroPlanilha.Desligado, s.Estado));
    }

    [Fact]
    public void ValidarDestino()
    {
        var destino = new DestinoPlanilha { Nome = "Horas", UrlWebApp = Url, Mapeamento = Mapeamento };

        Assert.Null(_servico.ValidarDestino(destino, "segredo"));
        Assert.Contains("token", _servico.ValidarDestino(destino, null));
        Assert.NotNull(_servico.ValidarDestino(new DestinoPlanilha { Nome = "", UrlWebApp = Url, Mapeamento = Mapeamento }, "s"));
        Assert.Contains("URL", _servico.ValidarDestino(new DestinoPlanilha { Nome = "H", UrlWebApp = "https://x", Mapeamento = Mapeamento }, "s"));
        Assert.StartsWith("Mapeamento:", _servico.ValidarDestino(new DestinoPlanilha { Nome = "H", UrlWebApp = Url, Mapeamento = "{" }, "s"));
    }

    [Fact]
    public async Task ColunaDeReferenciaVazia_NaoEnvia()
    {
        const string mapeamentoPorCodigo = """{ "aba": "A", "colunas": [ { "valor": "{CodigoCard}" }, { "valor": "{Descricao}" } ] }""";
        NovoDestino("Horas", mapeamento: mapeamentoPorCodigo, tipos: [_reunioes]);
        var semCodigo = NovaAtividade(_reunioes, "Daily");

        var resultado = await _servico.RegistrarAsync(semCodigo);

        Assert.False(resultado.Sucesso);
        Assert.Contains("referência", resultado.Mensagem);
        Assert.Empty(_planilha.Pedidos);
    }

    [Fact]
    public async Task Agora_UsaAHoraDoEnvio()
    {
        const string formulario = """{ "aba": "Respostas", "colunas": [ { "valor": "{Agora}", "tipo": "datahora" }, { "valor": "{Descricao}" } ] }""";
        NovoDestino("Form", mapeamento: formulario, tipos: [_reunioes]);

        await _servico.RegistrarAsync(NovaAtividade(_reunioes, "Daily"));

        var pedido = Assert.Single(_planilha.Pedidos);
        Assert.Equal("A", pedido.ColunaReferencia);
        Assert.Equal(new CelulaPlanilha("A", "2026-10-12T09:30:00", TipoCelula.DataHora), pedido.Celulas[0]); // relógio fixo do teste
    }

    [Fact]
    public async Task Testar_MandaPedidoDeTeste_SemCelulas()
    {
        var destino = new DestinoPlanilha { Nome = "Horas", UrlWebApp = Url, Mapeamento = Mapeamento };
        _planilha.Resposta = ResultadoPlanilha.Ok(42);

        var resultado = await _servico.TestarAsync(destino, "segredo");

        Assert.True(resultado.Sucesso);
        Assert.Equal(42, resultado.Linha);
        var pedido = Assert.Single(_planilha.Pedidos);
        Assert.True(pedido.Teste);
        Assert.Empty(pedido.Celulas);
    }

    private sealed class PlanilhaFalsa : IPlanilhaService
    {
        public List<PedidoPlanilha> Pedidos { get; } = [];

        public ResultadoPlanilha Resposta { get; set; } = ResultadoPlanilha.Ok(2);

        public Task<ResultadoPlanilha> EnviarAsync(PedidoPlanilha pedido, CancellationToken cancelamento = default)
        {
            Pedidos.Add(pedido);
            return Task.FromResult(Resposta);
        }
    }
}
