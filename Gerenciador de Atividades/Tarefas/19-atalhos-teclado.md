# 19 – Atalhos de teclado

**Fase:** 1 – MVP · **Status:** ✅ Concluída · **Depende de:** 11, 13, 14, 15, 17 · **Referência:** CLAUDE.md §4.9

## Objetivo
Garantir que todas as ações principais funcionem pelo teclado, de forma consistente.

## Escopo
- [x] Registrar `InputBindings`/`KeyBinding` na janela/página: Ctrl+N, Ctrl+D, Enter/F2, Ctrl+S, Esc, Del, Ctrl+F, Ctrl+R, Ctrl+Shift+D, Ctrl+Z.
- [x] Evitar conflitos quando o foco está em campos de texto (ex.: Del e Ctrl+Z dentro de TextBox não devem excluir atividades).
- [x] Mostrar o atalho no tooltip de cada botão (ex.: "Nova atividade (Ctrl+N)").
- [x] Revisar ordem de tabulação de todos os formulários.
- [x] Diálogo "Atalhos" (F1 ou item no menu) listando todos.

## Arquivos previstos
- `MainWindow.xaml`
- `Views/Pages/AtividadesPage.xaml`
- `Views/Dialogos/AtalhosDialog.xaml`

## Critérios de aceite
- [x] Cada atalho da tabela do §4.9 funciona na tela de Atividades.
- [x] Atalhos não disparam ações erradas enquanto se digita em um campo.

## Notas de implementação
- Atalhos de janela (qualquer tela): `Ctrl+N` (vai para Atividades e abre o painel), `Ctrl+Shift+D` (daily), `F1` (lista de atalhos). Botão de teclado ao lado do "Daily" também abre a lista.
- Atalhos da página Atividades: `Ctrl+S`, `Ctrl+Shift+S`, `Esc`, `Ctrl+F`, `Ctrl+Z`. Atalhos da grade (só com foco nela): `Ctrl+D`, `Ctrl+R`, `Del`, `Enter`/`F2`.
- Conflitos tratados: `Del`, `Ctrl+D`, `Ctrl+R` não agem enquanto se digita (estão na grade); `Ctrl+Z` dentro de um campo desfaz o texto; `Esc` com as sugestões da descrição abertas fecha só as sugestões.
- A lista do F1 fica em `DialogoService.Atalhos` (manter em sincronia com o CLAUDE.md §4.9).
- Ordem de tabulação do painel segue a ordem visual (Descrição → Tipo → Projeto → Tempo → Minutos → Data → Ciclo → Registrado → Observações).
- Verificado pelo usuário em 12/10/2026. MVP concluído.
