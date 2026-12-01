using System.Text.Json;
using System.Text.RegularExpressions;
using Gerenciador_de_Atividades.Helpers;
using Gerenciador_de_Atividades.Models;

namespace Gerenciador_de_Atividades.Services.Planilha;

/// <summary>Como a planilha deve tratar o valor da célula.</summary>
public enum TipoCelula
{
    Texto,
    Numero,
    Data,

    /// <summary>Data e hora (ex.: a coluna "Carimbo de data/hora" de planilhas de formulário).</summary>
    DataHora,
}

/// <summary>Célula pronta para gravar: letra da coluna, valor (texto, número, data "yyyy-MM-dd" ou data e hora "yyyy-MM-ddTHH:mm:ss") e tipo.</summary>
public sealed record CelulaPlanilha(string Coluna, object Valor, TipoCelula Tipo);

/// <summary>Uma coluna do mapeamento já interpretada: letra, modelo (ex.: "Sprint {Ciclo}") e tipo.</summary>
public sealed record ColunaMapeamento(string Letra, string Modelo, TipoCelula Tipo);

/// <summary>Campo da atividade disponível nos modelos (lista de ajuda das Configurações).</summary>
public sealed record CampoMapeamento(string Nome, string Exemplo);

/// <summary>Mapeamento de um destino, já validado.</summary>
public sealed class ConfiguracaoMapeamento
{
    public required string Aba { get; init; }

    /// <summary>Coluna usada para achar a próxima linha vazia (sempre uma das colunas preenchidas pelo mapeamento).</summary>
    public required string ColunaReferencia { get; init; }

    public required IReadOnlyDictionary<string, string> Fixos { get; init; }

    /// <summary>Colunas com conteúdo (as deixadas vazias no JSON não entram: o que já existe nelas não é tocado).</summary>
    public required IReadOnlyList<ColunaMapeamento> Colunas { get; init; }
}

/// <summary>
/// Mapeamento das colunas da planilha (tarefa 37): JSON configurável com aba, coluna de referência, valores fixos e
/// colunas. Cada coluna tem um modelo que mistura texto com campos da atividade (<c>{Campo}</c> ou
/// <c>{Campo:formato}</c>) e com os fixos (<c>{NomeDoFixo}</c>).
/// </summary>
public static partial class MapeamentoPlanilha
{
    /// <summary>Mapeamento de exemplo (botão "Restaurar exemplo").</summary>
    public const string Exemplo = """
        {
          // Nome da aba (guia) da planilha
          "aba": "Página1",
          // Coluna usada para achar a próxima linha vazia (precisa estar preenchida em toda linha registrada)
          "colunaReferencia": "A",
          // Valores fixos, usados nas colunas como {Responsavel}
          "fixos": {
            "Responsavel": "Seu nome"
          },
          // Uma entrada por coluna, a partir da A. Use { "valor": "" } para pular uma coluna.
          // {Agora} = data e hora do envio (como o "Carimbo de data/hora" de uma planilha de formulário).
          "colunas": [
            { "valor": "{Agora}", "tipo": "datahora" },
            { "valor": "{Data}", "tipo": "data" },
            { "valor": "{Responsavel}" },
            { "valor": "{ProjetoRotulo}" },
            { "valor": "{Descricao}" },
            { "valor": "{Minutos}", "tipo": "numero" },
            { "valor": "{Observacoes}" }
          ]
        }
        """;

    private static readonly CultureInfo PtBr = CultureInfo.GetCultureInfo("pt-BR");

    private static readonly JsonSerializerOptions OpcoesJson = new()
    {
        PropertyNameCaseInsensitive = true,
        ReadCommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true,
    };

