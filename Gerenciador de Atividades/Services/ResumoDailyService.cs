using System.Text;
using Gerenciador_de_Atividades.Data.Repositorios;
using Gerenciador_de_Atividades.Helpers;
using Gerenciador_de_Atividades.Models;

namespace Gerenciador_de_Atividades.Services;

public sealed record OpcoesResumoDaily(
    DateOnly DataDaily,
    bool IncluirTempos = true,
    bool IncluirHoje = true,
    DateOnly? DiaResumidoForcado = null);

public sealed record ResultadoResumoDaily(
    string Texto,
    DateOnly DiaResumido,
    int QuantidadeGrupos,
    int TotalSegundos,
    DateOnly? UltimoDiaComLancamentos);

public interface IResumoDailyService
{
    /// <summary>Dias da semana considerados úteis (configuração; padrão seg–sex).</summary>
    IReadOnlySet<DayOfWeek> DiasUteis();

    ResultadoResumoDaily Gerar(OpcoesResumoDaily opcoes);
}

/// <summary>
/// Gera o texto da daily: o que foi feito no dia útil anterior (agrupado e somado) e, opcionalmente, o que já foi lançado hoje.
/// </summary>
public class ResumoDailyService(
    IAtividadeRepositorio atividades,
    IAgrupamentoService agrupamento,
    IConfiguracaoRepositorio configuracoes) : IResumoDailyService
{
    public IReadOnlySet<DayOfWeek> DiasUteis() => LerDiasUteis(configuracoes.Obter(ChavesConfiguracao.DiasUteis));

    public ResultadoResumoDaily Gerar(OpcoesResumoDaily opcoes)
    {
        var dia = opcoes.DiaResumidoForcado ?? DiaUtilAnterior(opcoes.DataDaily, DiasUteis());
        var doDia = atividades.Listar(new FiltroAtividades { DataInicio = dia, DataFim = dia });
        var grupos = agrupamento.Agrupar(doDia);

        var texto = new StringBuilder();
        texto.Append(RotuloDia(dia, opcoes.DataDaily)).AppendLine(":");

        if (grupos.Count == 0)
        {
            texto.AppendLine("• (nenhuma atividade lançada)");
        }

        foreach (var grupo in grupos)
        {
            texto.Append("• ").Append(grupo.Rotulo);
            if (opcoes.IncluirTempos)
            {
                texto.Append(" (").Append(Tempo.FormatarHHMM(grupo.TotalSegundos)).Append(')');
            }

            texto.AppendLine();
        }

        if (opcoes.IncluirHoje && dia != opcoes.DataDaily)
        {
            var deHoje = agrupamento.Agrupar(atividades.Listar(new FiltroAtividades
            {
                DataInicio = opcoes.DataDaily,
                DataFim = opcoes.DataDaily,
            }));

            texto.AppendLine("Hoje:");
            if (deHoje.Count == 0)
            {
                texto.AppendLine("• ");
            }

            foreach (var grupo in deHoje)
            {
                texto.Append("• ").AppendLine(grupo.Rotulo);
            }
        }

        DateOnly? ultimoDia = grupos.Count == 0 ? atividades.UltimaDataComAtividades(dia) : null;

        return new ResultadoResumoDaily(
            texto.ToString().TrimEnd(),
            dia,
            grupos.Count,
            grupos.Sum(g => g.TotalSegundos),
            ultimoDia);
    }

    /// <summary>Dia útil imediatamente anterior à data da daily (segunda → sexta, com os dias úteis padrão).</summary>
    public static DateOnly DiaUtilAnterior(DateOnly dataDaily, IReadOnlySet<DayOfWeek> diasUteis)
    {
        var dia = dataDaily.AddDays(-1);
        if (diasUteis.Count == 0)
        {
            return dia;
        }

        for (var i = 0; i < 7 && !diasUteis.Contains(dia.DayOfWeek); i++)
        {
            dia = dia.AddDays(-1);
        }

        return dia;
    }

    /// <summary>"1,2,3,4,5" → seg a sex. Valor vazio/inválido → seg a sex.</summary>
    public static IReadOnlySet<DayOfWeek> LerDiasUteis(string? valor)
    {
        var dias = (valor ?? string.Empty)
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(v => int.TryParse(v, out var n) && n is >= 0 and <= 6 ? (DayOfWeek?)n : null)
            .Where(d => d is not null)
            .Select(d => d!.Value)
            .ToHashSet();

        return dias.Count > 0
            ? dias
            : new HashSet<DayOfWeek> { DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday, DayOfWeek.Friday };
    }

    /// <summary>"Ontem (sex, 09/10)" — "Ontem" é como a daily costuma chamar o último dia útil.</summary>
    private static string RotuloDia(DateOnly dia, DateOnly dataDaily)
    {
        var data = FormatoData.DiaEData(dia);
        var distancia = dataDaily.DayNumber - dia.DayNumber;
        return distancia <= 4 ? $"Ontem ({data})" : $"Em {data}";
    }
}
