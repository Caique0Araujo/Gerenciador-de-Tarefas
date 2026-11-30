using System.Text.Json;

namespace Gerenciador_de_Atividades.Models;

/// <summary>Etapa (passo a passo) opcional de uma atividade. Gravada como JSON na coluna Atividade.Subtarefas.</summary>
public partial class Subtarefa : ObservableObject
{
    [ObservableProperty]
    private string _texto = string.Empty;

    [ObservableProperty]
    private bool _concluida;

    public static List<Subtarefa> DeJson(string? json) =>
        string.IsNullOrWhiteSpace(json) ? [] : JsonSerializer.Deserialize<List<Subtarefa>>(json) ?? [];

    /// <summary>JSON das subtarefas preenchidas (texto aparado), ou nulo quando não houver nenhuma.</summary>
    public static string? ParaJson(IEnumerable<Subtarefa> subtarefas)
    {
        var validas = subtarefas
            .Where(s => !string.IsNullOrWhiteSpace(s.Texto))
            .Select(s => new Subtarefa { Texto = s.Texto.Trim(), Concluida = s.Concluida })
            .ToList();

        return validas.Count == 0 ? null : JsonSerializer.Serialize(validas);
    }
}
