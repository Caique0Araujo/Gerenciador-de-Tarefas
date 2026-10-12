using Gerenciador_de_Atividades.Data.Repositorios;
using Gerenciador_de_Atividades.Models;
using Gerenciador_de_Atividades.Services;

namespace Gerenciador_de_Atividades.ViewModels.Dialogos;

/// <summary>Formulário de criação/edição de projeto.</summary>
public partial class ProjetoFormViewModel : ObservableObject
{
    private readonly Projeto? _original;
    private readonly IReadOnlyList<Projeto> _existentes;
    private readonly bool _emUso;

    public ProjetoFormViewModel(Projeto? original, IReadOnlyList<Projeto> existentes, bool emUso)
    {
        _original = original;
        _existentes = existentes;
        _emUso = emUso;

        Nome = original?.Nome ?? string.Empty;
        Sigla = original?.Sigla ?? string.Empty;
        Cor = original?.Cor ?? TipoFormViewModel.SugerirCor(existentes.Select(p => p.Cor));
        Ativo = original?.Ativo ?? true;
    }

    public string Titulo => _original is null ? "Novo projeto" : "Editar projeto";

    public IReadOnlyList<string> Paleta => PaletaCores.Cores;

    public int TamanhoMaximoSigla => ValidacaoCadastros.TamanhoMaximoSigla;

    [ObservableProperty]
    private string _nome = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(MostrarAvisoSigla))]
    private string _sigla = string.Empty;

    [ObservableProperty]
    private string _cor = string.Empty;

    [ObservableProperty]
    private bool _ativo;

    [ObservableProperty]
    private string? _erro;

    /// <summary>Avisa que trocar a sigla não altera descrições já lançadas (ex.: "FSL-123 – ...").</summary>
    public bool MostrarAvisoSigla =>
        _emUso && _original is not null
        && !string.Equals(ProjetoRepositorio.NormalizarSigla(Sigla), _original.Sigla, StringComparison.OrdinalIgnoreCase);

    partial void OnNomeChanged(string value) => Erro = null;

    partial void OnSiglaChanged(string value) => Erro = null;

    public bool Validar()
    {
        Erro = ValidacaoCadastros.ValidarProjeto(Nome, Sigla, _existentes, _original?.Id);
        return Erro is null;
    }

    public Projeto CriarResultado() => new()
    {
        Id = _original?.Id ?? 0,
        Nome = Nome.Trim(),
        Sigla = ProjetoRepositorio.NormalizarSigla(Sigla),
        Cor = Cor,
        Ativo = Ativo,
        CriadoEm = _original?.CriadoEm ?? default,
    };
}
