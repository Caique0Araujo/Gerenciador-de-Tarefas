using Gerenciador_de_Atividades.Helpers;

namespace Gerenciador_de_Atividades.Models;

/// <summary>Ciclo com a quantidade de atividades e o tempo total investido.</summary>
public class CicloResumo : Ciclo
{
    public int QuantidadeAtividades { get; set; }

    public int TotalSegundos { get; set; }

    public string TotalFormatado => Tempo.FormatarHHMMSS(TotalSegundos);

    public string DescricaoQuantidade => QuantidadeAtividades switch
    {
        0 => "Nenhuma atividade",
        1 => "1 atividade",
        _ => $"{QuantidadeAtividades} atividades",
    };
}
