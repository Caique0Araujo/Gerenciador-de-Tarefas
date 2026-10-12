using System.Text.RegularExpressions;
using Gerenciador_de_Atividades.Models;

namespace Gerenciador_de_Atividades.Services;

/// <summary>
/// Usa as siglas do Jira dos projetos para reconhecer e completar o código do card no início da descrição.
/// </summary>
public static partial class SiglaService
{
    /// <summary>Separador padrão entre o código do card e o texto ("FSL-123 – Ajuste login").</summary>
    public const string Separador = " – ";

    // "FSL-123", "fsl-123 - texto", "FSL-123: texto", "FSL-123 texto"
    [GeneratedRegex(@"^\s*([A-Za-z0-9]+)-(\d+)(?=$|[\s:–-])")]
    private static partial Regex PadraoCodigo();

    // "123 texto", "123 - texto", "123: texto", "123"
    [GeneratedRegex(@"^\s*(\d+)(?:\s*[-–:]\s*|\s+|$)(.*)$", RegexOptions.Singleline)]
    private static partial Regex PadraoSoNumero();

    /// <summary>Projeto ativo cuja sigla aparece no início da descrição (ex.: "FSL-123 – ..." → FalconSL).</summary>
    public static Projeto? DetectarProjeto(string? descricao, IEnumerable<Projeto> projetos)
    {
        var codigo = ExtrairSigla(descricao);
        return codigo is null
            ? null
            : projetos.FirstOrDefault(p => p.Ativo && !string.IsNullOrEmpty(p.Sigla)
                                          && string.Equals(p.Sigla, codigo, StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>
    /// Completa e padroniza o código do card:
    /// "123 Ajuste" (com projeto FSL) → "FSL-123 – Ajuste"; "fsl-123 - Ajuste" → "FSL-123 – Ajuste".
    /// Descrições sem código ficam como estão.
    /// </summary>
    public static string CompletarCodigo(string? descricao, Projeto? projeto, IEnumerable<Projeto> projetos)
    {
        if (string.IsNullOrWhiteSpace(descricao))
        {
            return descricao ?? string.Empty;
        }

        // Já começa com um código de projeto conhecido: só padroniza maiúsculas e separador.
        var codigo = PadraoCodigo().Match(descricao);
        if (codigo.Success)
        {
            var conhecido = DetectarProjeto(descricao, projetos) is not null;
            if (!conhecido)
            {
                return descricao;
            }

            var resto = descricao[codigo.Length..];
            return Montar($"{codigo.Groups[1].Value.ToUpperInvariant()}-{codigo.Groups[2].Value}", resto);
        }

        // Começa só com número e há um projeto com sigla selecionado: acrescenta a sigla.
        if (!string.IsNullOrWhiteSpace(projeto?.Sigla))
        {
            var numero = PadraoSoNumero().Match(descricao);
            if (numero.Success)
            {
                return Montar($"{projeto.Sigla.ToUpperInvariant()}-{numero.Groups[1].Value}", numero.Groups[2].Value);
            }
        }

        return descricao;
    }

    private static string? ExtrairSigla(string? descricao)
    {
        if (string.IsNullOrWhiteSpace(descricao))
        {
            return null;
        }

        var correspondencia = PadraoCodigo().Match(descricao);
        return correspondencia.Success ? correspondencia.Groups[1].Value : null;
    }

    /// <summary>Junta código e texto com o separador padrão, removendo separadores digitados pelo usuário.</summary>
    private static string Montar(string codigo, string resto)
    {
        var texto = resto.TrimStart(' ', '-', '–', ':').Trim();
        return texto.Length == 0 ? codigo : $"{codigo}{Separador}{texto}";
    }
}
