using Gerenciador_de_Atividades.Data.Repositorios;
using Gerenciador_de_Atividades.Helpers;
using Gerenciador_de_Atividades.Models;

namespace Gerenciador_de_Atividades.Services;

/// <summary>Linha do relatório por atividade (atividades agrupadas pela chave de agrupamento).</summary>
public sealed record LinhaRelatorioAtividade(
    string Chave,
    string Rotulo,
    string? Codigo,
    string ProjetoRotulo,
    int? ProjetoId,
    string TipoNome,
    int Quantidade,
    int TotalSegundos,
    int PendenteSegundos,
    DateOnly? PrimeiroDia,
    DateOnly? UltimoDia)
{
    public string TotalFormatado => Tempo.FormatarHHMMSS(TotalSegundos);

    public int TotalMinutos => Tempo.MinutosArredondados(TotalSegundos);

    public string PendenteFormatado => PendenteSegundos == 0 ? "—" : Tempo.FormatarHHMMSS(PendenteSegundos);

    /// <summary>"09/10", "09/10 a 14/10" ou "Sem data" (quando nenhum lançamento tem data, issue #10).</summary>
    public string Periodo => PrimeiroDia is null ? "Sem data"
        : PrimeiroDia == UltimoDia ? PrimeiroDia.Value.ToString("dd/MM", CultureInfo.InvariantCulture)
        : $"{PrimeiroDia:dd/MM} a {UltimoDia:dd/MM}";
}

/// <summary>Linha dos relatórios por projeto e por tipo.</summary>
public sealed record LinhaRelatorioCategoria(
    int? Id,
    string Nome,
    string Rotulo,
    string? Cor,
    int Quantidade,
    int TotalSegundos,
    int PendenteSegundos,
    double Percentual)
{
    public string TotalFormatado => Tempo.FormatarHHMMSS(TotalSegundos);

    public int TotalMinutos => Tempo.MinutosArredondados(TotalSegundos);

    public string PercentualFormatado => Percentual.ToString("P0", CultureInfo.GetCultureInfo("pt-BR"));
}

public sealed record Relatorio(
    IReadOnlyList<LinhaRelatorioAtividade> PorAtividade,
    IReadOnlyList<LinhaRelatorioCategoria> PorProjeto,
    IReadOnlyList<LinhaRelatorioCategoria> PorTipo,
    int Quantidade,
    int TotalSegundos,
    int PendenteSegundos,
    int DiasComLancamento);

public interface IRelatorioService
{
    Relatorio Gerar(FiltroAtividades filtro);
}

/// <summary>Totalizadores por atividade, projeto e tipo, respeitando os mesmos filtros da listagem.</summary>
public class RelatorioService(IAtividadeRepositorio atividades, IAgrupamentoService agrupamento) : IRelatorioService
{
    public Relatorio Gerar(FiltroAtividades filtro)
    {
        var lista = atividades.Listar(filtro);
        var total = lista.Sum(a => a.DuracaoSegundos);

        var porAtividade = agrupamento.Agrupar(lista)
            .Select(g =>
            {
                var recente = g.MaisRecente;
                return new LinhaRelatorioAtividade(
                    g.Chave,
                    g.Rotulo,
                    g.Codigo,
                    recente.ProjetoRotulo,
                    recente.ProjetoId,
                    recente.TipoNome,
                    g.Quantidade,
                    g.TotalSegundos,
                    g.PendenteSegundos,
                    g.PrimeiroDia,
                    g.UltimoDia);
            })
            .ToList();

        var porProjeto = lista
            .GroupBy(a => a.ProjetoId)
            .Select(g =>
            {
                var exemplo = g.First();
                return Categoria(
                    g.Key,
                    exemplo.ProjetoNome ?? Projeto.RotuloGeral,
                    exemplo.ProjetoRotulo,
                    exemplo.ProjetoCor,
                    g.ToList(),
                    total);
            })
            .OrderByDescending(l => l.TotalSegundos)
            .ToList();

        var porTipo = lista
            .GroupBy(a => a.TipoId)
            .Select(g =>
            {
                var exemplo = g.First();
                return Categoria(g.Key, exemplo.TipoNome, exemplo.TipoNome, exemplo.TipoCor, g.ToList(), total);
            })
            .OrderByDescending(l => l.TotalSegundos)
            .ToList();

        return new Relatorio(
            porAtividade,
            porProjeto,
            porTipo,
            lista.Count,
            total,
            lista.Where(a => !a.Registrado).Sum(a => a.DuracaoSegundos),
            lista.Where(a => a.Data is not null).Select(a => a.Data).Distinct().Count()); // "Sem data" não é um dia
    }

    private static LinhaRelatorioCategoria Categoria(
        int? id,
        string nome,
        string rotulo,
        string? cor,
        List<AtividadeDetalhe> itens,
        int totalGeral)
    {
        var soma = itens.Sum(a => a.DuracaoSegundos);
        return new LinhaRelatorioCategoria(
            id,
            nome,
            rotulo,
            cor,
            itens.Count,
            soma,
            itens.Where(a => !a.Registrado).Sum(a => a.DuracaoSegundos),
            totalGeral == 0 ? 0 : (double)soma / totalGeral);
    }
}
