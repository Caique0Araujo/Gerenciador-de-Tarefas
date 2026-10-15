using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace Gerenciador_de_Atividades.Services.Planilha;

/// <summary>O que enviar para a planilha. Com <see cref="Teste"/>, o script só confere e responde a próxima linha, sem gravar.</summary>
public sealed record PedidoPlanilha(
    string Url,
    string Token,
    string Aba,
    string ColunaReferencia,
    IReadOnlyList<CelulaPlanilha> Celulas,
    bool Teste = false);

/// <summary>Resultado do envio: linha preenchida (ou a próxima livre, no teste) ou a mensagem de erro para o usuário.</summary>
public sealed record ResultadoPlanilha(bool Sucesso, int? Linha, string? Erro)
{
    public static ResultadoPlanilha Ok(int? linha) => new(true, linha, null);

    public static ResultadoPlanilha Falha(string erro) => new(false, null, erro);
}

/// <summary>Envio de uma linha para a planilha (permite trocar o método de conexão e testar sem internet).</summary>
public interface IPlanilhaService
{
    Task<ResultadoPlanilha> EnviarAsync(PedidoPlanilha pedido, CancellationToken cancelamento = default);
}

/// <summary>Envio para o App da Web do Google Apps Script publicado na planilha (ver <see cref="ScriptPlanilha"/>).</summary>
public partial class PlanilhaAppsScriptService : IPlanilhaService
{
    /// <summary>Um único HttpClient para o app todo (o Google redireciona a resposta; o redirecionamento é seguido).</summary>
    private static readonly HttpClient Http = new() { Timeout = TimeSpan.FromSeconds(30) };

    [GeneratedRegex(@"^https://script\.google\.com/(macros|a/macros/[^/\s]+)/s/[A-Za-z0-9_-]+/exec/?$")]
    private static partial Regex UrlWebApp();

    /// <summary>Mensagem de erro se a URL não tiver o formato de um App da Web do Apps Script (não testa a conexão).</summary>
    public static string? ValidarUrl(string? url)
    {
        if (string.IsNullOrWhiteSpace(url))
        {
            return "Informe a URL do App da Web da planilha.";
        }

        return UrlWebApp().IsMatch(url.Trim())
            ? null
            : "A URL deve ser a do App da Web do Apps Script, no formato https://script.google.com/macros/s/…/exec " +
              "(ou …/a/macros/sua-empresa/s/…/exec). Copie-a em Implantar → Gerenciar implantações.";
    }

    public async Task<ResultadoPlanilha> EnviarAsync(PedidoPlanilha pedido, CancellationToken cancelamento = default)
    {
        try
        {
            using var conteudo = new StringContent(MontarCorpo(pedido), Encoding.UTF8, "application/json");
            using var resposta = await Http.PostAsync(pedido.Url.Trim(), conteudo, cancelamento);
            var texto = await resposta.Content.ReadAsStringAsync(cancelamento);
            return InterpretarResposta((int)resposta.StatusCode, texto);
        }
        catch (TaskCanceledException) when (!cancelamento.IsCancellationRequested)
        {
            return ResultadoPlanilha.Falha("A planilha demorou demais para responder. Tente de novo em instantes.");
        }
        catch (HttpRequestException ex)
        {
            Helpers.Log.Aviso($"Falha de rede ao enviar para a planilha: {ex.Message}");
            return ResultadoPlanilha.Falha("Sem conexão com o Google. Confira a internet e tente de novo.");
        }
    }

    /// <summary>Corpo JSON do pedido (contrato com o script).</summary>
    public static string MontarCorpo(PedidoPlanilha pedido) => JsonSerializer.Serialize(new
    {
        token = pedido.Token,
        aba = pedido.Aba,
        colunaReferencia = pedido.ColunaReferencia,
        teste = pedido.Teste,
        celulas = pedido.Celulas.Select(c => new
        {
            coluna = c.Coluna,
            valor = c.Valor,
            tipo = c.Tipo switch
            {
                TipoCelula.Numero => "numero",
                TipoCelula.Data => "data",
                TipoCelula.DataHora => "datahora",
                _ => "texto",
            },
        }),
    });

    /// <summary>Traduz a resposta do script (ou a página de erro do Google) para um resultado.</summary>
    public static ResultadoPlanilha InterpretarResposta(int status, string? texto)
    {
        var corpo = texto?.Trim() ?? string.Empty;

        if (corpo.StartsWith('{'))
        {
            try
            {
                using var json = JsonDocument.Parse(corpo);
                var raiz = json.RootElement;
                var ok = raiz.TryGetProperty("ok", out var okElemento) && okElemento.ValueKind == JsonValueKind.True;
                int? linha = raiz.TryGetProperty("linha", out var linhaElemento) && linhaElemento.TryGetInt32(out var l) ? l : null;
                var erro = raiz.TryGetProperty("erro", out var erroElemento) ? erroElemento.GetString() : null;
                var detalhe = raiz.TryGetProperty("detalhe", out var detalheElemento) ? detalheElemento.ToString() : null;

                if (ok)
                {
                    return ResultadoPlanilha.Ok(linha);
                }

                return ResultadoPlanilha.Falha(erro switch
                {
                    "token_invalido" => "O token não confere com o da planilha. Use \"Copiar script\" nas Configurações e cole o script de novo na planilha.",
                    "aba_nao_encontrada" => $"A aba \"{detalhe}\" não existe na planilha. Confira o nome em \"aba\" no mapeamento.",
                    "falha" => $"O script da planilha deu erro: {detalhe}",
                    _ => $"A planilha recusou o envio ({erro ?? "sem motivo informado"}).",
                });
            }
            catch (JsonException)
            {
                // cai no tratamento de resposta inesperada
            }
        }

        if (status is 401 or 403 || corpo.Contains("accounts.google.com", StringComparison.OrdinalIgnoreCase))
        {
            return ResultadoPlanilha.Falha(
                "A planilha não aceitou o envio. Confira se o App da Web está publicado com \"Executar como: Eu\" e " +
                "\"Quem pode acessar: Qualquer pessoa\".");
        }

        if (status == 404)
        {
            return ResultadoPlanilha.Falha("URL do App da Web não encontrada. Confira se copiou o link da implantação atual (termina em /exec).");
        }

        return ResultadoPlanilha.Falha($"A planilha respondeu algo inesperado (HTTP {status}). Confira se o script colado é o do app e se a implantação está ativa.");
    }
}
