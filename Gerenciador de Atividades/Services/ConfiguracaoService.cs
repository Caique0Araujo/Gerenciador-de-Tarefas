using Gerenciador_de_Atividades.Data.Repositorios;
using Gerenciador_de_Atividades.Helpers;
using Gerenciador_de_Atividades.Models;

namespace Gerenciador_de_Atividades.Services;

/// <summary>Preferências do usuário, com tipos e valores padrão (gravadas na tabela Configuracao).</summary>
public interface IConfiguracaoService
{
    TemaApp Tema { get; set; }

    IReadOnlySet<DayOfWeek> DiasUteis { get; set; }

    /// <summary>Expressão regular do código do card no início da descrição.</summary>
    string PadraoCodigoCard { get; set; }

    bool ResumoIncluirTempos { get; set; }

    bool ResumoIncluirHoje { get; set; }

    /// <summary>Fechar a janela (X) esconde o app na bandeja em vez de encerrar.</summary>
    bool FecharParaBandeja { get; set; }

    /// <summary>Registro em planilhas do Google Sheets ligado (padrão: desligado).</summary>
    bool RegistroPlanilhaAtivo { get; set; }

    /// <summary>Marcar como registrada quando o envio para a planilha der certo (padrão: ligado).</summary>
    bool RegistroPlanilhaMarcaRegistrada { get; set; }

    /// <summary>Última visualização usada na tela de Atividades (padrão: lista).</summary>
    VisualizacaoAtividades Visualizacao { get; set; }

    /// <summary>Último agrupamento usado no quadro Kanban (padrão: por status).</summary>
    AgrupamentoQuadro AgrupamentoDoQuadro { get; set; }

    /// <summary>Filtros fixados na barra (padrão: só o Período); os demais ficam no painel "Filtros".</summary>
    IReadOnlySet<FiltroBarra> FiltrosNaBarra { get; set; }

    /// <summary>Hora limite do cronômetro ligada (padrão: desligada).</summary>
    bool HoraLimiteCronometroAtiva { get; set; }

    /// <summary>Hora limite do cronômetro (padrão: 18:00).</summary>
    TimeOnly HoraLimiteCronometro { get; set; }

    /// <summary>Perguntar antes de pausar na hora limite (padrão: ligado). Desligado: pausa sozinho.</summary>
    bool HoraLimiteCronometroPerguntar { get; set; }
}

/// <summary>Filtros da barra de filtros que podem ser fixados (tarefa 41). A ordem é a de exibição.</summary>
public enum FiltroBarra
{
    Ciclo,
    Periodo,
    Projeto,
    Tipo,
    Status,
    Registrado,
}

public enum VisualizacaoAtividades
{
    Lista,
    Quadro,
}

public enum AgrupamentoQuadro
{
    Status,
    Dia,
}

public class ConfiguracaoService(IConfiguracaoRepositorio repositorio) : IConfiguracaoService
{
    public TemaApp Tema
    {
        get => Enum.TryParse<TemaApp>(repositorio.Obter(ChavesConfiguracao.Tema), out var tema) ? tema : TemaApp.Sistema;
        set => repositorio.Definir(ChavesConfiguracao.Tema, value.ToString());
    }

    public IReadOnlySet<DayOfWeek> DiasUteis
    {
        get => ResumoDailyService.LerDiasUteis(repositorio.Obter(ChavesConfiguracao.DiasUteis));
        set
        {
            if (value.Count == 0)
            {
                throw new InvalidOperationException("Escolha pelo menos um dia útil.");
            }

            repositorio.Definir(
                ChavesConfiguracao.DiasUteis,
                string.Join(',', value.Select(d => (int)d).Order()));
        }
    }

    public string PadraoCodigoCard
    {
        get => repositorio.Obter(ChavesConfiguracao.PadraoCodigoCard) is { Length: > 0 } padrao
            ? padrao
            : AgrupamentoService.PadraoCodigoPadrao;
        set
        {
            var erro = AgrupamentoService.ValidarPadrao(value);
            if (erro is not null)
            {
                throw new InvalidOperationException(erro);
            }

            repositorio.Definir(ChavesConfiguracao.PadraoCodigoCard, value.Trim());
        }
    }

