using System.Reflection;
using System.Text.RegularExpressions;
using Dapper;
using Gerenciador_de_Atividades.Helpers;

namespace Gerenciador_de_Atividades.Data;

/// <summary>Script de migração: número de versão + SQL.</summary>
public sealed record ScriptMigracao(int Versao, string Nome, string Sql);

/// <summary>
/// Aplica, em ordem e em transação, os scripts de migração ainda não executados.
/// Scripts ficam em Data/Migracoes/NNN_Descricao.sql (recurso embutido) e nunca devem ser alterados depois de publicados:
/// para mudar o esquema, crie um novo script com o próximo número.
/// </summary>
public partial class Migrador(IBanco banco)
{
    [GeneratedRegex(@"^Migracoes\.(\d+)_(.+)\.sql$")]
    private static partial Regex PadraoNomeScript();

    public int VersaoAtual()
    {
        using var conexao = banco.AbrirConexao();
        CriarTabelaVersao(conexao);
        return conexao.ExecuteScalar<int?>("SELECT MAX(Versao) FROM VersaoSchema") ?? 0;
    }

    /// <summary>Executa as migrações pendentes. Retorna quantas foram aplicadas.</summary>
    public int Executar(IEnumerable<ScriptMigracao>? scripts = null)
    {
        var lista = (scripts ?? CarregarScriptsEmbutidos()).OrderBy(s => s.Versao).ToList();

        using var conexao = banco.AbrirConexao();
        CriarTabelaVersao(conexao);

        var aplicadas = conexao.Query<long>("SELECT Versao FROM VersaoSchema").ToHashSet();
        var quantidade = 0;

        foreach (var script in lista.Where(s => !aplicadas.Contains(s.Versao)))
        {
            using var transacao = conexao.BeginTransaction();
            try
            {
                conexao.Execute(script.Sql, transaction: transacao);
                conexao.Execute(
                    "INSERT INTO VersaoSchema (Versao, Nome, AplicadaEm) VALUES (@Versao, @Nome, @AplicadaEm)",
                    new { script.Versao, script.Nome, AplicadaEm = FormatoBanco.DataHora(DateTime.Now) },
                    transacao);
                transacao.Commit();
                quantidade++;
                Log.Info($"Migração {script.Versao:000} ({script.Nome}) aplicada.");
            }
            catch (Exception ex)
            {
                transacao.Rollback();
                throw new InvalidOperationException($"Falha ao aplicar a migração {script.Versao:000} ({script.Nome}): {ex.Message}", ex);
            }
        }

        return quantidade;
    }

    public static IReadOnlyList<ScriptMigracao> CarregarScriptsEmbutidos()
    {
        var assembly = Assembly.GetExecutingAssembly();
        var scripts = new List<ScriptMigracao>();

        foreach (var recurso in assembly.GetManifestResourceNames())
        {
            var correspondencia = PadraoNomeScript().Match(recurso);
            if (!correspondencia.Success)
            {
                continue;
            }

            using var fluxo = assembly.GetManifestResourceStream(recurso)!;
            using var leitor = new StreamReader(fluxo);

            scripts.Add(new ScriptMigracao(
                int.Parse(correspondencia.Groups[1].Value, CultureInfo.InvariantCulture),
                correspondencia.Groups[2].Value,
                leitor.ReadToEnd()));
        }

        return scripts.OrderBy(s => s.Versao).ToList();
    }

    private static void CriarTabelaVersao(System.Data.IDbConnection conexao) =>
        conexao.Execute("""
            CREATE TABLE IF NOT EXISTS VersaoSchema (
                Versao      INTEGER PRIMARY KEY,
                Nome        TEXT    NOT NULL,
                AplicadaEm  TEXT    NOT NULL
            );
            """);
}
