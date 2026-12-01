namespace Gerenciador_de_Atividades.Models;

/// <summary>Critérios da listagem de atividades. Propriedades nulas/vazias não filtram.</summary>
public class FiltroAtividades
{
    /// <summary>Ciclo específico; nulo = todos os ciclos.</summary>
    public int? CicloId { get; set; }

    public DateOnly? DataInicio { get; set; }

    public DateOnly? DataFim { get; set; }

    /// <summary>Só as atividades sem data (issue #10). Ignora DataInicio/DataFim.</summary>
    public bool SomenteSemData { get; set; }

    /// <summary>Com período (DataInicio/DataFim), traz também as sem data (ex.: "sem data e hoje").</summary>
    public bool IncluirSemData { get; set; }

    public IReadOnlyCollection<int>? TipoIds { get; set; }

    public IReadOnlyCollection<int>? ProjetoIds { get; set; }

    /// <summary>Incluir atividades sem projeto ("Geral") no filtro de projetos.</summary>
    public bool IncluirGeral { get; set; }

    /// <summary>Nulo = todos; true = só registradas; false = só não registradas.</summary>
    public bool? Registrado { get; set; }

    /// <summary>Status aceitos; nulo/vazio = todos.</summary>
    public IReadOnlyCollection<StatusAtividade>? Status { get; set; }

    /// <summary>Busca em Descrição e Observações.</summary>
    public string? Texto { get; set; }

    /// <summary>Há filtro de projeto quando algum projeto ou "Geral" foi escolhido.</summary>
    public bool FiltraProjeto => ProjetoIds is { Count: > 0 } || IncluirGeral;
}
