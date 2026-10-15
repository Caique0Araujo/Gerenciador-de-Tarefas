using Gerenciador_de_Atividades.Data.Repositorios;
using Gerenciador_de_Atividades.Helpers;
using Gerenciador_de_Atividades.Models;

namespace Gerenciador_de_Atividades.Services.Planilha;

public enum EstadoRegistroPlanilha
{
    /// <summary>Registro em planilhas desligado nas Configurações.</summary>
    Desligado,

    /// <summary>O tipo da atividade não tem planilha.</summary>
    SemDestino,

    /// <summary>A planilha do tipo está com a configuração incompleta ou inválida.</summary>
    DestinoInvalido,

    Pronto,
}

/// <summary>Se a atividade (pelo tipo) pode ser registrada, para qual planilha e a dica para o botão.</summary>
public sealed record SituacaoRegistroPlanilha(EstadoRegistroPlanilha Estado, string Dica, DestinoPlanilha? Destino = null)
{
    public bool PodeEnviar => Estado == EstadoRegistroPlanilha.Pronto;
}

/// <summary>Resultado de "Registrar na planilha".</summary>
public sealed record ResultadoRegistroPlanilha(bool Sucesso, string Mensagem, int? Linha = null, bool MarcouRegistrada = false);

/// <summary>Registro de atividades em planilhas do Google Sheets, uma planilha por tipo (tarefa 37).</summary>
public interface IRegistroPlanilhaService
{
    /// <summary>Funcionalidade ligada nas Configurações.</summary>
    bool Ativo { get; }

    /// <summary>Situação de cada tipo de atividade (calcule uma vez por carga da listagem).</summary>
    IReadOnlyDictionary<int, SituacaoRegistroPlanilha> SituacoesPorTipo();

    /// <summary>Mensagem de erro da configuração do destino (com o token em texto), ou nulo se estiver pronta.</summary>
    string? ValidarDestino(DestinoPlanilha destino, string? token);

    /// <summary>Último envio de cada atividade.</summary>
    Dictionary<int, EnvioPlanilha> UltimosEnvios(IEnumerable<int> atividadeIds);

    /// <summary>Células que seriam enviadas para a atividade (prévia e envio).</summary>
    IReadOnlyList<CelulaPlanilha> MontarCelulas(ConfiguracaoMapeamento mapeamento, AtividadeDetalhe atividade);

    /// <summary>Envia a atividade (lida do banco na hora) para a planilha do seu tipo; no sucesso grava o envio e, se configurado, marca Registrada.</summary>
    Task<ResultadoRegistroPlanilha> RegistrarAsync(int atividadeId, CancellationToken cancelamento = default);

    /// <summary>Confere token e aba sem gravar nada; no sucesso, <see cref="ResultadoPlanilha.Linha"/> é a próxima linha livre.</summary>
    Task<ResultadoPlanilha> TestarAsync(DestinoPlanilha destino, string? token, CancellationToken cancelamento = default);
}

