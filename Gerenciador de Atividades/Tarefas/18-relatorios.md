# 18 – Relatórios: por Atividade, por Projeto e por Tipo

**Fase:** 1 – MVP · **Status:** ✅ Concluída · **Depende de:** 10, 16 · **Referência:** CLAUDE.md §4.6

## Objetivo
Tela de totalizadores respeitando os filtros, com drill-down para a listagem.

## Escopo
- [ ] Instalar `LiveChartsCore.SkiaSharpView.WPF` (LiveCharts2).
- [x] `Services/RelatorioService.cs` retornando `record`s: por Atividade (chave, rótulo, lançamentos, total HH:MM:SS e minutos, primeiro/último dia, não registrado), por Projeto (com linha "Geral"), por Tipo (total e %).
- [x] `RelatoriosPage` com abas/segmentos: Atividade | Projeto | Tipo; reaproveita a barra de filtros (padrão ciclo atual).
- [x] Gráfico de barras/rosca simples para Projeto e Tipo; tabela ordenável para todos.
- [x] Duplo clique numa linha → navega para Atividades com filtro correspondente (chave/projeto/tipo).
- [x] Na listagem: menu de contexto "Ver total desta atividade" (abre o relatório já filtrado ou mostra um popup com o total).
- [x] Botão "Copiar tabela" (texto tabulado, cola no Excel).

## Arquivos previstos
- `Services/RelatorioService.cs`
- `Views/Pages/RelatoriosPage.xaml`
- `ViewModels/RelatoriosViewModel.cs`

## Critérios de aceite
- [x] Duas atividades começando com `FSL-123` aparecem somadas em uma linha.
- [x] Totais por Projeto somam o mesmo que o rodapé da listagem com os mesmos filtros.
- [x] Drill-down abre a listagem filtrada corretamente.

## Notas de implementação
- **Sem LiveCharts2:** os gráficos são barras horizontais desenhadas no próprio XAML (proporcionais ao maior total, na cor do projeto/tipo). Evita dependência pesada e fica consistente nos temas claro/escuro.
- Indicadores no topo: tempo total (e minutos), lançamentos, não registrado, dias com lançamento, média por dia.
- Abas: Por atividade (grade ordenável) | Por projeto | Por tipo. Duplo clique abre a listagem com os mesmos filtros + o item clicado (`FiltrosViewModel.CopiarDe`). No detalhamento por atividade, a listagem é filtrada pela busca do código (ex.: "FSL-123") ou da descrição.
- "Ver total desta atividade" na listagem (menu de contexto): mostra o total na listagem atual e em todos os ciclos.
- Verificado pelo usuário em 12/10/2026.
