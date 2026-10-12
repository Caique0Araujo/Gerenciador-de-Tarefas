namespace Gerenciador_de_Atividades.ViewModels.Dialogos;

/// <summary>Formulário de um campo só: nome do ciclo (novo, primeiro ciclo ou renomear).</summary>
public partial class NomeCicloFormViewModel(
    string titulo,
    string descricao,
    string nomeInicial,
    Func<string, string?> validar) : ObservableObject
{
    public string Titulo { get; } = titulo;

    public string Descricao { get; } = descricao;

    [ObservableProperty]
    private string _nome = nomeInicial;

    [ObservableProperty]
    private string? _erro;

    partial void OnNomeChanged(string value) => Erro = null;

    public bool Validar()
    {
        Erro = validar(Nome);
        return Erro is null;
    }
}