    /// <summary>Campos da atividade que podem ser usados nos modelos.</summary>
    public static IReadOnlyList<CampoMapeamento> Campos { get; } =
    [
        new("Agora", "15/10/2026 18:42:07 (data e hora do envio; use com \"tipo\": \"datahora\")"),
        new("Data", "15/10/2026 (data da atividade; aceita formato: {Data:dd/MM/yyyy}, {Data:MM/yyyy}…)"),
        new("DiaSemana", "qui"),
        new("Tipo", "Implementação"),
        new("Projeto", "FalconSL (vazio se não houver)"),
        new("ProjetoSigla", "FSL (vazio se não houver)"),
        new("ProjetoRotulo", "FSL, o nome do projeto ou \"Geral\""),
        new("Descricao", "FSL-123 – Ajuste login"),
        new("CodigoCard", "FSL-123 (vazio se não houver)"),
        new("DescricaoSemCodigo", "Ajuste login"),
        new("Tempo", "04:32:00"),
        new("Minutos", "272"),
        new("Horas", "4,53 (decimal; aceita formato: {Horas:0.0})"),
        new("TempoPrevisto", "02:00:00 (vazio se não houver)"),
        new("MinutosPrevistos", "120 (vazio se não houver)"),
        new("Ciclo", "Sprint 43"),
        new("Status", "Concluída"),
        new("Observacoes", "texto das observações"),
    ];

    private static readonly HashSet<string> NomesCampos = Campos.Select(c => c.Nome).ToHashSet(StringComparer.OrdinalIgnoreCase);

    [GeneratedRegex(@"\{([A-Za-z_][A-Za-z0-9_]*)(?::([^{}]*))?\}")]
    private static partial Regex Marcador();

    [GeneratedRegex(@"^[A-Za-z]{1,3}$")]
    private static partial Regex LetraValida();

    [GeneratedRegex(@"^[A-Za-z_][A-Za-z0-9_]*$")]
    private static partial Regex NomeFixoValido();

    /// <summary>Mensagem de erro do mapeamento, ou nulo se for válido.</summary>
    public static string? Validar(string? json)
    {
        try
        {
            Interpretar(json);
            return null;
        }
        catch (FormatException ex)
        {
            return ex.Message;
        }
    }

    /// <summary>Interpreta e valida o JSON. Lança <see cref="FormatException"/> com a mensagem para o usuário.</summary>
    public static ConfiguracaoMapeamento Interpretar(string? json)
    {
        if (string.IsNullOrWhiteSpace(json))
        {
            throw new FormatException("Preencha o mapeamento das colunas (use \"Restaurar exemplo\" para começar).");
        }

        Dto? dto;
        try
        {
            dto = JsonSerializer.Deserialize<Dto>(json, OpcoesJson);
        }
        catch (JsonException ex)
        {
            var linha = ex.LineNumber is long l ? $" (linha {l + 1})" : string.Empty;
            throw new FormatException($"O JSON do mapeamento está com erro de formato{linha}. Confira vírgulas, aspas e chaves.");
        }

        if (dto is null)
        {
            throw new FormatException("O mapeamento está vazio.");
        }

        var aba = dto.Aba?.Trim();
        if (string.IsNullOrEmpty(aba))
        {
            throw new FormatException("Informe o nome da aba em \"aba\".");
        }

        var fixos = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var (nome, valor) in dto.Fixos ?? new Dictionary<string, JsonElement>())
        {
            if (!NomeFixoValido().IsMatch(nome))
            {
                throw new FormatException($"Nome de fixo inválido: \"{nome}\". Use só letras, números e _ (sem espaços nem acentos).");
            }

            if (NomesCampos.Contains(nome))
            {
                throw new FormatException($"O fixo \"{nome}\" tem o mesmo nome de um campo da atividade. Escolha outro nome.");
            }

            fixos[nome] = valor.ValueKind == JsonValueKind.String ? valor.GetString() ?? string.Empty : valor.ToString();
        }

        if (dto.Colunas is not { Count: > 0 })
        {
            throw new FormatException("Informe pelo menos uma coluna em \"colunas\".");
        }

        var colunas = new List<ColunaMapeamento>();
        var usadas = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var indice = 0; // A = 1

