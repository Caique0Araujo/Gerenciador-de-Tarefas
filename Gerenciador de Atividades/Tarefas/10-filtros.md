# 10 – Filtros dinâmicos

**Fase:** 1 – MVP · **Status:** ✅ Concluída · **Depende de:** 09 · **Referência:** CLAUDE.md §4.2

## Objetivo
Filtrar a listagem de forma instantânea, com o ciclo atual como padrão.

## Escopo
- [x] Barra de filtros: busca de texto (debounce ~300 ms), atalhos de período (Hoje, Ontem, Esta semana, Semana passada, Este mês, Personalizado), Ciclo (incluindo "Todos"), Projeto (múltipla, com "Geral"), Tipo (múltipla), Registrado (Todos/Sim/Não).
- [x] Filtros ativos exibidos como chips removíveis + "Limpar filtros" (volta ao ciclo atual).
- [x] Aplicação imediata ao mudar qualquer filtro, reconsultando o repositório.
- [x] Seletor de ciclo da barra superior sincronizado com o filtro de ciclo.
- [x] Lembrar o último filtro usado na sessão (não entre execuções: ao abrir sempre volta ao ciclo atual).

## Arquivos previstos
- `Views/Controles/BarraFiltros.xaml`
- `ViewModels/FiltrosViewModel.cs`

## Critérios de aceite
- [x] Ao abrir o app, só o ciclo atual aparece.
- [x] Combinar filtros (ex.: FSL + Não registradas + Esta semana) retorna o esperado.
- [x] Remover um chip remove só aquele filtro.
- [x] Busca por parte da descrição ou das observações funciona sem travar.

## Notas de implementação
- `ViewModels/FiltrosViewModel.cs` (reutilizável pelos relatórios na tarefa 18) + `Views/Controles/BarraFiltros.xaml`.
- Projeto e Tipo: botões com menu de múltipla escolha (o menu fica aberto enquanto marca); o botão mostra o resumo ("Projeto: FSL", "Tipo (2)").
- Período: Qualquer data, Hoje, Ontem, Esta semana, Semana passada, Este mês, Mês passado, Personalizado (semana de segunda a domingo).
- "Limpar filtros" só aparece quando há algo além do padrão (ciclo atual).
- **Decisão:** o botão de ciclo da barra superior continua sendo o *ciclo atual* (iniciar/gerenciar). Para ver outro ciclo, usa-se o filtro de ciclo da listagem. Se o filtro estiver no ciclo atual e um novo ciclo for iniciado, o filtro acompanha o novo ciclo.
- O filtro é mantido durante a sessão (a página não é recriada) e volta ao ciclo atual ao reabrir o app.
- Verificado pelo usuário em 12/10/2026.
