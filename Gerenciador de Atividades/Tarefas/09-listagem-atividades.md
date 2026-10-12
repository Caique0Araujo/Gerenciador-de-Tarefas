# 09 – Listagem de atividades

**Fase:** 1 – MVP · **Status:** ✅ Concluída · **Depende de:** 05, 06, 07, 08 · **Referência:** CLAUDE.md §4.1

## Objetivo
Exibir as atividades em uma grade moderna, agrupada por dia, com totalizador no rodapé.

## Escopo
- [x] `AtividadesPage` com `DataGrid` (WPF-UI) e colunas: Data, Projeto (etiqueta com sigla; "Geral" quando vazio; tooltip com nome), Tipo (etiqueta colorida), Descrição, Tempo (HH:MM:SS), Minutos, Ciclo, Registrado (checkbox), Observações (ícone + tooltip).
- [x] Agrupamento por dia via `CollectionViewSource` com cabeçalho "Seg, 12/10 — 07:45:00", recolhível.
- [x] Ordenação por coluna; padrão data desc (e criação desc dentro do dia).
- [x] Rodapé: quantidade, tempo total, tempo não registrado — sempre do que está filtrado.
- [x] Seleção múltipla; duplo clique/Enter abre edição (o painel vem na tarefa 11 — aqui só o comando).
- [x] Estado vazio amigável com dica do Ctrl+N.
- [x] Carregamento assíncrono sem travar a UI; por enquanto carrega só o ciclo atual (filtros vêm na tarefa 10).
- [ ] Dados de exemplo opcionais em modo DEBUG para testar o layout.

## Arquivos previstos
- `Views/Pages/AtividadesPage.xaml`
- `ViewModels/AtividadesViewModel.cs`
- `ViewModels/AtividadeItemViewModel.cs`

## Critérios de aceite
- [x] Ao abrir, a grade mostra as atividades do ciclo atual agrupadas por dia.
- [x] Totais do rodapé e dos cabeçalhos de dia batem com a soma das linhas.
- [x] Atividade sem projeto aparece como "Geral".
- [x] Visual consistente nos temas claro e escuro.

## Notas de implementação
- Grade `ui:DataGrid` virtualizada (inclusive com agrupamento) e página sem a rolagem automática do WPF-UI (`ScrollViewer.CanContentScroll="False"`), para a grade rolar sozinha.
- **Coluna Data removida:** a data aparece no cabeçalho de cada dia ("Hoje · seg, 12/10", "Ontem · ...", "Sex, 09/10"), junto com quantidade e total do dia.
- Ordenar por uma coluna ordena **dentro de cada dia**; os dias continuam do mais recente para o mais antigo.
- "Registrado" aparece como ícone (✔). Marcar/desmarcar direto na grade fica na tarefa 15.
- Projeto "Geral" aparece com etiqueta neutra (sem cor).
- Dados de exemplo em DEBUG não foram criados: o painel da tarefa 11 já permite cadastrar.
- Verificado pelo usuário em 12/10/2026.
