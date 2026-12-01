using System.Text;
using System.Text.RegularExpressions;
using Gerenciador_de_Atividades.Data.Repositorios;
using Gerenciador_de_Atividades.Helpers;
using Gerenciador_de_Atividades.Models;

namespace Gerenciador_de_Atividades.Services;

/// <summary>Atividades que representam "a mesma coisa" (mesmo card, ou mesma descrição no mesmo projeto).</summary>
public sealed class GrupoAtividades
{
    public required string Chave { get; init; }

    /// <summary>Código do card (ex.: "FSL-123"), quando a descrição começa com um.</summary>
    public string? Codigo { get; init; }

    /// <summary>Texto para exibir: a descrição mais recente do grupo.</summary>
    public required string Rotulo { get; init; }

    public required IReadOnlyList<AtividadeDetalhe> Itens { get; init; }

    public int Quantidade => Itens.Count;

    public int TotalSegundos => Itens.Sum(a => a.DuracaoSegundos);

    public int PendenteSegundos => Itens.Where(a => !a.Registrado).Sum(a => a.DuracaoSegundos);

    /// <summary>Primeiro dia com data (nulo se todas estiverem sem data).</summary>
    public DateOnly? PrimeiroDia => Itens.Min(a => a.Data);

    public DateOnly? UltimoDia => Itens.Max(a => a.Data);

    /// <summary>Atividade mais recente do grupo (fonte do rótulo, projeto e tipo exibidos).</summary>
    public AtividadeDetalhe MaisRecente => Itens.MaxBy(a => (a.Data, a.Id))!;
}

public interface IAgrupamentoService
{
    /// <summary>Chave usada para somar atividades nos relatórios e na daily.</summary>
    string ObterChave(Atividade atividade);

    /// <summary>Agrupa as atividades pela chave, do maior tempo total para o menor.</summary>
    List<GrupoAtividades> Agrupar(IEnumerable<AtividadeDetalhe> atividades);

    /// <summary>Código do card no início da descrição, normalizado (ex.: "FSL-123"), ou nulo.</summary>
    string? ExtrairCodigo(string? descricao);

    /// <summary>Relê o padrão do código do card das configurações.</summary>
    void RecarregarPadrao();
}

/// <summary>
/// Regra 7 do CLAUDE.md: se a descrição começa com um código de card (padrão configurável, ex.: FSL-123),
/// a chave é o código; caso contrário, é a descrição normalizada (sem acentos, maiúsculas, espaços extras) + projeto.
/// </summary>
public partial class AgrupamentoService : IAgrupamentoService
{
    public const string PadraoCodigoPadrao = @"^([A-Za-z]+)-(\d+)";

    private readonly IConfiguracaoRepositorio? _configuracoes;
    private Regex _padrao;

    public AgrupamentoService(IConfiguracaoRepositorio configuracoes)
    {
        _configuracoes = configuracoes;
        _padrao = CriarPadrao(configuracoes.Obter(ChavesConfiguracao.PadraoCodigoCard));
    }

    /// <summary>Construtor para testes ou uso sem banco.</summary>
    public AgrupamentoService(string? padraoCodigo = null)
    {
        _padrao = CriarPadrao(padraoCodigo);
    }

    [GeneratedRegex(@"\s+")]
    private static partial Regex Espacos();

    public void RecarregarPadrao()
    {
        if (_configuracoes is not null)
        {
            _padrao = CriarPadrao(_configuracoes.Obter(ChavesConfiguracao.PadraoCodigoCard));
        }
    }

    public string ObterChave(Atividade atividade)
    {
        var codigo = ExtrairCodigo(atividade.Descricao);
        return codigo is not null
            ? $"CARD:{codigo}"
            : $"TXT:{Normalizar(atividade.Descricao)}|P:{atividade.ProjetoId?.ToString(CultureInfo.InvariantCulture) ?? "-"}";
    }

    public List<GrupoAtividades> Agrupar(IEnumerable<AtividadeDetalhe> atividades) =>
        atividades
            .GroupBy(ObterChave)
            .Select(g =>
            {
                var itens = g.ToList();
                var maisRecente = itens.MaxBy(a => (a.Data, a.Id))!;
                return new GrupoAtividades
                {
                    Chave = g.Key,
                    Codigo = ExtrairCodigo(maisRecente.Descricao),
                    Rotulo = Espacos().Replace(maisRecente.Descricao.Trim(), " "),
                    Itens = itens,
                };
            })
            .OrderByDescending(g => g.TotalSegundos)
            .ThenBy(g => g.Rotulo, StringComparer.CurrentCultureIgnoreCase)
            .ToList();

    /// <summary>Código do card normalizado (ex.: "fsl-123 - x" → "FSL-123"), ou nulo.</summary>
    public string? ExtrairCodigo(string? descricao)
    {
        if (string.IsNullOrWhiteSpace(descricao))
        {
            return null;
        }

        var correspondencia = _padrao.Match(descricao.Trim());
        return correspondencia.Success ? correspondencia.Value.Trim().ToUpperInvariant() : null;
    }

    /// <summary>Sem acentos, maiúsculas, espaços simples.</summary>
    public static string Normalizar(string? texto)
    {
        if (string.IsNullOrWhiteSpace(texto))
        {
            return string.Empty;
        }

        var semEspacos = Espacos().Replace(texto.Trim(), " ");
        var decomposto = semEspacos.Normalize(NormalizationForm.FormD);
        var resultado = new StringBuilder(decomposto.Length);
        foreach (var c in decomposto)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark)
            {
                resultado.Append(c);
            }
        }

        return resultado.ToString().Normalize(NormalizationForm.FormC).ToUpperInvariant();
    }

    /// <summary>Valida uma expressão regular de código de card. Retorna a mensagem de erro, ou nulo.</summary>
    public static string? ValidarPadrao(string? padrao)
    {
        if (string.IsNullOrWhiteSpace(padrao))
        {
            return "Informe a expressão regular.";
        }

        try
        {
            _ = new Regex(padrao, RegexOptions.None, TimeSpan.FromSeconds(1));
            return null;
        }
        catch (ArgumentException ex)
        {
            return $"Expressão inválida: {ex.Message}";
        }
    }

    private static Regex CriarPadrao(string? padrao)
    {
        if (ValidarPadrao(padrao) is not null)
        {
            if (!string.IsNullOrWhiteSpace(padrao))
            {
                Log.Aviso($"Padrão de código de card inválido nas configurações; usando o padrão. ({padrao})");
            }

            padrao = PadraoCodigoPadrao;
        }

        // Garante que o código seja procurado só no início da descrição.
        if (!padrao!.StartsWith('^'))
        {
            padrao = "^" + padrao;
        }

        return new Regex(padrao, RegexOptions.CultureInvariant, TimeSpan.FromSeconds(1));
    }
}