        for (var i = 0; i < dto.Colunas.Count; i++)
        {
            var item = dto.Colunas[i] ?? new DtoColuna();
            var posicao = $"coluna {i + 1} da lista";

            if (!string.IsNullOrWhiteSpace(item.Coluna))
            {
                var letra = item.Coluna.Trim();
                if (!LetraValida().IsMatch(letra))
                {
                    throw new FormatException($"Letra de coluna inválida na {posicao}: \"{item.Coluna}\" (use A, B, …, AA).");
                }

                indice = IndiceDaColuna(letra);
            }
            else
            {
                indice++;
            }

            var letraFinal = LetraDaColuna(indice);
            if (!usadas.Add(letraFinal))
            {
                throw new FormatException($"A coluna {letraFinal} aparece mais de uma vez no mapeamento.");
            }

            var tipo = (item.Tipo?.Trim().ToLowerInvariant()) switch
            {
                null or "" or "texto" => TipoCelula.Texto,
                "numero" or "número" => TipoCelula.Numero,
                "data" => TipoCelula.Data,
                "datahora" or "data e hora" or "data_hora" => TipoCelula.DataHora,
                _ => throw new FormatException($"Tipo inválido na coluna {letraFinal}: \"{item.Tipo}\" (use texto, numero, data ou datahora)."),
            };

            var modelo = item.Valor ?? string.Empty;
            foreach (Match marcador in Marcador().Matches(modelo))
            {
                var nome = marcador.Groups[1].Value;
                if (!NomesCampos.Contains(nome) && !fixos.ContainsKey(nome))
                {
                    throw new FormatException($"Campo desconhecido na coluna {letraFinal}: {{{nome}}}. Veja a lista de campos ao lado ou declare-o em \"fixos\".");
                }
            }

            if (modelo.Length > 0)
            {
                colunas.Add(new ColunaMapeamento(letraFinal, modelo, tipo));
            }
        }

        if (colunas.Count == 0)
        {
            throw new FormatException("Todas as colunas estão vazias: preencha pelo menos uma.");
        }

        string referencia;
        if (string.IsNullOrWhiteSpace(dto.ColunaReferencia))
        {
            referencia = colunas[0].Letra;
        }
        else
        {
            referencia = dto.ColunaReferencia.Trim().ToUpperInvariant();
            if (!LetraValida().IsMatch(referencia))
            {
                throw new FormatException($"\"colunaReferencia\" inválida: \"{dto.ColunaReferencia}\" (use a letra da coluna, ex.: A).");
            }

            if (colunas.All(c => c.Letra != referencia))
            {
                throw new FormatException(
                    $"A coluna de referência ({referencia}) precisa ser uma das colunas preenchidas pelo mapeamento: " +
                    "é por ela que o app acha a próxima linha vazia.");
            }
        }

