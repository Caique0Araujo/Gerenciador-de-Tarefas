using System.Security.Cryptography;
using System.Text;

namespace Gerenciador_de_Atividades.Services.Planilha;

/// <summary>
/// Token secreto de cada destino: vai junto em todo envio e o script da planilha só grava se ele conferir.
/// Fica no banco protegido com DPAPI (só o mesmo usuário do Windows, no mesmo computador, consegue ler).
/// </summary>
public static class TokenPlanilha
{
    private static readonly byte[] Entropia = Encoding.UTF8.GetBytes("GerenciadorDeAtividades.RegistroPlanilha.v1");

    /// <summary>Novo token aleatório (256 bits, só letras, números, - e _).</summary>
    public static string Gerar() =>
        Convert.ToBase64String(RandomNumberGenerator.GetBytes(32)).TrimEnd('=').Replace('+', '-').Replace('/', '_');

    public static string Proteger(string token) =>
        Convert.ToBase64String(ProtectedData.Protect(Encoding.UTF8.GetBytes(token), Entropia, DataProtectionScope.CurrentUser));

    /// <summary>Token em texto, ou nulo se estiver vazio ou não puder ser lido (ex.: banco copiado de outro computador).</summary>
    public static string? Desproteger(string? protegido)
    {
        if (string.IsNullOrWhiteSpace(protegido))
        {
            return null;
        }

        try
        {
            return Encoding.UTF8.GetString(ProtectedData.Unprotect(Convert.FromBase64String(protegido), Entropia, DataProtectionScope.CurrentUser));
        }
        catch (Exception ex) when (ex is CryptographicException or FormatException)
        {
            return null;
        }
    }

    /// <summary>Final do token para exibir ("••••a1B2"), sem mostrar o segredo inteiro.</summary>
    public static string Resumo(string? token) =>
        string.IsNullOrEmpty(token) ? "(nenhum)" : $"••••{token[^Math.Min(4, token.Length)..]}";
}