public class RegistroPlanilhaService(
    IDestinoPlanilhaRepositorio destinos,
    ITipoRepositorio tipos,
    IAtividadeRepositorio atividades,
    IConfiguracaoService configuracoes,
    IAgrupamentoService agrupamento,
    IPlanilhaService planilha,
    TimeProvider relogio) : IRegistroPlanilhaService
{
    public const string DicaConfigurar = "Configure em Configurações → Registro em planilhas.";

    public bool Ativo => configuracoes.RegistroPlanilhaAtivo;

    public IReadOnlyDictionary<int, SituacaoRegistroPlanilha> SituacoesPorTipo()
    {
        var resultado = new Dictionary<int, SituacaoRegistroPlanilha>();
        var listaTipos = tipos.Listar();

        if (!Ativo)
        {
            foreach (var tipo in listaTipos)
            {
                resultado[tipo.Id] = new SituacaoRegistroPlanilha(EstadoRegistroPlanilha.Desligado, "Registro em planilhas desligado. " + DicaConfigurar);
            }

            return resultado;
        }

        // Valida cada destino uma vez só (o token é lido com DPAPI).
        var situacaoPorDestino = destinos.Listar().ToDictionary(d => d.Id, d =>
        {
            var erro = ValidarDestino(d, TokenPlanilha.Desproteger(d.TokenProtegido));
            return erro is null
                ? new SituacaoRegistroPlanilha(EstadoRegistroPlanilha.Pronto, $"Registrar na planilha \"{d.Nome}\"", d)
                : new SituacaoRegistroPlanilha(EstadoRegistroPlanilha.DestinoInvalido, $"A planilha \"{d.Nome}\" está com a configuração incompleta: {erro}", d);
        });

        foreach (var tipo in listaTipos)
        {
            var destino = situacaoPorDestino.Values.FirstOrDefault(s => s.Destino!.TipoIds.Contains(tipo.Id));
            resultado[tipo.Id] = destino
                ?? new SituacaoRegistroPlanilha(EstadoRegistroPlanilha.SemDestino, $"O tipo \"{tipo.Nome}\" não tem planilha de registro. {DicaConfigurar}");
        }

        return resultado;
    }

    public string? ValidarDestino(DestinoPlanilha destino, string? token)
    {
        if (string.IsNullOrWhiteSpace(destino.Nome))
        {
            return "Informe o nome.";
        }

        var erroUrl = PlanilhaAppsScriptService.ValidarUrl(destino.UrlWebApp);
        if (erroUrl is not null)
        {
            return erroUrl;
        }

        if (string.IsNullOrWhiteSpace(token))
        {
            return "O token não está disponível. Gere um novo token e cole o script de novo na planilha.";
        }

        var erroMapeamento = MapeamentoPlanilha.Validar(destino.Mapeamento);
        return erroMapeamento is null ? null : $"Mapeamento: {erroMapeamento}";
    }

    public Dictionary<int, EnvioPlanilha> UltimosEnvios(IEnumerable<int> atividadeIds) => destinos.UltimosEnvios(atividadeIds);

    public IReadOnlyList<CelulaPlanilha> MontarCelulas(ConfiguracaoMapeamento mapeamento, AtividadeDetalhe atividade) =>
        MapeamentoPlanilha.Montar(mapeamento, atividade, agrupamento.ExtrairCodigo(atividade.Descricao), relogio.GetLocalNow().DateTime);

    public async Task<ResultadoRegistroPlanilha> RegistrarAsync(int atividadeId, CancellationToken cancelamento = default)
    {
        if (!Ativo)
        {
            return new(false, "O registro em planilhas está desligado. " + DicaConfigurar);
        }

        var atividade = atividades.Obter(atividadeId);
        if (atividade is null)
        {
            return new(false, "Esta atividade não existe mais.");
        }

        var destino = destinos.ObterPorTipo(atividade.TipoId);
        if (destino is null)
        {
            return new(false, $"O tipo \"{atividade.TipoNome}\" não tem planilha de registro. {DicaConfigurar}");
        }

        var token = TokenPlanilha.Desproteger(destino.TokenProtegido);
        var erro = ValidarDestino(destino, token);
        if (erro is not null)
        {
            return new(false, $"A planilha \"{destino.Nome}\" está com a configuração incompleta: {erro}");
        }

        IReadOnlyList<CelulaPlanilha> celulas;
        ConfiguracaoMapeamento mapeamento;
        try
        {
            mapeamento = MapeamentoPlanilha.Interpretar(destino.Mapeamento);
            celulas = MontarCelulas(mapeamento, atividade);
        }
        catch (FormatException ex)
        {
            return new(false, ex.Message);
        }

        var resultado = await planilha.EnviarAsync(
            new PedidoPlanilha(destino.UrlWebApp, token!, mapeamento.Aba, mapeamento.ColunaReferencia, celulas),
            cancelamento);

        if (!resultado.Sucesso)
        {
            Log.Aviso($"Registro da atividade {atividadeId} na planilha \"{destino.Nome}\" falhou: {resultado.Erro}");
            return new(false, resultado.Erro ?? "Não foi possível registrar na planilha.");
        }

        destinos.RegistrarEnvio(new EnvioPlanilha
        {
            AtividadeId = atividade.Id,
            DestinoNome = destino.Nome,
            Linha = resultado.Linha,
            EnviadoEm = relogio.GetLocalNow().DateTime,
        });

        var marcar = configuracoes.RegistroPlanilhaMarcaRegistrada && !atividade.Registrado;
        if (marcar)
        {
            atividades.DefinirRegistrado([atividade.Id], true);
        }

        Log.Info($"Atividade {atividadeId} registrada na planilha \"{destino.Nome}\" (linha {resultado.Linha}).");
        var linhaTexto = resultado.Linha is int linha ? $" (linha {linha})" : string.Empty;
        return new(true, $"Registrada na planilha \"{destino.Nome}\"{linhaTexto}.", resultado.Linha, marcar);
    }

    public async Task<ResultadoPlanilha> TestarAsync(DestinoPlanilha destino, string? token, CancellationToken cancelamento = default)
    {
        var erro = ValidarDestino(destino, token);
        if (erro is not null)
        {
            return ResultadoPlanilha.Falha(erro);
        }

        var mapeamento = MapeamentoPlanilha.Interpretar(destino.Mapeamento);
        return await planilha.EnviarAsync(
            new PedidoPlanilha(destino.UrlWebApp, token!, mapeamento.Aba, mapeamento.ColunaReferencia, [], Teste: true),
            cancelamento);
    }
}
