using Gerenciador_de_Atividades.Data.Repositorios;
using Gerenciador_de_Atividades.Helpers;
using Gerenciador_de_Atividades.Models;

namespace Gerenciador_de_Atividades.Services;

public interface IAtividadeService
{
    /// <summary>Nova atividade com os padrões: hoje, ciclo atual, último tipo/projeto usados, tempo zerado.</summary>
    Atividade CriarNova();

    /// <summary>Mensagem de erro, ou nulo se a atividade for válida.</summary>
    string? Validar(Atividade atividade);

    /// <summary>
    /// Cópia de uma atividade para hoje ("Repetir hoje"): mesmo tipo, projeto, descrição e observações;
    /// data de hoje, ciclo atual, tempo zerado, "A fazer" e não registrada; o tempo previsto é copiado. Com <paramref name="comSubtarefas"/>, copia as subtarefas desmarcadas. Tipo/projeto desativados não são copiados
    /// (o motivo vem em <paramref name="aviso"/>).
    /// </summary>
    Atividade CriarCopiaParaHoje(Atividade origem, out string? aviso, bool comSubtarefas = false);

    /// <summary>Igual ao <see cref="CriarCopiaParaHoje"/>, mas para outra data (Ctrl+arrastar no quadro por dia; nulo = sem data).</summary>
    Atividade CriarCopia(Atividade origem, DateOnly? data, out string? aviso, bool comSubtarefas = false);

    /// <summary>
    /// Valida, aplica as regras (projeto × tipo, data de registro, registrar conclui) e grava. Retorna a atividade salva.
    /// </summary>
    Atividade Salvar(Atividade atividade);

    /// <summary>Muda só a data da atividade (nulo = sem data).</summary>
    void DefinirData(int id, DateOnly? data);
}

public class AtividadeService(
    IAtividadeRepositorio atividades,
    ITipoRepositorio tipos,
    IProjetoRepositorio projetos,
    ICicloService ciclos,
    TimeProvider relogio) : IAtividadeService
{
    public const int TamanhoMaximoDescricao = 500;

    private DateTime Agora => relogio.GetLocalNow().DateTime;

    public Atividade CriarNova()
    {
        var tiposAtivos = tipos.Listar(incluirInativos: false);
        var ultima = atividades.ListarDescricoesRecentes(1).FirstOrDefault();

        var tipo = tiposAtivos.FirstOrDefault(t => t.Id == ultima?.TipoId) ?? tiposAtivos.FirstOrDefault();

        return new Atividade
        {
            Data = DateOnly.FromDateTime(Agora),
            TipoId = tipo?.Id ?? 0,
            ProjetoId = tipo?.ExigeProjeto == true ? ultima?.ProjetoId : null,
            CicloId = ciclos.ObterAtual()?.Id ?? 0,
            DuracaoSegundos = 0,
            Status = StatusAtividade.AFazer,
        };
    }

    public Atividade CriarCopiaParaHoje(Atividade origem, out string? aviso, bool comSubtarefas = false) =>
        CriarCopia(origem, DateOnly.FromDateTime(Agora), out aviso, comSubtarefas);

    public Atividade CriarCopia(Atividade origem, DateOnly? data, out string? aviso, bool comSubtarefas = false)
    {
        aviso = null;
        var copia = CriarNova();
        copia.Data = data;
        copia.Descricao = origem.Descricao;
        copia.Observacoes = origem.Observacoes;
        copia.TempoPrevistoSegundos = origem.TempoPrevistoSegundos;
        if (comSubtarefas)
        {
            copia.Subtarefas = origem.Subtarefas.Select(s => new Subtarefa { Texto = s.Texto }).ToList();
        }

        var tipo = tipos.Obter(origem.TipoId);
        if (tipo is { Ativo: true })
        {
            copia.TipoId = tipo.Id;
            copia.ProjetoId = tipo.ExigeProjeto ? origem.ProjetoId : null;

            if (copia.ProjetoId is int projetoId && projetos.Obter(projetoId) is { Ativo: false } projeto)
            {
                copia.ProjetoId = null;
                aviso = $"O projeto \"{projeto.Nome}\" está desativado; escolha outro.";
            }
        }
        else
        {
            copia.ProjetoId = null;
            aviso = $"O tipo \"{tipo?.Nome}\" está desativado; escolha outro.";
        }

        return copia;
    }

    public string? Validar(Atividade atividade)
    {
        var descricao = atividade.Descricao?.Trim();
        if (string.IsNullOrEmpty(descricao))
        {
            return "Informe a descrição da atividade.";
        }

        if (descricao.Length > TamanhoMaximoDescricao)
        {
            return $"A descrição deve ter no máximo {TamanhoMaximoDescricao} caracteres.";
        }

        if (atividade.DuracaoSegundos is < 0 or > Tempo.MaximoSegundos)
        {
            return "Tempo inválido.";
        }

        if (atividade.TempoPrevistoSegundos is < 0 or > Tempo.MaximoSegundos)
        {
            return "Tempo previsto inválido.";
        }

        if (!Enum.IsDefined(atividade.Status))
        {
            return "Status inválido.";
        }

        var tipo = tipos.Obter(atividade.TipoId);
        if (tipo is null)
        {
            return "Escolha o tipo da atividade.";
        }

        if (tipo.ExigeProjeto && atividade.ProjetoId is null)
        {
            return $"O tipo \"{tipo.Nome}\" exige um projeto.";
        }

        return atividade.CicloId <= 0 ? "Escolha o ciclo." : null;
    }

    public void DefinirData(int id, DateOnly? data) => atividades.DefinirData(id, data);

    public Atividade Salvar(Atividade atividade)
    {
        var erro = Validar(atividade);
        if (erro is not null)
        {
            throw new InvalidOperationException(erro);
        }

        var tipo = tipos.Obter(atividade.TipoId)!;
        if (!tipo.ExigeProjeto)
        {
            atividade.ProjetoId = null; // tipos sem projeto ficam como "Geral"
        }

        atividade.Descricao = atividade.Descricao.Trim();
        atividade.DataRegistro = atividade.Registrado ? atividade.DataRegistro ?? Agora : null;

        // Tarefa 39: marcar como registrada conclui (só na passagem de "não registrada" para "registrada";
        // uma atividade que já estava registrada pode ter o status mudado à mão).
        if (atividade.Registrado)
        {
            var estavaRegistrada = atividade.Id != 0 && atividades.Obter(atividade.Id) is { Registrado: true };
            if (!estavaRegistrada)
            {
                atividade.Status = StatusAtividade.Concluida;
            }
        }

        if (atividade.Id == 0)
        {
            atividades.Inserir(atividade);
        }
        else
        {
            atividades.Atualizar(atividade);
        }

        return atividade;
    }
}