        return new ConfiguracaoMapeamento
        {
            Aba = aba,
            ColunaReferencia = referencia,
            Fixos = fixos,
            Colunas = colunas,
        };
    }

    /// <summary>
    /// Monta as células da linha para a atividade. Lança <see cref="FormatException"/> se um valor "numero"/"data" não
    /// puder ser convertido ou se a coluna de referência ficar vazia (a próxima linha seria calculada errado).
    /// </summary>
    public static IReadOnlyList<CelulaPlanilha> Montar(
        ConfiguracaoMapeamento config,
        AtividadeDetalhe atividade,
        string? codigoCard,
        DateTime? agora = null)
    {
        var valores = ValoresDaAtividade(atividade, codigoCard, agora ?? DateTime.Now);
        foreach (var (nome, valor) in config.Fixos)
        {
            valores[nome] = valor;
        }

        var celulas = new List<CelulaPlanilha>();
        foreach (var coluna in config.Colunas)
        {
            var celula = MontarCelula(coluna, valores);
            if (coluna.Letra == config.ColunaReferencia && celula.Valor is string { Length: 0 } or null)
            {
                throw new FormatException(
                    $"A coluna de referência ({coluna.Letra}) ficaria vazia para esta atividade, e o próximo registro " +
                    "cairia na mesma linha. Use na referência uma coluna sempre preenchida (ex.: {Agora} ou {Data}).");
            }

            celulas.Add(celula);
        }

        return celulas;
    }

    /// <summary>Substitui os marcadores do modelo pelos valores.</summary>
    public static string Resolver(string modelo, IReadOnlyDictionary<string, object?> valores) =>
        Marcador().Replace(modelo, m =>
        {
            var formato = m.Groups[2].Success ? m.Groups[2].Value : null;
            return Formatar(valores.TryGetValue(m.Groups[1].Value, out var valor) ? valor : null, formato);
        });

    /// <summary>Valores dos campos para uma atividade (chaves sem diferenciar maiúsculas).</summary>
    public static Dictionary<string, object?> ValoresDaAtividade(AtividadeDetalhe a, string? codigoCard, DateTime agora)
    {
        var minutos = Tempo.MinutosArredondados(a.DuracaoSegundos);
        return new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase)
        {
            ["Agora"] = new DateTime(agora.Year, agora.Month, agora.Day, agora.Hour, agora.Minute, agora.Second),
            ["Data"] = a.Data,
            ["DiaSemana"] = a.Data is DateOnly dia ? FormatoData.DiaSemanaCurto(dia) : string.Empty,
            ["Tipo"] = a.TipoNome,
            ["Projeto"] = a.ProjetoNome ?? string.Empty,
            ["ProjetoSigla"] = a.ProjetoSigla ?? string.Empty,
            ["ProjetoRotulo"] = a.ProjetoRotulo,
            ["Descricao"] = a.Descricao.Trim(),
            ["CodigoCard"] = codigoCard ?? string.Empty,
            ["DescricaoSemCodigo"] = RemoverCodigo(a.Descricao, codigoCard),
            ["Tempo"] = Tempo.FormatarHHMMSS(a.DuracaoSegundos),
            ["Minutos"] = minutos,
            ["Horas"] = Math.Round(minutos / 60m, 2),
            ["TempoPrevisto"] = a.TempoPrevistoSegundos is int p ? Tempo.FormatarHHMMSS(p) : string.Empty,
            ["MinutosPrevistos"] = a.TempoPrevistoSegundos is int pm ? Tempo.MinutosArredondados(pm) : string.Empty,
            ["Ciclo"] = a.CicloNome,
            ["Status"] = a.Status.Nome(),
            ["Observacoes"] = a.Observacoes?.Trim() ?? string.Empty,
        };
    }

    /// <summary>"FSL-123 – Ajuste login" → "Ajuste login" (tira o código e o separador do começo).</summary>
    public static string RemoverCodigo(string descricao, string? codigo)
    {
        var texto = descricao.Trim();
        if (string.IsNullOrEmpty(codigo) || !texto.StartsWith(codigo, StringComparison.OrdinalIgnoreCase))
        {
            return texto;
        }

        return texto[codigo.Length..].TrimStart(' ', '–', '—', '-', ':', '|', '.', '\t').Trim();
    }

    /// <summary>"A" → 1, "Z" → 26, "AA" → 27.</summary>
    public static int IndiceDaColuna(string letra)
    {
        var indice = 0;
        foreach (var c in letra.ToUpperInvariant())
        {
            indice = (indice * 26) + (c - 'A' + 1);
        }

        return indice;
    }

    /// <summary>1 → "A", 26 → "Z", 27 → "AA".</summary>
    public static string LetraDaColuna(int indice)
    {
        var letras = string.Empty;
        while (indice > 0)
        {
            var resto = (indice - 1) % 26;
            letras = (char)('A' + resto) + letras;
            indice = (indice - 1) / 26;
        }

        return letras;
    }

    private static CelulaPlanilha MontarCelula(ColunaMapeamento coluna, IReadOnlyDictionary<string, object?> valores)
    {
        // Modelo com um único marcador e nada mais: usa o valor "cru" (número/data de verdade, sem reinterpretar texto).
        var unico = Marcador().Match(coluna.Modelo);
        object? cru = unico.Success && unico.Length == coluna.Modelo.Length && !unico.Groups[2].Success
            && valores.TryGetValue(unico.Groups[1].Value, out var v) ? v : null;

        var texto = Resolver(coluna.Modelo, valores);

        switch (coluna.Tipo)
        {
            case TipoCelula.Numero when texto.Trim().Length > 0:
                var numero = cru switch
                {
                    int i => i,
                    decimal d => d,
                    _ => ConverterNumero(texto)
                        ?? throw new FormatException($"A coluna {coluna.Letra} é \"numero\", mas o valor \"{texto}\" não é um número."),
                };
                return new CelulaPlanilha(coluna.Letra, numero, TipoCelula.Numero);

            case TipoCelula.Data when texto.Trim().Length > 0:
                var data = cru switch
                {
                    DateOnly dataCrua => dataCrua,
                    DateTime dataHoraCrua => DateOnly.FromDateTime(dataHoraCrua),
                    _ => ConverterData(texto)
                        ?? throw new FormatException($"A coluna {coluna.Letra} é \"data\", mas o valor \"{texto}\" não é uma data (use dd/MM/aaaa)."),
                };
                return new CelulaPlanilha(coluna.Letra, data.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture), TipoCelula.Data);

            case TipoCelula.DataHora when texto.Trim().Length > 0:
                var dataHora = cru switch
                {
                    DateTime dataHoraCrua => dataHoraCrua,
                    DateOnly dataCrua => dataCrua.ToDateTime(TimeOnly.MinValue),
                    _ => ConverterDataHora(texto)
                        ?? throw new FormatException($"A coluna {coluna.Letra} é \"datahora\", mas o valor \"{texto}\" não é uma data e hora (use dd/MM/aaaa HH:mm:ss)."),
                };
                return new CelulaPlanilha(coluna.Letra, dataHora.ToString("yyyy-MM-dd'T'HH:mm:ss", CultureInfo.InvariantCulture), TipoCelula.DataHora);

            default:
                return new CelulaPlanilha(coluna.Letra, texto, TipoCelula.Texto);
        }
    }

    private static string Formatar(object? valor, string? formato)
    {
        try
        {
            return valor switch
            {
                null => string.Empty,
                DateOnly data => data.ToString(formato ?? "dd/MM/yyyy", PtBr),
                DateTime dataHora => dataHora.ToString(formato ?? "dd/MM/yyyy HH:mm:ss", PtBr),
                IFormattable formatavel when formato is not null => formatavel.ToString(formato, PtBr),
                decimal numero => numero.ToString(PtBr),
                int numero => numero.ToString(CultureInfo.InvariantCulture),
                _ => valor.ToString() ?? string.Empty,
            };
        }
        catch (FormatException)
        {
            throw new FormatException($"Formato inválido: \"{formato}\".");
        }
    }

    private static decimal? ConverterNumero(string texto)
    {
        texto = texto.Trim();

        // Com vírgula: padrão brasileiro ("1.234,5"); sem vírgula: ponto é decimal ("4.5").
        var cultura = texto.Contains(',') ? PtBr : CultureInfo.InvariantCulture;
        return decimal.TryParse(texto, NumberStyles.Number, cultura, out var numero) ? numero : null;
    }

    private static DateOnly? ConverterData(string texto)
    {
        string[] formatos = ["dd/MM/yyyy", "d/M/yyyy", "yyyy-MM-dd", "dd/MM/yy"];
        return DateOnly.TryParseExact(texto.Trim(), formatos, PtBr, DateTimeStyles.None, out var data) ? data : null;
    }

    private static DateTime? ConverterDataHora(string texto)
    {
        string[] formatos = ["dd/MM/yyyy HH:mm:ss", "dd/MM/yyyy HH:mm", "d/M/yyyy H:mm:ss", "d/M/yyyy H:mm", "yyyy-MM-dd'T'HH:mm:ss", "yyyy-MM-dd HH:mm:ss"];
        if (DateTime.TryParseExact(texto.Trim(), formatos, PtBr, DateTimeStyles.None, out var dataHora))
        {
            return dataHora;
        }

        return ConverterData(texto) is DateOnly data ? data.ToDateTime(TimeOnly.MinValue) : null;
    }

    private sealed class Dto
    {
        public string? Aba { get; set; }

        public string? ColunaReferencia { get; set; }

        public Dictionary<string, JsonElement>? Fixos { get; set; }

        public List<DtoColuna?>? Colunas { get; set; }
    }

    private sealed class DtoColuna
    {
        public string? Valor { get; set; }

        public string? Tipo { get; set; }

        public string? Coluna { get; set; }
    }
}
