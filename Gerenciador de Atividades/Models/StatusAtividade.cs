namespace Gerenciador_de_Atividades.Models;

/// <summary>Situação da atividade. Valores gravados no banco (não renumerar).</summary>
public enum StatusAtividade
{
    /// <summary>Planejada, ainda não iniciada (padrão de atividades criadas sem tempo).</summary>
    AFazer = 0,

    /// <summary>Em andamento: ligado automaticamente ao iniciar o cronômetro; pausar não muda.</summary>
    Executando = 1,

    /// <summary>Terminada (padrão de atividades criadas já com tempo).</summary>
    Concluida = 2,
}

public static class StatusAtividadeExtensoes
{
    public static string Nome(this StatusAtividade status) => status switch
    {
        StatusAtividade.AFazer => "A fazer",
        StatusAtividade.Executando => "Executando",
        StatusAtividade.Concluida => "Concluída",
        _ => status.ToString(),
    };

    /// <summary>Todos os status, na ordem de exibição.</summary>
    public static IReadOnlyList<StatusAtividade> Todos { get; } =
        [StatusAtividade.AFazer, StatusAtividade.Executando, StatusAtividade.Concluida];

    /// <summary>Status com o nome de exibição (para ComboBox: SelectedValuePath="Valor", DisplayMemberPath="Nome").</summary>
    public static IReadOnlyList<OpcaoStatus> Opcoes { get; } = Todos.Select(s => new OpcaoStatus(s, s.Nome())).ToList();
}

public sealed record OpcaoStatus(StatusAtividade Valor, string Nome);
