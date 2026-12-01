using System.Text;
using Dapper;
using Gerenciador_de_Atividades.Models;

namespace Gerenciador_de_Atividades.Data.Repositorios;

public interface IAtividadeRepositorio
{
    /// <summary>Atividades que atendem ao filtro, da mais recente para a mais antiga.</summary>
    List<AtividadeDetalhe> Listar(FiltroAtividades filtro);

    AtividadeDetalhe? Obter(int id);

    int Inserir(Atividade atividade);

    /// <summary>Reinsere uma atividade mantendo o mesmo Id (usado para desfazer exclusões).</summary>
    void Restaurar(Atividade atividade);

    void Atualizar(Atividade atividade);

    void Excluir(IEnumerable<int> ids);

    /// <summary>Soma segundos ao tempo da atividade (usado pelo cronômetro).</summary>
    void AdicionarTempo(int id, int segundos);

    /// <summary>
    /// Marca/desmarca como registradas; grava ou limpa a DataRegistro. Marcar uma que ainda não estava registrada também a
    /// deixa Concluída (tarefa 39); desmarcar não mexe no status.
    /// </summary>
    void DefinirRegistrado(IEnumerable<int> ids, bool registrado);

    /// <summary>Data mais recente com atividades antes de <paramref name="antesDe"/> (exclusive), ou nulo.</summary>
    DateOnly? UltimaDataComAtividades(DateOnly antesDe);

    /// <summary>Última atividade de cada descrição distinta (para o autocompletar), da mais recente para a mais antiga.</summary>
    List<Atividade> ListarDescricoesRecentes(int limite = 200);

    /// <summary>Ids das atividades do dia (nulo = as sem data), na ordem manual atual (de cima para baixo).</summary>
    List<int> ListarIdsDoDia(DateOnly? data);

    /// <summary>Muda só a data (nulo = sem data); a atividade vai para o topo do novo dia.</summary>
    void DefinirData(int id, DateOnly? data);

    /// <summary>Grava a ordem manual: a posição de cada id na lista vira a sua Ordem.</summary>
    void Reordenar(IReadOnlyList<int> idsNaNovaOrdem);

    /// <summary>Muda o status das atividades.</summary>
    void DefinirStatus(IEnumerable<int> ids, StatusAtividade status);

    /// <summary>Grava só as subtarefas (marcar/desmarcar direto na listagem).</summary>
    void DefinirSubtarefas(int id, IEnumerable<Subtarefa> subtarefas);

    /// <summary>Grava só as observações/anotações (edição direto na linha expandida da listagem).</summary>
    void DefinirObservacoes(int id, string? observacoes);
}

public class AtividadeRepositorio(IBanco banco, TimeProvider relogio) : RepositorioBase(banco, relogio), IAtividadeRepositorio
{
    private const string Colunas =
        "Id, Data, TipoId, ProjetoId, Descricao, DuracaoSegundos, CicloId, Registrado, DataRegistro, Observacoes, " +
        "TempoPrevistoSegundos, Subtarefas, Status, Ordem, CriadoEm, AlteradoEm";

    private const string SelectDetalhe = """
        SELECT a.Id, a.Data, a.TipoId, a.ProjetoId, a.Descricao, a.DuracaoSegundos, a.CicloId,
               a.Registrado, a.DataRegistro, a.Observacoes, a.TempoPrevistoSegundos, a.Subtarefas, a.Status, a.Ordem,
               a.CriadoEm, a.AlteradoEm,
               t.Nome  AS TipoNome,    t.Cor   AS TipoCor,
               p.Nome  AS ProjetoNome, p.Sigla AS ProjetoSigla, p.Cor AS ProjetoCor,
               c.Nome  AS CicloNome
          FROM Atividade a
          JOIN TipoAtividade t ON t.Id = a.TipoId
          LEFT JOIN Projeto p  ON p.Id = a.ProjetoId
          JOIN Ciclo c         ON c.Id = a.CicloId
        """;

