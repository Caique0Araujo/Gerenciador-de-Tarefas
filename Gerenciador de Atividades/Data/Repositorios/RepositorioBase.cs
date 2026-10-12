using Microsoft.Data.Sqlite;

namespace Gerenciador_de_Atividades.Data.Repositorios;

public abstract class RepositorioBase(IBanco banco, TimeProvider relogio)
{
    protected SqliteConnection AbrirConexao() => banco.AbrirConexao();

    /// <summary>Data/hora local atual, já no formato gravado no banco.</summary>
    protected string AgoraTexto() => FormatoBanco.DataHora(relogio.GetLocalNow().DateTime);
}