    public bool ResumoIncluirTempos
    {
        get => LerBool(ChavesConfiguracao.ResumoIncluirTempos, padrao: true);
        set => repositorio.Definir(ChavesConfiguracao.ResumoIncluirTempos, value ? "1" : "0");
    }

    public bool ResumoIncluirHoje
    {
        get => LerBool(ChavesConfiguracao.ResumoIncluirHoje, padrao: true);
        set => repositorio.Definir(ChavesConfiguracao.ResumoIncluirHoje, value ? "1" : "0");
    }

    public bool FecharParaBandeja
    {
        get => LerBool(ChavesConfiguracao.FecharParaBandeja, padrao: false);
        set => repositorio.Definir(ChavesConfiguracao.FecharParaBandeja, value ? "1" : "0");
    }

    public bool RegistroPlanilhaAtivo
    {
        get => LerBool(ChavesConfiguracao.RegistroPlanilhaAtivo, padrao: false);
        set => repositorio.Definir(ChavesConfiguracao.RegistroPlanilhaAtivo, value ? "1" : "0");
    }

    public bool RegistroPlanilhaMarcaRegistrada
    {
        get => LerBool(ChavesConfiguracao.RegistroPlanilhaMarcaRegistrada, padrao: true);
        set => repositorio.Definir(ChavesConfiguracao.RegistroPlanilhaMarcaRegistrada, value ? "1" : "0");
    }

    public VisualizacaoAtividades Visualizacao
    {
        get => Enum.TryParse<VisualizacaoAtividades>(repositorio.Obter(ChavesConfiguracao.VisualizacaoAtividades), out var v) ? v : VisualizacaoAtividades.Lista;
        set => repositorio.Definir(ChavesConfiguracao.VisualizacaoAtividades, value.ToString());
    }

    public AgrupamentoQuadro AgrupamentoDoQuadro
    {
        get => Enum.TryParse<AgrupamentoQuadro>(repositorio.Obter(ChavesConfiguracao.AgrupamentoQuadro), out var a) ? a : AgrupamentoQuadro.Status;
        set => repositorio.Definir(ChavesConfiguracao.AgrupamentoQuadro, value.ToString());
    }

    public static readonly IReadOnlySet<FiltroBarra> FiltrosNaBarraPadrao = new HashSet<FiltroBarra> { FiltroBarra.Periodo };

    public IReadOnlySet<FiltroBarra> FiltrosNaBarra
    {
        get
        {
            var texto = repositorio.Obter(ChavesConfiguracao.FiltrosNaBarra);
            if (texto is null)
            {
                return FiltrosNaBarraPadrao;
            }

            // Vazio é uma escolha válida (nenhum filtro na barra).
            return texto.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Select(t => Enum.TryParse<FiltroBarra>(t, out var filtro) ? filtro : (FiltroBarra?)null)
                .Where(f => f is not null)
                .Select(f => f!.Value)
                .ToHashSet();
        }
        set => repositorio.Definir(ChavesConfiguracao.FiltrosNaBarra, string.Join(',', value.Order()));
    }

    public bool HoraLimiteCronometroAtiva
    {
        get => LerBool(ChavesConfiguracao.HoraLimiteCronometroAtiva, padrao: false);
        set => repositorio.Definir(ChavesConfiguracao.HoraLimiteCronometroAtiva, value ? "1" : "0");
    }

    public TimeOnly HoraLimiteCronometro
    {
        get => HoraLimite.TentarLer(repositorio.Obter(ChavesConfiguracao.HoraLimiteCronometro), out var hora) ? hora : HoraLimite.Padrao;
        set => repositorio.Definir(ChavesConfiguracao.HoraLimiteCronometro, HoraLimite.Formatar(value));
    }

    public bool HoraLimiteCronometroPerguntar
    {
        get => LerBool(ChavesConfiguracao.HoraLimiteCronometroPerguntar, padrao: true);
        set => repositorio.Definir(ChavesConfiguracao.HoraLimiteCronometroPerguntar, value ? "1" : "0");
    }

    private bool LerBool(string chave, bool padrao) => repositorio.Obter(chave) switch
    {
        "1" => true,
        "0" => false,
        _ => padrao,
    };
}