    public List<AtividadeDetalhe> Listar(FiltroAtividades filtro)
    {
        var sql = new StringBuilder(SelectDetalhe).AppendLine(" WHERE 1 = 1");
        var parametros = new DynamicParameters();

        if (filtro.CicloId is int cicloId)
        {
            sql.AppendLine(" AND a.CicloId = @CicloId");
            parametros.Add("CicloId", cicloId);
        }

        if (filtro.SomenteSemData)
        {
            sql.AppendLine(" AND a.Data IS NULL");
        }
        else if (filtro.DataInicio is not null || filtro.DataFim is not null)
        {
            // Período: "a.Data >= x AND a.Data <= y" (NULL nunca passa), mais as sem data se pedido.
            var periodo = new List<string>();
            if (filtro.DataInicio is DateOnly inicio)
            {
                periodo.Add("a.Data >= @DataInicio");
                parametros.Add("DataInicio", FormatoBanco.Data(inicio));
            }

            if (filtro.DataFim is DateOnly fim)
            {
                periodo.Add("a.Data <= @DataFim");
                parametros.Add("DataFim", FormatoBanco.Data(fim));
            }

            var condicao = string.Join(" AND ", periodo);
            sql.Append(" AND (").Append(filtro.IncluirSemData ? $"({condicao}) OR a.Data IS NULL" : condicao).AppendLine(")");
        }

        if (filtro.TipoIds is { Count: > 0 } tipos)
        {
            sql.AppendLine(" AND a.TipoId IN @TipoIds");
            parametros.Add("TipoIds", tipos.ToArray());
        }

        if (filtro.FiltraProjeto)
        {
            var condicoes = new List<string>();
            if (filtro.ProjetoIds is { Count: > 0 } projetos)
            {
                condicoes.Add("a.ProjetoId IN @ProjetoIds");
                parametros.Add("ProjetoIds", projetos.ToArray());
            }

            if (filtro.IncluirGeral)
            {
                condicoes.Add("a.ProjetoId IS NULL");
            }

            sql.Append(" AND (").Append(string.Join(" OR ", condicoes)).AppendLine(")");
        }

        if (filtro.Registrado is bool registrado)
        {
            sql.AppendLine(" AND a.Registrado = @Registrado");
            parametros.Add("Registrado", registrado ? 1 : 0);
        }

        if (filtro.Status is { Count: > 0 } status)
        {
            sql.AppendLine(" AND a.Status IN @Status");
            parametros.Add("Status", status.Select(s => (int)s).ToArray());
        }

        if (!string.IsNullOrWhiteSpace(filtro.Texto))
        {
            sql.AppendLine(" AND (a.Descricao LIKE @Texto ESCAPE '\\' OR IFNULL(a.Observacoes, '') LIKE @Texto ESCAPE '\\')");
            parametros.Add("Texto", $"%{EscaparLike(filtro.Texto.Trim())}%");
        }

        sql.AppendLine(" ORDER BY a.Data IS NOT NULL, a.Data DESC, a.Ordem, a.Id DESC"); // "Sem data" primeiro

        using var conexao = AbrirConexao();
        return conexao.Query<AtividadeDetalhe>(sql.ToString(), parametros).ToList();
    }

    public AtividadeDetalhe? Obter(int id)
    {
        using var conexao = AbrirConexao();
        return conexao.QuerySingleOrDefault<AtividadeDetalhe>($"{SelectDetalhe} WHERE a.Id = @id", new { id });
    }

    public int Inserir(Atividade atividade)
    {
        var agora = AgoraTexto();

        using var conexao = AbrirConexao();
        var id = conexao.ExecuteScalar<long>(
            """
            INSERT INTO Atividade (Data, TipoId, ProjetoId, Descricao, DuracaoSegundos, CicloId,
                                   Registrado, DataRegistro, Observacoes, TempoPrevistoSegundos, Subtarefas, Status, Ordem,
                                   CriadoEm, AlteradoEm)
            VALUES (@Data, @TipoId, @ProjetoId, @Descricao, @DuracaoSegundos, @CicloId,
                    @Registrado, @DataRegistro, @Observacoes, @TempoPrevistoSegundos, @Subtarefas, @Status,
                    (SELECT IFNULL(MIN(Ordem), 1) - 1 FROM Atividade WHERE Data IS @Data),
                    @CriadoEm, @AlteradoEm);
            SELECT last_insert_rowid();
            """,
            Parametros(atividade, criadoEm: agora, alteradoEm: agora));

        atividade.Id = (int)id;
        return atividade.Id;
    }

