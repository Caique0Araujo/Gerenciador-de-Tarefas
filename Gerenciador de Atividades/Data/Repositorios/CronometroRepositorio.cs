using Dapper;

namespace Gerenciador_de_Atividades.Data.Repositorios;

/// <summary>Cronômetro em andamento gravado no banco.</summary>
public sealed record CronometroGravado(int AtividadeId, DateTime IniciadoEm);

public interface ICronometroRepositorio
{
    CronometroGravado? Obter();

    void Salvar(int atividadeId, DateTime iniciadoEm);

    void Limpar();
}

public class CronometroRepositorio(IBanco banco, TimeProvider relogio) : RepositorioBase(banco, relogio), ICronometroRepositorio
{
    public CronometroGravado? Obter()
    {
        using var conexao = AbrirConexao();
        var linha = conexao.QuerySingleOrDefault<Linha>("SELECT AtividadeId, IniciadoEm FROM Cronometro WHERE Id = 1");
        return linha is null ? null : new CronometroGravado(linha.AtividadeId, linha.IniciadoEm);
    }

    internal sealed class Linha
    {
        public int AtividadeId { get; set; }

        public DateTime IniciadoEm { get; set; }
    }

    public void Salvar(int atividadeId, DateTime iniciadoEm)
    {
        using var conexao = AbrirConexao();
        conexao.Execute(
            """
            INSERT INTO Cronometro (Id, AtividadeId, IniciadoEm) VALUES (1, @atividadeId, @iniciadoEm)
            ON CONFLICT (Id) DO UPDATE SET AtividadeId = excluded.AtividadeId, IniciadoEm = excluded.IniciadoEm
            """,
            new { atividadeId, iniciadoEm = FormatoBanco.DataHora(iniciadoEm) });
    }

    public void Limpar()
    {
        using var conexao = AbrirConexao();
        conexao.Execute("DELETE FROM Cronometro");
    }
}
