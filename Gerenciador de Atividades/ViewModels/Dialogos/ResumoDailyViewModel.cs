using Gerenciador_de_Atividades.Helpers;
using Gerenciador_de_Atividades.Services;

namespace Gerenciador_de_Atividades.ViewModels.Dialogos;

/// <summary>Diálogo do resumo da daily: escolhe a data, gera o texto (editável) e copia.</summary>
public partial class ResumoDailyViewModel : ObservableObject
{
    private readonly IResumoDailyService _servico;
    private DateOnly? _diaForcado;

    public ResumoDailyViewModel(IResumoDailyService servico, DateOnly hoje, bool incluirTempos = true, bool incluirHoje = true)
    {
        _servico = servico;
#pragma warning disable MVVMTK0034 // valores iniciais sem gerar o texto várias vezes
        _dataDaily = hoje.ToDateTime(TimeOnly.MinValue);
        _incluirTempos = incluirTempos;
        _incluirHoje = incluirHoje;
#pragma warning restore MVVMTK0034
        Gerar();
    }

    /// <summary>Dia da reunião (normalmente hoje). O resumo é do dia útil anterior a ele.</summary>
    [ObservableProperty]
    private DateTime? _dataDaily;

    [ObservableProperty]
    private bool _incluirTempos = true;

    [ObservableProperty]
    private bool _incluirHoje = true;

    [ObservableProperty]
    private string _texto = string.Empty;

    [ObservableProperty]
    private string _informacao = string.Empty;

    /// <summary>Texto do botão que pula para o último dia com lançamentos (quando o dia útil anterior está vazio).</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(PodeUsarUltimoDia))]
    private string? _sugestaoUltimoDia;

    public bool PodeUsarUltimoDia => SugestaoUltimoDia is not null;

    private DateOnly? _ultimoDiaComLancamentos;

    partial void OnDataDailyChanged(DateTime? value)
    {
        _diaForcado = null;
        Gerar();
    }

    partial void OnIncluirTemposChanged(bool value) => Gerar();

    partial void OnIncluirHojeChanged(bool value) => Gerar();

    [RelayCommand]
    private void UsarUltimoDia()
    {
        if (_ultimoDiaComLancamentos is { } dia)
        {
            _diaForcado = dia;
            Gerar();
        }
    }

    private void Gerar()
    {
        var dataDaily = DateOnly.FromDateTime(DataDaily ?? DateTime.Today);
        var resultado = _servico.Gerar(new OpcoesResumoDaily(dataDaily, IncluirTempos, IncluirHoje, _diaForcado));

        Texto = resultado.Texto;
        _ultimoDiaComLancamentos = resultado.UltimoDiaComLancamentos;

        var dia = FormatoData.DiaLongoEData(resultado.DiaResumido);
        Informacao = resultado.QuantidadeGrupos == 0
            ? $"Nenhuma atividade em {dia}."
            : $"Resumo de {dia} · {resultado.QuantidadeGrupos} {(resultado.QuantidadeGrupos == 1 ? "item" : "itens")} · {Tempo.FormatarHHMM(resultado.TotalSegundos)}";

        SugestaoUltimoDia = _ultimoDiaComLancamentos is { } ultimo
            ? $"Usar o último dia com lançamentos ({FormatoData.DiaEData(ultimo)})"
            : null;
    }
}
