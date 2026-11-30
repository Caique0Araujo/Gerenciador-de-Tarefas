namespace Gerenciador_de_Atividades.Models;

/// <summary>Chaves da tabela Configuracao.</summary>
public static class ChavesConfiguracao
{
    /// <summary>Sistema | Claro | Escuro.</summary>
    public const string Tema = "Tema";

    /// <summary>Dias úteis como números do DayOfWeek separados por vírgula (padrão "1,2,3,4,5" = seg–sex).</summary>
    public const string DiasUteis = "DiasUteis";

    /// <summary>Expressão regular do código do card no início da descrição.</summary>
    public const string PadraoCodigoCard = "PadraoCodigoCard";

    /// <summary>Resumo da daily: incluir tempos por padrão ("1"/"0").</summary>
    public const string ResumoIncluirTempos = "ResumoIncluirTempos";

    /// <summary>Resumo da daily: incluir a seção "Hoje" por padrão ("1"/"0").</summary>
    public const string ResumoIncluirHoje = "ResumoIncluirHoje";

    /// <summary>Fechar a janela mantém o app na bandeja do sistema ("1"/"0").</summary>
    public const string FecharParaBandeja = "FecharParaBandeja";

    /// <summary>Registro de atividades em planilhas do Google Sheets ligado ("1"/"0"; padrão desligado).</summary>
    public const string RegistroPlanilhaAtivo = "RegistroPlanilhaAtivo";

    /// <summary>Marcar a atividade como registrada quando o envio para a planilha der certo ("1"/"0"; padrão ligado).</summary>
    public const string RegistroPlanilhaMarcaRegistrada = "RegistroPlanilhaMarcaRegistrada";

    /// <summary>Visualização da tela de Atividades: Lista | Quadro (tarefa 40).</summary>
    public const string VisualizacaoAtividades = "VisualizacaoAtividades";

    /// <summary>Agrupamento do quadro Kanban: Status | Dia (tarefa 40).</summary>
    public const string AgrupamentoQuadro = "AgrupamentoQuadro";

    /// <summary>Filtros fixados na barra (os demais ficam no painel "Filtros"), separados por vírgula (tarefa 41).</summary>
    public const string FiltrosNaBarra = "FiltrosNaBarra";

    /// <summary>Hora limite do cronômetro ligada ("1"/"0"; padrão desligado) (tarefa 42).</summary>
    public const string HoraLimiteCronometroAtiva = "HoraLimiteCronometroAtiva";

    /// <summary>Hora limite do cronômetro, "HH:mm" (padrão "18:00").</summary>
    public const string HoraLimiteCronometro = "HoraLimiteCronometro";

    /// <summary>Perguntar antes de pausar na hora limite ("1"/"0"; padrão ligado). Desligado: pausa sozinho.</summary>
    public const string HoraLimiteCronometroPerguntar = "HoraLimiteCronometroPerguntar";
}
