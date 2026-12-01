namespace Gerenciador_de_Atividades.Services;

public enum Periodo
{
    Todos,
    SemData,
    Hoje,
    Ontem,
    EstaSemana,
    SemanaPassada,
    EsteMes,
    MesPassado,
    Personalizado,
}

/// <summary>Converte os atalhos de período em datas. Semana de segunda a domingo.</summary>
public static class PeriodoFiltro
{
    public static string Nome(Periodo periodo) => periodo switch
    {
        Periodo.Todos => "Qualquer data",
        Periodo.SemData => "Sem data",
        Periodo.Hoje => "Hoje",
        Periodo.Ontem => "Ontem",
        Periodo.EstaSemana => "Esta semana",
        Periodo.SemanaPassada => "Semana passada",
        Periodo.EsteMes => "Este mês",
        Periodo.MesPassado => "Mês passado",
        Periodo.Personalizado => "Personalizado...",
        _ => periodo.ToString(),
    };

    /// <summary>Datas inicial e final (inclusivas). Para "Todos", "Sem data" e "Personalizado" retorna nulos.</summary>
    public static (DateOnly? Inicio, DateOnly? Fim) Calcular(Periodo periodo, DateOnly hoje)
    {
        var inicioSemana = hoje.AddDays(-(((int)hoje.DayOfWeek + 6) % 7)); // segunda-feira
        var inicioMes = new DateOnly(hoje.Year, hoje.Month, 1);

        return periodo switch
        {
            Periodo.Hoje => (hoje, hoje),
            Periodo.Ontem => (hoje.AddDays(-1), hoje.AddDays(-1)),
            Periodo.EstaSemana => (inicioSemana, inicioSemana.AddDays(6)),
            Periodo.SemanaPassada => (inicioSemana.AddDays(-7), inicioSemana.AddDays(-1)),
            Periodo.EsteMes => (inicioMes, inicioMes.AddMonths(1).AddDays(-1)),
            Periodo.MesPassado => (inicioMes.AddMonths(-1), inicioMes.AddDays(-1)),
            _ => (null, null),
        };
    }
}
