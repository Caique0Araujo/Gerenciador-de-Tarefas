using Dapper;
using Gerenciador_de_Atividades.Models;

namespace Gerenciador_de_Atividades.Data.Repositorios;

/// <summary>Destinos de registro em planilha (tarefa 37), vínculo tipo → destino e histórico de envios.</summary>
public interface IDestinoPlanilhaRepositorio
{
    /// <summary>Todos os destinos, por nome, já com os tipos vinculados.</summary>
    List<DestinoPlanilha> Listar();

    DestinoPlanilha? Obter(int id);

    /// <summary>Destino do tipo de atividade, ou nulo se o tipo não tiver planilha.</summary>
    DestinoPlanilha? ObterPorTipo(int tipoId);

    /// <summary>Insere o destino e grava os tipos vinculados (tirando-os de outro destino, se preciso).</summary>
    int Inserir(DestinoPlanilha destino);

    /// <summary>Atualiza o destino e substitui os tipos vinculados (tirando-os de outro destino, se preciso).</summary>
    void Atualizar(DestinoPlanilha destino);

    /// <summary>Exclui o destino; os tipos ligados a ele ficam sem planilha.</summary>
    void Excluir(int id);

    void RegistrarEnvio(EnvioPlanilha envio);

    /// <summary>Último envio de cada atividade informada (atividades nunca enviadas ficam de fora).</summary>
    Dictionary<int, EnvioPlanilha> UltimosEnvios(IEnumerable<int> atividadeIds);
}

public class DestinoPlanilhaRepositorio(IBanco banco, TimeProvider relogio) : RepositorioBase(banco, relogio), IDestinoPlanilhaRepositorio
{
    private const string Colunas = "Id, Nome, UrlWebApp, TokenProtegido, Mapeamento, CriadoEm, AlteradoEm";

    public List<DestinoPlanilha> Listar()
    {
        using var conexao = AbrirConexao();
        var destinos = conexao.Query<DestinoPlanilha>($"SELECT {Colunas} FROM DestinoPlanilha ORDER BY Nome").ToList();
        var vinculos = conexao.Query<(long TipoId, long DestinoId)>("SELECT TipoId, DestinoId FROM DestinoPlanilhaTipo").ToList();

        foreach (var destino in destinos)
        {
            destino.TipoIds = vinculos.Where(v => v.DestinoId == destino.Id).Select(v => (int)v.TipoId).Order().ToList();
        }

        return destinos;
    }

    public DestinoPlanilha? Obter(int id)
    {
        using var conexao = AbrirConexao();
        var destino = conexao.QuerySingleOrDefault<DestinoPlanilha>($"SELECT {Colunas} FROM DestinoPlanilha WHERE Id = @id", new { id });
        if (destino is not null)
        {
            destino.TipoIds = conexao.Query<int>("SELECT TipoId FROM DestinoPlanilhaTipo WHERE DestinoId = @id ORDER BY TipoId", new { id }).ToList();
        }

        return destino;
    }

    public DestinoPlanilha? ObterPorTipo(int tipoId)
    {
        using var conexao = AbrirConexao();
        var id = conexao.ExecuteScalar<long?>("SELECT DestinoId FROM DestinoPlanilhaTipo WHERE TipoId = @tipoId", new { tipoId });
        return id is null ? null : Obter((int)id.Value);
    }

    public int Inserir(DestinoPlanilha destino)
    {
        var agora = AgoraTexto();
        using var conexao = AbrirConexao();
        using var transacao = conexao.BeginTransaction();

        var id = conexao.ExecuteScalar<long>(
            """
            INSERT INTO DestinoPlanilha (Nome, UrlWebApp, TokenProtegido, Mapeamento, CriadoEm, AlteradoEm)
            VALUES (@Nome, @UrlWebApp, @TokenProtegido, @Mapeamento, @Agora, @Agora);
            SELECT last_insert_rowid();
            """,
            Parametros(destino, agora),
            transacao);
        destino.Id = (int)id;

        GravarTipos(conexao, transacao, destino);
        transacao.Commit();
        return destino.Id;
    }

    public void Atualizar(DestinoPlanilha destino)
    {
        using var conexao = AbrirConexao();
        using var transacao = conexao.BeginTransaction();

        conexao.Execute(
            """
            UPDATE DestinoPlanilha
               SET Nome = @Nome, UrlWebApp = @UrlWebApp, TokenProtegido = @TokenProtegido,
                   Mapeamento = @Mapeamento, AlteradoEm = @Agora
             WHERE Id = @Id
            """,
            Parametros(destino, AgoraTexto()),
            transacao);

        GravarTipos(conexao, transacao, destino);
        transacao.Commit();
    }

    public void Excluir(int id)
    {
        using var conexao = AbrirConexao();
        conexao.Execute("DELETE FROM DestinoPlanilha WHERE Id = @id", new { id }); // vínculos saem em cascata
    }

    public void RegistrarEnvio(EnvioPlanilha envio)
    {
        using var conexao = AbrirConexao();
        var id = conexao.ExecuteScalar<long>(
            """
            INSERT INTO EnvioPlanilha (AtividadeId, DestinoNome, Linha, EnviadoEm)
            VALUES (@AtividadeId, @DestinoNome, @Linha, @EnviadoEm);
            SELECT last_insert_rowid();
            """,
            new { envio.AtividadeId, envio.DestinoNome, envio.Linha, EnviadoEm = FormatoBanco.DataHora(envio.EnviadoEm) });
        envio.Id = (int)id;
    }

    public Dictionary<int, EnvioPlanilha> UltimosEnvios(IEnumerable<int> atividadeIds)
    {
        var ids = atividadeIds.Distinct().ToArray();
        if (ids.Length == 0)
        {
            return new Dictionary<int, EnvioPlanilha>();
        }

        using var conexao = AbrirConexao();
        var resultado = new Dictionary<int, EnvioPlanilha>();

        // O SQLite limita a quantidade de parâmetros por comando: consulta em lotes.
        foreach (var lote in ids.Chunk(500))
        {
            var envios = conexao.Query<EnvioPlanilha>(
                """
                SELECT e.Id, e.AtividadeId, e.DestinoNome, e.Linha, e.EnviadoEm
                  FROM EnvioPlanilha e
                 WHERE e.Id IN (SELECT MAX(Id) FROM EnvioPlanilha WHERE AtividadeId IN @lote GROUP BY AtividadeId)
                """,
                new { lote });

            foreach (var envio in envios)
            {
                resultado[envio.AtividadeId] = envio;
            }
        }

        return resultado;
    }

    private static void GravarTipos(Microsoft.Data.Sqlite.SqliteConnection conexao, Microsoft.Data.Sqlite.SqliteTransaction transacao, DestinoPlanilha destino)
    {
        conexao.Execute("DELETE FROM DestinoPlanilhaTipo WHERE DestinoId = @Id", new { destino.Id }, transacao);

        // Cada tipo vai para um destino só: se estava em outro, passa para este.
        conexao.Execute(
            "INSERT OR REPLACE INTO DestinoPlanilhaTipo (TipoId, DestinoId) VALUES (@TipoId, @DestinoId)",
            destino.TipoIds.Distinct().Select(tipoId => new { TipoId = tipoId, DestinoId = destino.Id }),
            transacao);
    }

    private static object Parametros(DestinoPlanilha d, string agora) => new
    {
        d.Id,
        Nome = d.Nome.Trim(),
        UrlWebApp = d.UrlWebApp.Trim(),
        d.TokenProtegido,
        d.Mapeamento,
        Agora = agora,
    };
}
