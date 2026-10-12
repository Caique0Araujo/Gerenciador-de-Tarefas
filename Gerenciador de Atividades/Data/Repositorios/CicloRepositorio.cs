using Dapper;
using Gerenciador_de_Atividades.Models;

namespace Gerenciador_de_Atividades.Data.Repositorios;

public interface ICicloRepositorio
{
    /// <summary>Ciclos do mais recente para o mais antigo.</summary>
    List<Ciclo> Listar();

    /// <summary>Ciclos (mais recente primeiro) com quantidade de atividades e tempo total.</summary>
    List<CicloResumo> ListarResumo();

    Ciclo? Obter(int id);

    Ciclo? ObterAtual();

    /// <summary>Insere o ciclo; se <see cref="Ciclo.Atual"/> for verdadeiro, ele passa a ser o único atual.</summary>
    int Inserir(Ciclo ciclo);

    void Renomear(int id, string nome);

    /// <summary>Torna o ciclo o único atual.</summary>
    void DefinirAtual(int id);

    bool EmUso(int id);

    void Excluir(int id);
}

public class CicloRepositorio(IBanco banco, TimeProvider relogio) : RepositorioBase(banco, relogio), ICicloRepositorio
{
    private const string Colunas = "Id, Nome, Atual, CriadoEm";

    public List<Ciclo> Listar()
    {
        using var conexao = AbrirConexao();
        return conexao.Query<Ciclo>($"SELECT {Colunas} FROM Ciclo ORDER BY CriadoEm DESC, Id DESC").ToList();
    }

    public List<CicloResumo> ListarResumo()
    {
        using var conexao = AbrirConexao();
        return conexao.Query<CicloResumo>(
            """
            SELECT c.Id, c.Nome, c.Atual, c.CriadoEm,
                   COUNT(a.Id)                     AS QuantidadeAtividades,
                   IFNULL(SUM(a.DuracaoSegundos), 0) AS TotalSegundos
              FROM Ciclo c
              LEFT JOIN Atividade a ON a.CicloId = c.Id
             GROUP BY c.Id, c.Nome, c.Atual, c.CriadoEm
             ORDER BY c.CriadoEm DESC, c.Id DESC
            """).ToList();
    }

    public Ciclo? Obter(int id)
    {
        using var conexao = AbrirConexao();
        return conexao.QuerySingleOrDefault<Ciclo>($"SELECT {Colunas} FROM Ciclo WHERE Id = @id", new { id });
    }

    public Ciclo? ObterAtual()
    {
        using var conexao = AbrirConexao();
        return conexao.QuerySingleOrDefault<Ciclo>($"SELECT {Colunas} FROM Ciclo WHERE Atual = 1");
    }

    public int Inserir(Ciclo ciclo)
    {
        using var conexao = AbrirConexao();
        using var transacao = conexao.BeginTransaction();

        if (ciclo.Atual)
        {
            conexao.Execute("UPDATE Ciclo SET Atual = 0 WHERE Atual = 1", transaction: transacao);
        }

        var id = conexao.ExecuteScalar<long>(
            """
            INSERT INTO Ciclo (Nome, Atual, CriadoEm) VALUES (@Nome, @Atual, @Agora);
            SELECT last_insert_rowid();
            """,
            new { ciclo.Nome, ciclo.Atual, Agora = AgoraTexto() },
            transacao);

        transacao.Commit();
        ciclo.Id = (int)id;
        return ciclo.Id;
    }

    public void Renomear(int id, string nome)
    {
        using var conexao = AbrirConexao();
        conexao.Execute("UPDATE Ciclo SET Nome = @nome WHERE Id = @id", new { id, nome });
    }

    public void DefinirAtual(int id)
    {
        using var conexao = AbrirConexao();
        using var transacao = conexao.BeginTransaction();
        conexao.Execute("UPDATE Ciclo SET Atual = 0 WHERE Atual = 1 AND Id <> @id", new { id }, transacao);
        conexao.Execute("UPDATE Ciclo SET Atual = 1 WHERE Id = @id", new { id }, transacao);
        transacao.Commit();
    }

    public bool EmUso(int id)
    {
        using var conexao = AbrirConexao();
        return conexao.ExecuteScalar<bool>("SELECT EXISTS (SELECT 1 FROM Atividade WHERE CicloId = @id)", new { id });
    }

    public void Excluir(int id)
    {
        using var conexao = AbrirConexao();
        conexao.Execute("DELETE FROM Ciclo WHERE Id = @id", new { id });
    }
}
