# 24 – Exportação CSV/Excel

**Fase:** 2 – Produtividade · **Status:** ⬜ Pendente · **Depende de:** 18 · **Referência:** CLAUDE.md §4.6

## Objetivo
Exportar listagem e relatórios.

## Escopo
- [ ] Exportar a listagem filtrada e cada relatório para `.xlsx` (ClosedXML, com cabeçalho formatado e totais) e `.csv` (UTF-8 com BOM, separador `;`).
- [ ] Botão Exportar na listagem e nos relatórios; abrir o arquivo/pasta após exportar (opcional).

## Arquivos previstos
- `Services/ExportacaoService.cs`

## Critérios de aceite
- [ ] Arquivo abre no Excel com acentos, datas e tempos corretos.
- [ ] Totais do arquivo batem com a tela.

## Notas de implementação
_Registrar aqui decisões, desvios do plano e pendências encontradas durante a implementação._
