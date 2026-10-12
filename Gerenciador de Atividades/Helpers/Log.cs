using System.Text;

namespace Gerenciador_de_Atividades.Helpers;

/// <summary>
/// Log simples em arquivo texto (um arquivo por dia em %LOCALAPPDATA%\GerenciadorAtividades\logs).
/// Nunca lança exceção: falhas ao gravar o log são ignoradas.
/// </summary>
public static class Log
{
    private static readonly object Trava = new();

    public static void Info(string mensagem) => Escrever("INFO", mensagem, null);

    public static void Aviso(string mensagem) => Escrever("AVISO", mensagem, null);

    public static void Erro(string mensagem, Exception? excecao = null) => Escrever("ERRO", mensagem, excecao);

    private static void Escrever(string nivel, string mensagem, Exception? excecao)
    {
        try
        {
            var agora = DateTime.Now;
            var texto = new StringBuilder()
                .Append(agora.ToString("yyyy-MM-dd HH:mm:ss.fff", CultureInfo.InvariantCulture))
                .Append(" [").Append(nivel).Append("] ")
                .AppendLine(mensagem);

            if (excecao is not null)
            {
                texto.AppendLine(excecao.ToString());
            }

            var arquivo = Path.Combine(CaminhosApp.PastaLogs, $"log_{agora:yyyyMMdd}.txt");

            lock (Trava)
            {
                Directory.CreateDirectory(CaminhosApp.PastaLogs);
                File.AppendAllText(arquivo, texto.ToString(), Encoding.UTF8);
            }
        }
        catch
        {
            // O log nunca deve derrubar a aplicação.
        }
    }
}
