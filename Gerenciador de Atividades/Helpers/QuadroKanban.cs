using Gerenciador_de_Atividades.Models;

namespace Gerenciador_de_Atividades.Helpers;

/// <summary>Coluna do quadro: o que ela representa (status ou dia) e os itens, na ordem de exibição.</summary>
public sealed record ColunaKanban<T>(
    string Chave,
    string Titulo,
    string? Subtitulo,
    StatusAtividade? Status,
    DateOnly? Data,
    bool EhHoje,
    IReadOnlyList<T> Itens)
{
    /// <summary>Coluna "Sem data" do quadro por dia (issue #10): soltar nela tira a data.</summary>
    public bool SemData { get; init; }

    /// <summary>Coluna que aceita soltar cartões (a coluna extra de fim de semana não tem uma data só).</summary>
    public bool AceitaSoltar => Status is not null || Data is not null || SemData;
}

/// <summary>
/// Montagem das colunas do quadro Kanban (tarefa 40), sem depender da interface (testável).
/// Os itens chegam na ordem da listagem (dia mais recente primeiro e, no dia, a ordem manual) e mantêm essa ordem.
/// </summary>
public static class QuadroKanban
{
    /// <summary>Segunda-feira da semana da data.</summary>
    public static DateOnly InicioDaSemana(DateOnly data) =>
        data.AddDays(-(((int)data.DayOfWeek + 6) % 7));

    /// <summary>"13/10 – 19/10".</summary>
    public static string TituloDaSemana(DateOnly inicio) =>
        $"{inicio:dd'/'MM} – {inicio.AddDays(6):dd'/'MM}";

    /// <summary>
    /// Colunas A fazer · Executando · Concluída. A coluna Concluída mostra só as atividades da semana de
    /// <paramref name="hoje"/> (seg–dom) e as sem data; as outras mostram tudo o que veio.
    /// </summary>
    public static IReadOnlyList<ColunaKanban<T>> PorStatus<T>(
        IEnumerable<T> itens,
        Func<T, StatusAtividade> status,
        Func<T, DateOnly?> data,
        DateOnly hoje)
    {
        var lista = itens.ToList();
        var inicio = InicioDaSemana(hoje);
        var fim = inicio.AddDays(6);

        return StatusAtividadeExtensoes.Todos.Select(s =>
        {
            var daColuna = lista.Where(i => status(i) == s);
            if (s == StatusAtividade.Concluida)
            {
                daColuna = daColuna.Where(i => data(i) is not DateOnly d || (d >= inicio && d <= fim));
            }

            return new ColunaKanban<T>(
                $"status:{(int)s}",
                s.Nome(),
                s == StatusAtividade.Concluida ? "esta semana" : null,
                s,
                null,
                false,
                daColuna.ToList());
        }).ToList();
    }

    /// <summary>
    /// Uma coluna por dia útil da semana que começa em <paramref name="inicioSemana"/> (segunda). Atividades em dias
    /// não úteis dessa semana vão para uma coluna extra "Fim de semana" (ou "Outros dias"), que só aparece se houver.
    /// As sem data vão para a coluna "Sem data", à esquerda, que também só aparece se houver (issue #10).
    /// Atividades fora da semana são ignoradas.
    /// </summary>
    public static IReadOnlyList<ColunaKanban<T>> PorDia<T>(
        IEnumerable<T> itens,
        Func<T, DateOnly?> dataOuNula,
        DateOnly inicioSemana,
        IReadOnlySet<DayOfWeek> diasUteis,
        DateOnly hoje)
    {
        var todos = itens.ToList();
        var semData = todos.Where(i => dataOuNula(i) is null).ToList();
        var lista = todos.Except(semData).ToList();
        DateOnly data(T item) => dataOuNula(item)!.Value;

        var dias = Enumerable.Range(0, 7).Select(inicioSemana.AddDays).ToList();
        var uteis = diasUteis.Count == 0 ? dias.Take(5).ToList() : dias.Where(d => diasUteis.Contains(d.DayOfWeek)).ToList();
        var naoUteis = dias.Except(uteis).ToHashSet();

        var colunas = new List<ColunaKanban<T>>();
        if (semData.Count > 0)
        {
            colunas.Add(new ColunaKanban<T>("dia:semdata", "Sem data", "arraste para um dia", null, null, false, semData) { SemData = true });
        }

        colunas.AddRange(uteis.Select(dia => new ColunaKanban<T>(
            $"dia:{dia:yyyy-MM-dd}",
            FormatoData.DiaEData(dia),
            dia == hoje ? "hoje" : null,
            null,
            dia,
            dia == hoje,
            lista.Where(i => data(i) == dia).ToList())));

        var extras = lista.Where(i => naoUteis.Contains(data(i))).ToList();
        if (extras.Count > 0)
        {
            var soFimDeSemana = naoUteis.All(d => d.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday);
            colunas.Add(new ColunaKanban<T>(
                "dia:extras",
                soFimDeSemana ? "Fim de semana" : "Outros dias",
                string.Join(", ", extras.Select(data).Distinct().Order().Select(FormatoData.DiaEData)),
                null,
                null,
                naoUteis.Contains(hoje) && extras.Any(i => data(i) == hoje),
                extras));
        }

        return colunas;
    }

    /// <summary>
    /// Nova ordem do dia ao soltar <paramref name="id"/> na posição <paramref name="indice"/> entre os cartões visíveis da
    /// coluna (<paramref name="visiveis"/>, sem o próprio cartão). Atividades escondidas por filtro mantêm a posição
    /// relativa. Nulo se nada mudar.
    /// </summary>
    public static List<int>? OrdemAoSoltar(IReadOnlyList<int> ordemDoDia, IReadOnlyList<int> visiveis, int id, int indice)
    {
        var outros = visiveis.Where(v => v != id).ToList();
        if (outros.Count == 0)
        {
            return null;
        }

        indice = Math.Clamp(indice, 0, outros.Count);
        return indice < outros.Count
            ? OrdemManual.Mover(ordemDoDia, id, outros[indice], depois: false)
            : OrdemManual.Mover(ordemDoDia, id, outros[^1], depois: true);
    }
}
