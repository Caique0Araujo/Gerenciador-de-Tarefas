namespace Gerenciador_de_Atividades.Models;

/// <summary>Agrupador de atividades (equivalente à sprint). Não tem datas; exatamente um é o atual.</summary>
public class Ciclo
{
    public int Id { get; set; }

    public string Nome { get; set; } = string.Empty;

    public bool Atual { get; set; }

    public DateTime CriadoEm { get; set; }
}
