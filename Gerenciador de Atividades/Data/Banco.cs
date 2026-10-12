using Microsoft.Data.Sqlite;

namespace Gerenciador_de_Atividades.Data;

public interface IBanco
{
    string CaminhoArquivo { get; }

    /// <summary>Abre uma nova conexão (sempre usar com <c>using</c>).</summary>
    SqliteConnection AbrirConexao();
}

/// <summary>
/// Fornece conexões com o banco SQLite local (arquivo único, chaves estrangeiras ativas).
/// </summary>
public class Banco : IBanco
{
    private readonly string _stringConexao;

    public Banco(string caminhoArquivo)
    {
        CaminhoArquivo = caminhoArquivo;

        var pasta = Path.GetDirectoryName(caminhoArquivo);
        if (!string.IsNullOrEmpty(pasta))
        {
            Directory.CreateDirectory(pasta);
        }

        _stringConexao = new SqliteConnectionStringBuilder
        {
            DataSource = caminhoArquivo,
            Mode = SqliteOpenMode.ReadWriteCreate,
            ForeignKeys = true,
        }.ToString();
    }

    public string CaminhoArquivo { get; }

    public SqliteConnection AbrirConexao()
    {
        var conexao = new SqliteConnection(_stringConexao);
        conexao.Open();
        return conexao;
    }
}
