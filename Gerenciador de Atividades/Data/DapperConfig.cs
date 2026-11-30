using System.Data;
using Dapper;

namespace Gerenciador_de_Atividades.Data;

/// <summary>
/// Ensina o Dapper a ler os tipos gravados como texto/inteiro no SQLite (DateOnly, DateTime e bool).
/// </summary>
public static class DapperConfig
{
    private static readonly object Trava = new();
    private static bool _registrado;

    public static void Registrar()
    {
        lock (Trava)
        {
            if (_registrado)
            {
                return;
            }

            SqlMapper.AddTypeHandler(new DateOnlyHandler());
            SqlMapper.AddTypeHandler(new DateTimeHandler());
            SqlMapper.AddTypeHandler(new BoolHandler());
            SqlMapper.AddTypeHandler(new SubtarefasHandler());
            _registrado = true;
        }
    }

    private sealed class DateOnlyHandler : SqlMapper.TypeHandler<DateOnly>
    {
        public override DateOnly Parse(object value) => value switch
        {
            DateOnly data => data,
            DateTime dataHora => DateOnly.FromDateTime(dataHora),
            string texto => DateOnly.ParseExact(texto[..10], FormatoBanco.FormatoData, CultureInfo.InvariantCulture),
            _ => throw new DataException($"Não foi possível converter '{value}' para data."),
        };

        public override void SetValue(IDbDataParameter parameter, DateOnly value)
        {
            parameter.DbType = DbType.String;
            parameter.Value = FormatoBanco.Data(value);
        }
    }

    private sealed class DateTimeHandler : SqlMapper.TypeHandler<DateTime>
    {
        public override DateTime Parse(object value) => value switch
        {
            DateTime dataHora => dataHora,
            string texto => DateTime.Parse(texto, CultureInfo.InvariantCulture, DateTimeStyles.None),
            _ => throw new DataException($"Não foi possível converter '{value}' para data/hora."),
        };

        public override void SetValue(IDbDataParameter parameter, DateTime value)
        {
            parameter.DbType = DbType.String;
            parameter.Value = FormatoBanco.DataHora(value);
        }
    }

    /// <summary>Coluna Atividade.Subtarefas (JSON) ↔ List&lt;Subtarefa&gt;.</summary>
    private sealed class SubtarefasHandler : SqlMapper.TypeHandler<List<Models.Subtarefa>>
    {
        public override List<Models.Subtarefa> Parse(object value) => Models.Subtarefa.DeJson(value as string);

        public override void SetValue(IDbDataParameter parameter, List<Models.Subtarefa>? value)
        {
            parameter.DbType = DbType.String;
            parameter.Value = (object?)Models.Subtarefa.ParaJson(value ?? []) ?? DBNull.Value;
        }
    }

    private sealed class BoolHandler: SqlMapper.TypeHandler<bool>
    {
        public override bool Parse(object value) => Convert.ToInt64(value, CultureInfo.InvariantCulture) != 0;

        public override void SetValue(IDbDataParameter parameter, bool value)
        {
            parameter.DbType = DbType.Int64;
            parameter.Value = value ? 1L : 0L;
        }
    }
}
