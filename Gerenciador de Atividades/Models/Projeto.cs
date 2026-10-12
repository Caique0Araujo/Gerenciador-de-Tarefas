namespace Gerenciador_de_Atividades.Models;

/// <summary>Projeto de um card de implementação (ex.: FalconSL), com sigla do Jira opcional (ex.: FSL).</summary>
public class Projeto
{
    /// <summary>Rótulo exibido para atividades sem projeto.</summary>
    public const string RotuloGeral = "Geral";

    public int Id { get; set; }

    public string Nome { get; set; } = string.Empty;

    /// <summary>Sigla do projeto no Jira (opcional, maiúsculas, única quando preenchida).</summary>
    public string? Sigla { get; set; }

    public string Cor { get; set; } = "#2563EB";

    public bool Ativo { get; set; } = true;

    public DateTime CriadoEm { get; set; }

    public DateTime AlteradoEm { get; set; }

    /// <summary>Texto curto da etiqueta: a sigla, ou o nome quando não houver sigla.</summary>
    public string Rotulo => string.IsNullOrWhiteSpace(Sigla) ? Nome : Sigla;
}
