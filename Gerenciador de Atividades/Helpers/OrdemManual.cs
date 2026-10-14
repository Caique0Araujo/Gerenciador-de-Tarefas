namespace Gerenciador_de_Atividades.Helpers;

/// <summary>Cálculo da ordem manual (prioridade) das atividades dentro de um dia.</summary>
public static class OrdemManual
{
    /// <summary>
    /// Nova ordem do dia com <paramref name="id"/> colocado logo antes (ou depois) de <paramref name="vizinhoId"/>.
    /// O vizinho é a linha visível acima/abaixo — com filtros, pode haver atividades escondidas entre as duas,
    /// e elas mantêm a posição relativa. Retorna nulo se algum dos ids não estiver no dia ou se nada mudar.
    /// </summary>
    public static List<int>? Mover(IReadOnlyList<int> ordemDoDia, int id, int vizinhoId, bool depois)
    {
        if (id == vizinhoId || !ordemDoDia.Contains(id) || !ordemDoDia.Contains(vizinhoId))
        {
            return null;
        }

        var nova = ordemDoDia.Where(i => i != id).ToList();
        var posicao = nova.IndexOf(vizinhoId) + (depois ? 1 : 0);
        nova.Insert(posicao, id);

        return nova.SequenceEqual(ordemDoDia) ? null : nova;
    }
}
