namespace Gerenciador_de_Atividades.Helpers;

/// <summary>Regras do "copiar" da grade de atividades (botão 📋 nas células de Descrição e Minutos).</summary>
public static class CopiaListagem
{
    /// <summary>
    /// Itens a copiar quando o usuário clica no botão de uma linha: se ela faz parte de uma seleção com várias linhas,
    /// copia todas as selecionadas na ordem em que aparecem na grade; senão, só a linha clicada.
    /// </summary>
    public static IReadOnlyList<T> ItensParaCopiar<T>(T clicado, IReadOnlyCollection<T> selecionados, IEnumerable<T> ordemDaGrade)
        where T : class
    {
        if (selecionados.Count <= 1 || !selecionados.Contains(clicado))
        {
            return [clicado];
        }

        var conjunto = selecionados.ToHashSet();
        var itens = ordemDaGrade.Where(conjunto.Contains).ToList();
        return itens.Count > 0 ? itens : [clicado];
    }

    /// <summary>Um valor por linha (bom para colar numa planilha ou lista).</summary>
    public static string Montar(IEnumerable<string> valores) => string.Join(Environment.NewLine, valores);
}
