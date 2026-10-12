namespace Gerenciador_de_Atividades.Helpers;

/// <summary>
/// Caminhos de arquivos e pastas usados pela aplicação.
/// Todos os dados do usuário ficam em %LOCALAPPDATA%\GerenciadorAtividades.
/// </summary>
public static class CaminhosApp
{
    public static string PastaDados { get; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "GerenciadorAtividades");

    public static string PastaLogs => Path.Combine(PastaDados, "logs");

    public static string PastaBackups => Path.Combine(PastaDados, "Backups");

    public static string ArquivoBanco => Path.Combine(PastaDados, "atividades.db");

    public static string ArquivoEstadoJanela => Path.Combine(PastaDados, "janela.json");

    /// <summary>Garante que a pasta de dados exista.</summary>
    public static void CriarPastas()
    {
        Directory.CreateDirectory(PastaDados);
        Directory.CreateDirectory(PastaLogs);
    }
}