    public void Restaurar(Atividade atividade)
    {
        using var conexao = AbrirConexao();
        conexao.Execute(
            $"""
            INSERT INTO Atividade ({Colunas})
            VALUES (@Id, @Data, @TipoId, @ProjetoId, @Descricao, @DuracaoSegundos, @CicloId,
                    @Registrado, @DataRegistro, @Observacoes, @TempoPrevistoSegundos, @Subtarefas, @Status, @Ordem,
                    @CriadoEm, @AlteradoEm)
            """,
            Parametros(
                atividade,
                criadoEm: FormatoBanco.DataHora(atividade.CriadoEm),
                alteradoEm: FormatoBanco.DataHora(atividade.AlteradoEm)));
    }

    public void Atualizar(Atividade atividade)
    {
        using var conexao = AbrirConexao();
        conexao.Execute(
            """
            UPDATE Atividade
               SET Ordem = CASE WHEN Data IS NOT @Data
                                THEN (SELECT IFNULL(MIN(o.Ordem), 1) - 1 FROM Atividade o WHERE o.Data IS @Data)
                                ELSE Ordem END,
                   Data = @Data, TipoId = @TipoId, ProjetoId = @ProjetoId, Descricao = @Descricao,
                   DuracaoSegundos = @DuracaoSegundos, CicloId = @CicloId, Registrado = @Registrado,
                   DataRegistro = @DataRegistro, Observacoes = @Observacoes,
                   TempoPrevistoSegundos = @TempoPrevistoSegundos, Subtarefas = @Subtarefas, Status = @Status, AlteradoEm = @AlteradoEm
             WHERE Id = @Id
            """,
            Parametros(atividade, criadoEm: null, alteradoEm: AgoraTexto()));
    }

    public void Excluir(IEnumerable<int> ids)
    {
        var lista = ids.ToArray();
        if (lista.Length == 0)
        {
            return;
        }

        using var conexao = AbrirConexao();
        conexao.Execute("DELETE FROM Atividade WHERE Id IN @lista", new { lista });
    }

    public void AdicionarTempo(int id, int segundos)
    {
        if (segundos <= 0)
        {
            return;
        }

        using var conexao = AbrirConexao();
        conexao.Execute(
            "UPDATE Atividade SET DuracaoSegundos = DuracaoSegundos + @segundos, AlteradoEm = @agora WHERE Id = @id",
            new { id, segundos, agora = AgoraTexto() });
    }

    public void DefinirRegistrado(IEnumerable<int> ids, bool registrado)
    {
        var lista = ids.ToArray();
        if (lista.Length == 0)
        {
            return;
        }

        var agora = AgoraTexto();

        using var conexao = AbrirConexao();
        conexao.Execute(
            """
            UPDATE Atividade
               SET Status = CASE WHEN @Registrado = 1 AND Registrado = 0 THEN 2 ELSE Status END,
                   Registrado = @Registrado,
                   DataRegistro = CASE WHEN @Registrado = 1 THEN IFNULL(DataRegistro, @Agora) ELSE NULL END,
                   AlteradoEm = @Agora
             WHERE Id IN @lista
            """,
            new { Registrado = registrado ? 1 : 0, Agora = agora, lista });
    }

    public DateOnly? UltimaDataComAtividades(DateOnly antesDe)
    {
        using var conexao = AbrirConexao();
        var texto = conexao.ExecuteScalar<string?>(
            "SELECT MAX(Data) FROM Atividade WHERE Data < @antesDe",
            new { antesDe = FormatoBanco.Data(antesDe) });

        return texto is null ? null : DateOnly.ParseExact(texto, FormatoBanco.FormatoData, CultureInfo.InvariantCulture);
    }

