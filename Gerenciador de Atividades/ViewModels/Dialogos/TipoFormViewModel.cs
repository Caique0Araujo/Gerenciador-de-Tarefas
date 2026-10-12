using Gerenciador_de_Atividades.Models;
using Gerenciador_de_Atividades.Services;

namespace Gerenciador_de_Atividades.ViewModels.Dialogos;

/// <summary>Formulário de criação/edição de tipo de atividade.</summary>
public partial class TipoFormViewModel : ObservableObject
{
    private readonly TipoAtividade? _original;
    private readonly IReadOnlyList<TipoAtividade> _existentes;
    private readonly bool _emUso;

    public TipoFormViewModel(TipoAtividade? original, IReadOnlyList<TipoAtividade> existentes, bool emUso)
    {
        _original = original;
        _existentes = existentes;
        _emUso = emUso;

        Nome = original?.Nome ?? string.Empty;
        Cor = original?.Cor ?? SugerirCor(existentes.Select(t => t.Cor));
        ExigeProjeto = original?.ExigeProjeto ?? false;
        Ativo = original?.Ativo ?? true;
    }

    public string Titulo => _original is null ? "Novo tipo" : "Editar tipo";

    public IReadOnlyList<string> Paleta => PaletaCores.Cores;

    [ObservableProperty]
    private string _nome = string.Empty;

    [ObservableProperty]
    private string _cor = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(MostrarAvisoExigeProjeto))]
    private bool _exigeProjeto;

    [ObservableProperty]
    private bool _ativo;

    [ObservableProperty]
    private string? _erro;

    /// <summary>Avisa que mudar "Exige projeto" não altera as atividades já lançadas.</summary>
    public bool MostrarAvisoExigeProjeto => _emUso && _original is not null && ExigeProjeto != _original.ExigeProjeto;

    partial void OnNomeChanged(string value) => Erro = null;

    public bool Validar()
    {
        Erro = ValidacaoCadastros.ValidarTipo(Nome, _existentes, _original?.Id);
        return Erro is null;
    }

    public TipoAtividade CriarResultado() => new()
    {
        Id = _original?.Id ?? 0,
        Nome = Nome.Trim(),
        Cor = Cor,
        ExigeProjeto = ExigeProjeto,
        Ativo = Ativo,
        Ordem = _original?.Ordem ?? 0,
        CriadoEm = _original?.CriadoEm ?? default,
    };

    /// <summary>Primeira cor da paleta ainda não usada (ou cinza).</summary>
    internal static string SugerirCor(IEnumerable<string> usadas)
    {
        var emUso = usadas.ToHashSet(StringComparer.OrdinalIgnoreCase);
        return PaletaCores.Cores.FirstOrDefault(c => !emUso.Contains(c)) ?? PaletaCores.Cores[^1];
    }
}
