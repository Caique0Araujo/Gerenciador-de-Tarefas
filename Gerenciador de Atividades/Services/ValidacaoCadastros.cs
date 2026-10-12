using System.Text.RegularExpressions;
using Gerenciador_de_Atividades.Data.Repositorios;
using Gerenciador_de_Atividades.Models;

namespace Gerenciador_de_Atividades.Services;

/// <summary>
/// Regras de validação dos cadastros. Retornam a mensagem de erro, ou nulo quando está tudo certo.
/// </summary>
public static partial class ValidacaoCadastros
{
    public const int TamanhoMaximoNomeTipo = 50;
    public const int TamanhoMaximoNomeProjeto = 80;
    public const int TamanhoMaximoSigla = 10;
    public const int TamanhoMaximoNomeCiclo = 60;

    [GeneratedRegex("^[A-Z0-9]+$")]
    private static partial Regex PadraoSigla();

    public static string? ValidarTipo(string? nome, IEnumerable<TipoAtividade> existentes, int? idAtual)
    {
        nome = nome?.Trim();
        if (string.IsNullOrEmpty(nome))
        {
            return "Informe o nome do tipo.";
        }

        if (nome.Length > TamanhoMaximoNomeTipo)
        {
            return $"O nome deve ter no máximo {TamanhoMaximoNomeTipo} caracteres.";
        }

        return existentes.Any(t => t.Id != idAtual && MesmoTexto(t.Nome, nome))
            ? $"Já existe um tipo chamado \"{nome}\"."
            : null;
    }

    public static string? ValidarProjeto(string? nome, string? sigla, IEnumerable<Projeto> existentes, int? idAtual)
    {
        nome = nome?.Trim();
        if (string.IsNullOrEmpty(nome))
        {
            return "Informe o nome do projeto.";
        }

        if (nome.Length > TamanhoMaximoNomeProjeto)
        {
            return $"O nome deve ter no máximo {TamanhoMaximoNomeProjeto} caracteres.";
        }

        var lista = existentes.Where(p => p.Id != idAtual).ToList();
        if (lista.Any(p => MesmoTexto(p.Nome, nome)))
        {
            return $"Já existe um projeto chamado \"{nome}\".";
        }

        var siglaNormalizada = ProjetoRepositorio.NormalizarSigla(sigla);
        if (siglaNormalizada is null)
        {
            return null; // sigla é opcional
        }

        if (siglaNormalizada.Length > TamanhoMaximoSigla)
        {
            return $"A sigla deve ter no máximo {TamanhoMaximoSigla} caracteres.";
        }

        if (!PadraoSigla().IsMatch(siglaNormalizada))
        {
            return "A sigla deve conter apenas letras (sem acento) e números, como no Jira (ex.: FSL).";
        }

        var dono = lista.FirstOrDefault(p => MesmoTexto(p.Sigla, siglaNormalizada));
        return dono is null ? null : $"A sigla {siglaNormalizada} já é usada pelo projeto \"{dono.Nome}\".";
    }

    public static string? ValidarNomeCiclo(string? nome, IEnumerable<Ciclo> existentes, int? idAtual)
    {
        nome = nome?.Trim();
        if (string.IsNullOrEmpty(nome))
        {
            return "Informe o nome do ciclo.";
        }

        if (nome.Length > TamanhoMaximoNomeCiclo)
        {
            return $"O nome deve ter no máximo {TamanhoMaximoNomeCiclo} caracteres.";
        }

        return existentes.Any(c => c.Id != idAtual && MesmoTexto(c.Nome, nome))
            ? $"Já existe um ciclo chamado \"{nome}\"."
            : null;
    }

    private static bool MesmoTexto(string? a, string? b) =>
        string.Equals(a?.Trim(), b?.Trim(), StringComparison.CurrentCultureIgnoreCase);
}