    public List<Atividade> ListarDescricoesRecentes(int limite = 200)
    {
        using var conexao = AbrirConexao();
        return conexao.Query<Atividade>(
            $"""
            SELECT {Colunas}
              FROM Atividade
             WHERE Id IN (SELECT MAX(Id) FROM Atividade GROUP BY TRIM(Descricao) COLLATE NOCASE)
             ORDER BY Id DESC
             LIMIT @limite
            """,
            new { limite }).ToList();
    }

    public List<int> ListarIdsDoDia(DateOnly? data)
    {
        using var conexao = AbrirConexao();
        return conexao.Query<int>(
            "SELECT Id FROM Atividade WHERE Data IS @data ORDER BY Ordem, Id DESC",
            new { data = FormatoBanco.Data(data) }).ToList();
    }

    public void DefinirData(int id, DateOnly? data)
    {
        using var conexao = AbrirConexao();
        conexao.Execute(
            """
            UPDATE Atividade
               SET Ordem = (SELECT IFNULL(MIN(o.Ordem), 1) - 1 FROM Atividade o WHERE o.Data IS @data),
                   Data = @data, AlteradoEm = @agora
             WHERE Id = @id AND Data IS NOT @data
            """,
            new { id, data = FormatoBanco.Data(data), agora = AgoraTexto() });
    }

    public void Reordenar(IReadOnlyList<int> idsNaNovaOrdem)
    {
        if (idsNaNovaOrdem.Count == 0)
        {
            return;
        }

        using var conexao = AbrirConexao();
        using var transacao = conexao.BeginTransaction();
        conexao.Execute(
            "UPDATE Atividade SET Ordem = @Ordem WHERE Id = @Id",
            idsNaNovaOrdem.Select((id, indice) => new { Id = id, Ordem = indice }),
            transacao);
        transacao.Commit();
    }

    public void DefinirStatus(IEnumerable<int> ids, StatusAtividade status)
    {
        var lista = ids.ToArray();
        if (lista.Length == 0)
        {
            return;
        }

        using var conexao = AbrirConexao();
        conexao.Execute(
            "UPDATE Atividade SET Status = @status, AlteradoEm = @agora WHERE Id IN @lista AND Status <> @status",
            new { status = (int)status, agora = AgoraTexto(), lista });
    }

    public void DefinirSubtarefas(int id, IEnumerable<Subtarefa> subtarefas)
    {
        using var conexao = AbrirConexao();
        conexao.Execute(
            "UPDATE Atividade SET Subtarefas = @json, AlteradoEm = @agora WHERE Id = @id",
            new { id, json = Subtarefa.ParaJson(subtarefas), agora = AgoraTexto() });
    }

    public void DefinirObservacoes(int id, string? observacoes)
    {
        using var conexao = AbrirConexao();
        conexao.Execute(
            "UPDATE Atividade SET Observacoes = @texto, AlteradoEm = @agora WHERE Id = @id",
            new { id, texto = string.IsNullOrWhiteSpace(observacoes) ? null : observacoes, agora = AgoraTexto() });
    }

    private static object Parametros(Atividade a, string? criadoEm, string? alteradoEm) => new
    {
        a.Id,
        Data = FormatoBanco.Data(a.Data),
        a.TipoId,
        a.ProjetoId,
        Descricao = a.Descricao.Trim(),
        a.DuracaoSegundos,
        a.CicloId,
        Registrado = a.Registrado ? 1 : 0,
        DataRegistro = FormatoBanco.DataHora(a.DataRegistro),
        Observacoes = string.IsNullOrWhiteSpace(a.Observacoes) ? null : a.Observacoes,
        a.TempoPrevistoSegundos,
        Subtarefas = Subtarefa.ParaJson(a.Subtarefas),
        Status = (int)a.Status,
        a.Ordem,
        CriadoEm = criadoEm,
        AlteradoEm = alteradoEm,
    };

    private static string EscaparLike(string texto) =>
        texto.Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_");
}
