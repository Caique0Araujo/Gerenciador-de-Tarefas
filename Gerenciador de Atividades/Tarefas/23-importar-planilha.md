# 23 – Importar da planilha atual

**Fase:** 2 – Produtividade · **Status:** ⬜ Pendente · **Opcional** · **Depende de:** 21 · **Referência:** CLAUDE.md §4.9

## Objetivo
Trazer o histórico da planilha existente para o app.

## Escopo
- [ ] **Antes de começar:** obter um exemplo da planilha atual (colunas e formatos) e registrar aqui o mapeamento.
  Tarefa **opcional**: nenhuma outra depende dela. Sem a planilha, pode ser pulada ou feita como importação de CSV genérica com mapeamento manual de colunas.
- [ ] Instalar `ClosedXML` (para .xlsx); suportar também CSV.
- [ ] Assistente de importação: escolher arquivo → mapear colunas (Data, Tipo, Projeto, Descrição, Tempo/Minutos, Ciclo/Sprint, Registrado, Observações) → pré-visualizar → importar.
- [ ] Criar automaticamente tipos/ciclos inexistentes (com confirmação); projeto detectado pela sigla na descrição quando a coluna não existir.
- [ ] Relatório final: importadas, ignoradas (com motivo).

## Arquivos previstos
- `Services/ImportacaoService.cs`
- `Views/Dialogos/ImportacaoDialog.xaml`

## Critérios de aceite
- [ ] A planilha real importa sem perda de linhas válidas.
- [ ] Linhas com erro são listadas com o motivo.

## Notas de implementação
_Registrar aqui decisões, desvios do plano e pendências encontradas durante a implementação._
