using Dapper;
using Gerenciador_de_Atividades.Models;

namespace Gerenciador_de_Atividades.Data.Repositorios;

public interface ITipoRepositorio
{
    List<TipoAtividade> Listar(bool incluirInativos = true);

    TipoAtividade? Obter(int id);

    int Inserir(TipoAtividade tipo);

    void Atualizar(TipoAtividade tipo);

    /// <summary>Grava a nova ordem de exibição (id → ordem).</summary>
    void AtualizarOrdem(IReadOnlyDictionary<int, int> ordemPorId);

    bool EmUso(int id);

    /// <summary>Exclui o tipo. Falha (chave estrangeira) se houver atividades vinculadas: use <see cref="EmUso"/> antes.</summary>
    void Excluir(int id);
}

public class TipoRepositorio(IBanco banco, TimeProvider relogio) : RepositorioBase(banco, relogio), ITipoRepositorio
{
    private const string Colunas = "Id, Nome, Cor, ExigeProjeto, Ativo, Ordem, CriadoEm, AlteradoEm";

    public List<TipoAtividade> Listar(bool incluirInativos = true)
    {
        using var conexao = AbrirConexao();
        var filtro = incluirInativos ? string.Empty : "WHERE Ativo = 1";
        return conexao.Query<TipoAtividade>($"SELECT {Colunas} FROM TipoAtividade {filtro} ORDER BY Ordem, Nome").ToList();
    }

    public TipoAtividade? Obter(int id)
    {
        using var conexao = AbrirConexao();
        return conexao.QuerySingleOrDefault<TipoAtividade>($"SELECT {Colunas} FROM TipoAtividade WHERE Id = @id", new { id });
    }

    public int Inserir(TipoAtividade tipo)
    {
        using var conexao = AbrirConexao();
        var agora = AgoraTexto();
        var id = conexao.ExecuteScalar<long>(
            """
            INSERT INTO TipoAtividade (Nome, Cor, ExigeProjeto, Ativo, Ordem, CriadoEm, AlteradoEm)
            VALUES (@Nome, @Cor, @ExigeProjeto, @Ativo, @Ordem, @Agora, @Agora);
            SELECT last_insert_rowid();
            """,
            new { tipo.Nome, tipo.Cor, tipo.ExigeProjeto, tipo.Ativo, tipo.Ordem, Agora = agora });
        tipo.Id = (int)id;
        return tipo.Id;
    }

    public void Atualizar(TipoAtividade tipo)
    {
        using var conexao = AbrirConexao();
        conexao.Execute(
            """
            UPDATE TipoAtividade
               SET Nome = @Nome, Cor = @Cor, ExigeProjeto = @ExigeProjeto, Ativo = @Ativo, Ordem = @Ordem, AlteradoEm = @Agora
             WHERE Id = @Id
            """,
            new { tipo.Id, tipo.Nome, tipo.Cor, tipo.ExigeProjeto, tipo.Ativo, tipo.Ordem, Agora = AgoraTexto() });
    }

    public void AtualizarOrdem(IReadOnlyDictionary<int, int> ordemPorId)
    {
        using var conexao = AbrirConexao();
        using var transacao = conexao.BeginTransaction();
        var agora = AgoraTexto();
        foreach (var (id, ordem) in ordemPorId)
        {
            conexao.Execute(
                "UPDATE TipoAtividade SET Ordem = @ordem, AlteradoEm = @agora WHERE Id = @id",
                new { id, ordem, agora },
                transacao);
        }

        transacao.Commit();
    }

    public bool EmUso(int id)
    {
        using var conexao = AbrirConexao();
        return conexao.ExecuteScalar<bool>("SELECT EXISTS (SELECT 1 FROM Atividade WHERE TipoId = @id)", new { id });
    }

    public void Excluir(int id)
    {
        using var conexao = AbrirConexao();
        conexao.Execute("DELETE FROM TipoAtividade WHERE Id = @id", new { id });
    }
}
