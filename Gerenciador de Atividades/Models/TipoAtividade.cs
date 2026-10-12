namespace Gerenciador_de_Atividades.Models;

/// <summary>Categoria da atividade (ex.: Implementação, Reuniões). Cadastrada pelo usuário.</summary>
public class TipoAtividade
{
    public int Id { get; set; }

    public string Nome { get; set; } = string.Empty;

    /// <summary>Cor em hexadecimal (#RRGGBB) usada na etiqueta da listagem.</summary>
    public string Cor { get; set; } = "#6B7280";

    /// <summary>Se verdadeiro, atividades deste tipo precisam de projeto; caso contrário ficam como "Geral".</summary>
    public bool ExigeProjeto { get; set; }

    public bool Ativo { get; set; } = true;

    public int Ordem { get; set; }

    public DateTime CriadoEm { get; set; }

    public DateTime AlteradoEm { get; set; }
}
