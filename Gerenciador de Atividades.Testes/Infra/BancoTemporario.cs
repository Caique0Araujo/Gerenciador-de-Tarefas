using Gerenciador_de_Atividades.Data;
using Microsoft.Data.Sqlite;

namespace Gerenciador_de_Atividades.Testes.Infra;

/// <summary>Banco SQLite em arquivo temporário, já migrado, apagado ao final do teste.</summary>
public sealed class BancoTemporario : IDisposable
{
    public BancoTemporario()
    {
        DapperConfig.Registrar();
        Caminho = Path.Combine(Path.GetTempPath(), $"gerenciador_teste_{Guid.NewGuid():N}.db");
        Banco = new Banco(Caminho);
        Migrador = new Migrador(Banco);
        Migrador.Executar();
    }

    public string Caminho { get; }

    public Banco Banco { get; }

    public Migrador Migrador { get; }

    public RelogioFixo Relogio { get; } = new(new DateTime(2026, 10, 12, 9, 30, 0));

    public void Dispose()
    {
        SqliteConnection.ClearAllPools();
        try
        {
            File.Delete(Caminho);
        }
        catch (IOException)
        {
            // Arquivo temporário: se não der para apagar agora, o sistema limpa depois.
        }
    }
}

/// <summary>Relógio com data/hora fixa (sem fuso: hora local = UTC).</summary>
public sealed class RelogioFixo(DateTime agora) : TimeProvider
{
    public DateTime Agora { get; set; } = agora;

    public override TimeZoneInfo LocalTimeZone => TimeZoneInfo.Utc;

    public override DateTimeOffset GetUtcNow() => new(DateTime.SpecifyKind(Agora, DateTimeKind.Utc));
}
