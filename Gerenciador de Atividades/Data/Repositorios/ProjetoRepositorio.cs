using Dapper;
using Gerenciador_de_Atividades.Models;

namespace Gerenciador_de_Atividades.Data.Repositorios;

public interface IProjetoRepositorio
{
    List<Projeto> Listar(bool incluirInativos = true);

    Projeto? Obter(int id);

    /// <summary>Busca pela sigla (sem diferenciar maiúsculas).</summary>
    Projeto? ObterPorSigla(string sigla);

    int Inserir(Projeto projeto);

    void Atualizar(Projeto projeto);

    bool EmUso(int id);

    void Excluir(int id);
}

public class ProjetoRepositorio(IBanco banco, TimeProvider relogio) : RepositorioBase(banco, relogio), IProjetoRepositorio
{
    private const string Colunas = "Id, Nome, Sigla, Cor, Ativo, CriadoEm, AlteradoEm";

    public List<Projeto> Listar(bool incluirInativos = true)
    {
        using var conexao = AbrirConexao();
        var filtro = incluirInativos ? string.Empty : "WHERE Ativo = 1";
        return conexao.Query<Projeto>($"SELECT {Colunas} FROM Projeto {filtro} ORDER BY Nome").ToList();
    }

    public Projeto? Obter(int id)
    {
        using var conexao = AbrirConexao();
        return conexao.QuerySingleOrDefault<Projeto>($"SELECT {Colunas} FROM Projeto WHERE Id = @id", new { id });
    }

    public Projeto? ObterPorSigla(string sigla)
    {
        using var conexao = AbrirConexao();
        return conexao.QuerySingleOrDefault<Projeto>(
            $"SELECT {Colunas} FROM Projeto WHERE Sigla = @sigla",
            new { sigla = NormalizarSigla(sigla) });
    }

    public int Inserir(Projeto projeto)
    {
        projeto.Sigla = NormalizarSigla(projeto.Sigla);

        using var conexao = AbrirConexao();
        var id = conexao.ExecuteScalar<long>(
            """
            INSERT INTO Projeto (Nome, Sigla, Cor, Ativo, CriadoEm, AlteradoEm)
            VALUES (@Nome, @Sigla, @Cor, @Ativo, @Agora, @Agora);
            SELECT last_insert_rowid();
            """,
            new { projeto.Nome, projeto.Sigla, projeto.Cor, projeto.Ativo, Agora = AgoraTexto() });
        projeto.Id = (int)id;
        return projeto.Id;
    }

    public void Atualizar(Projeto projeto)
    {
        projeto.Sigla = NormalizarSigla(projeto.Sigla);

        using var conexao = AbrirConexao();
        conexao.Execute(
            """
            UPDATE Projeto
               SET Nome = @Nome, Sigla = @Sigla, Cor = @Cor, Ativo = @Ativo, AlteradoEm = @Agora
             WHERE Id = @Id
            """,
            new { projeto.Id, projeto.Nome, projeto.Sigla, projeto.Cor, projeto.Ativo, Agora = AgoraTexto() });
    }

    public bool EmUso(int id)
    {
        using var conexao = AbrirConexao();
        return conexao.ExecuteScalar<bool>("SELECT EXISTS (SELECT 1 FROM Atividade WHERE ProjetoId = @id)", new { id });
    }

    public void Excluir(int id)
    {
        using var conexao = AbrirConexao();
        conexao.Execute("DELETE FROM Projeto WHERE Id = @id", new { id });
    }

    /// <summary>Sigla em maiúsculas e sem espaços; vazia vira nula.</summary>
    public static string? NormalizarSigla(string? sigla)
    {
        if (string.IsNullOrWhiteSpace(sigla))
        {
            return null;
        }

        return new string(sigla.Where(c => !char.IsWhiteSpace(c)).ToArray()).ToUpperInvariant();
    }
}
