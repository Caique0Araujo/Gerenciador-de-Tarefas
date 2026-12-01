namespace Gerenciador_de_Atividades.Models;

/// <summary>Registro de trabalho feito em um dia.</summary>
public class Atividade
{
    public int Id { get; set; }

    /// <summary>Dia em que foi (ou será) feita. Nulo = "Sem data": planejada, o dia é escolhido depois (issue #10).</summary>
    public DateOnly? Data { get; set; }

    public int TipoId { get; set; }

    /// <summary>Projeto (obrigatório só quando o tipo exige; vazio = "Geral").</summary>
    public int? ProjetoId { get; set; }

    public string Descricao { get; set; } = string.Empty;

    /// <summary>Única fonte da verdade do tempo. HH:MM:SS e minutos são derivados (ver Helpers/Tempo).</summary>
    public int DuracaoSegundos { get; set; }

    public int CicloId { get; set; }

    public bool Registrado { get; set; }

    public DateTime? DataRegistro { get; set; }

    public string? Observacoes { get; set; }

    /// <summary>Estimativa de tempo (opcional, só referência). Nulo = sem previsão.</summary>
    public int? TempoPrevistoSegundos { get; set; }

    /// <summary>Passo a passo opcional (tarefa 44). Vazio = sem subtarefas.</summary>
    public List<Subtarefa> Subtarefas { get; set; } = [];

    public StatusAtividade Status { get; set; } = StatusAtividade.AFazer;

    /// <summary>Posição dentro do dia (ordem manual/prioridade). Menor = mais acima.</summary>
    public int Ordem { get; set; }

    public DateTime CriadoEm { get; set; }

    public DateTime AlteradoEm { get; set; }
}

/// <summary>Atividade com os dados de tipo, projeto e ciclo já resolvidos (para listagens e relatórios).</summary>
public class AtividadeDetalhe : Atividade
{
    public string TipoNome { get; set; } = string.Empty;

    public string TipoCor { get; set; } = string.Empty;

    public string? ProjetoNome { get; set; }

    public string? ProjetoSigla { get; set; }

    public string? ProjetoCor { get; set; }

    public string CicloNome { get; set; } = string.Empty;

    /// <summary>Etiqueta do projeto: sigla, nome ou "Geral".</summary>
    public string ProjetoRotulo =>
        !string.IsNullOrWhiteSpace(ProjetoSigla) ? ProjetoSigla
        : !string.IsNullOrWhiteSpace(ProjetoNome) ? ProjetoNome
        : Projeto.RotuloGeral;
}
