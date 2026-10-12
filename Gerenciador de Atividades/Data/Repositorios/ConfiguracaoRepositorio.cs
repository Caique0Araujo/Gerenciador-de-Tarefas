using Dapper;

namespace Gerenciador_de_Atividades.Data.Repositorios;

public interface IConfiguracaoRepositorio
{
    string? Obter(string chave);

    void Definir(string chave, string valor);

    IReadOnlyDictionary<string, string> ObterTodas();
}

public class ConfiguracaoRepositorio(IBanco banco, TimeProvider relogio) : RepositorioBase(banco, relogio), IConfiguracaoRepositorio
{
    public string? Obter(string chave)
    {
        using var conexao = AbrirConexao();
        return conexao.QuerySingleOrDefault<string>("SELECT Valor FROM Configuracao WHERE Chave = @chave", new { chave });
    }

    public void Definir(string chave, string valor)
    {
        using var conexao = AbrirConexao();
        conexao.Execute(
            """
            INSERT INTO Configuracao (Chave, Valor) VALUES (@chave, @valor)
            ON CONFLICT (Chave) DO UPDATE SET Valor = excluded.Valor
            """,
            new { chave, valor });
    }

    public IReadOnlyDictionary<string, string> ObterTodas()
    {
        using var conexao = AbrirConexao();
        return conexao.Query<(string Chave, string Valor)>("SELECT Chave, Valor FROM Configuracao")
            .ToDictionary(c => c.Chave, c => c.Valor);
    }
}
