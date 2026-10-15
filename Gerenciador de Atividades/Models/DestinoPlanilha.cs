namespace Gerenciador_de_Atividades.Models;

/// <summary>
/// Planilha do Google Sheets que recebe os registros de alguns tipos de atividade (tarefa 37).
/// A planilha tem o script do app publicado como App da Web; o app manda as células prontas para a URL.
/// </summary>
public class DestinoPlanilha
{
    public int Id { get; set; }

    public string Nome { get; set; } = string.Empty;

    /// <summary>URL do App da Web (https://script.google.com/.../exec).</summary>
    public string UrlWebApp { get; set; } = string.Empty;

    /// <summary>Token secreto protegido com DPAPI (base64). Ver Services/Planilha/TokenPlanilha.</summary>
    public string? TokenProtegido { get; set; }

    /// <summary>JSON com aba, coluna de referência, valores fixos e colunas. Ver Services/Planilha/MapeamentoPlanilha.</summary>
    public string Mapeamento { get; set; } = string.Empty;

    /// <summary>Tipos de atividade registrados nesta planilha (tabela DestinoPlanilhaTipo).</summary>
    public List<int> TipoIds { get; set; } = [];

    public DateTime CriadoEm { get; set; }

    public DateTime AlteradoEm { get; set; }
}

/// <summary>Registro de um envio bem-sucedido de uma atividade para uma planilha.</summary>
public class EnvioPlanilha
{
    public int Id { get; set; }

    public int AtividadeId { get; set; }

    /// <summary>Nome do destino na hora do envio (o destino pode ser renomeado ou excluído depois).</summary>
    public string DestinoNome { get; set; } = string.Empty;

    /// <summary>Linha preenchida na planilha.</summary>
    public int? Linha { get; set; }

    public DateTime EnviadoEm { get; set; }
}
