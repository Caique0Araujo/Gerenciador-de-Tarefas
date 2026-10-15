namespace Gerenciador_de_Atividades.Services.Planilha;

/// <summary>
/// Script do Google Apps Script que o usuário cola na planilha (Extensões → Apps Script) e publica como App da Web
/// ("Executar como: Eu" · "Quem pode acessar: Qualquer pessoa"). É genérico: o app manda as células prontas; o script
/// confere o token, acha a próxima linha vazia pela coluna de referência e grava.
/// </summary>
public static class ScriptPlanilha
{
    private const string MarcadorToken = "{{TOKEN}}";

    private const string Modelo = """
        // Gerenciador de Atividades – recebe os registros e grava na próxima linha vazia.
        // Como usar: cole este código em Extensões → Apps Script (substituindo o que houver), salve e publique em
        // Implantar → Nova implantação → App da Web · Executar como: Eu · Quem pode acessar: Qualquer pessoa.
        // Copie a URL do App da Web para o destino nas Configurações do Gerenciador de Atividades.
        // O token abaixo é secreto: quem não tiver o token não consegue gravar.
        const TOKEN = '{{TOKEN}}';

        function doPost(e) {
          try {
            const dados = JSON.parse(e.postData.contents);
            if (dados.token !== TOKEN) return resposta({ ok: false, erro: 'token_invalido' });

            const aba = SpreadsheetApp.getActiveSpreadsheet().getSheetByName(dados.aba);
            if (!aba) return resposta({ ok: false, erro: 'aba_nao_encontrada', detalhe: dados.aba });

            const trava = LockService.getScriptLock();
            trava.waitLock(15000); // dois envios ao mesmo tempo não caem na mesma linha
            try {
              const linha = proximaLinhaVazia(aba, dados.colunaReferencia || 'A');
              if (dados.teste) return resposta({ ok: true, linha: linha, teste: true });

              if (linha > aba.getMaxRows()) aba.insertRowsAfter(aba.getMaxRows(), linha - aba.getMaxRows());
              (dados.celulas || []).forEach(function (c) {
                aba.getRange(c.coluna + linha).setValue(converter(c));
              });
              SpreadsheetApp.flush();
              return resposta({ ok: true, linha: linha });
            } finally {
              trava.releaseLock();
            }
          } catch (erro) {
            return resposta({ ok: false, erro: 'falha', detalhe: String(erro) });
          }
        }

        // Linha logo abaixo da última célula com conteúdo VISÍVEL na coluna de referência
        // (fórmulas que mostram vazio contam como vazias).
        function proximaLinhaVazia(aba, coluna) {
          const ultima = aba.getLastRow();
          if (ultima === 0) return 1;
          const valores = aba.getRange(coluna + '1:' + coluna + ultima).getDisplayValues();
          for (var i = valores.length - 1; i >= 0; i--) {
            if (String(valores[i][0]).trim() !== '') return i + 2;
          }
          return 1;
        }

        function converter(c) {
          if (c.tipo === 'numero') return Number(c.valor);
          if (c.tipo === 'data' || c.tipo === 'datahora') {
            // "yyyy-MM-dd" ou "yyyy-MM-ddTHH:mm:ss", no fuso da planilha
            const p = String(c.valor).split(/[-T:]/).map(Number);
            return new Date(p[0], p[1] - 1, p[2], p[3] || 0, p[4] || 0, p[5] || 0);
          }
          var texto = String(c.valor == null ? '' : c.valor);
          // Texto começando com = + - @ viraria fórmula: o apóstrofo força texto (e não aparece na célula).
          return /^[=+\-@]/.test(texto) ? "'" + texto : texto;
        }

        function resposta(objeto) {
          return ContentService.createTextOutput(JSON.stringify(objeto)).setMimeType(ContentService.MimeType.JSON);
        }
        """;

    /// <summary>Script pronto para colar, com o token do destino.</summary>
    public static string Gerar(string token) => Modelo.Replace(MarcadorToken, token);
}
