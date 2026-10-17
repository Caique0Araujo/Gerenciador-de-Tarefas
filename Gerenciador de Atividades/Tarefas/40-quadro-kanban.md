# 40 – Visualização em quadro Kanban (alternativa à lista)

**Fase:** 2 – Backlog do uso · **Status:** ✅ Concluída (verificada pelo usuário em 17/10/2026) · **Depende de:** 35, 39 · **Referência:** CLAUDE.md §4.1, §4.2, §5
**Origem:** pedido do usuário em 16/10/2026.

## Objetivo
Mostrar as atividades como **cartões em colunas** (Kanban), como alternativa opcional à lista atual, com dois
agrupamentos: **por status** e **por dia** (dias úteis da semana). Inspiração: quadros do Jira, Trello, GitHub
Projects e Azure Boards.

## Alternar entre lista e quadro
- Botões **Lista | Quadro** (ícones) na barra superior da tela de Atividades, ao lado de "Nova atividade".
  Atalho: **Ctrl+L** alterna (confirmado).
- O app lembra a última visualização e o último agrupamento (Configuração).
- Filtros, busca, painel de criar/editar, totais do rodapé, atalhos (Ctrl+N, Ctrl+D, Ctrl+T, Ctrl+R, Ctrl+Enter, Del…)
  e menu de contexto funcionam igual nas duas visualizações.

## Agrupamentos (seletor "Agrupar por" no quadro)
### Por status
- Colunas **A fazer · Executando · Concluída**.
- Dentro da coluna: dia mais recente primeiro e, no mesmo dia, a ordem manual (cartão 35).
- Arrastar um cartão para outra coluna **muda o status** (mesmas regras do seletor do cartão 39: Concluída pausa e soma
  o cronômetro se estiver nele).
- **Concluída mostra só a semana atual** (seg–dom da semana de hoje, além dos filtros); A fazer e Executando mostram
  tudo o que o filtro trouxer. O cabeçalho da coluna deixa isso claro ("Concluída · esta semana").

### Por dia (semana)
- Colunas com os **dias úteis da semana** (seg–sex por padrão, seguindo os "Dias úteis" das Configurações), com o
  título "seg 13/10" e destaque no dia de hoje.
- Navegação de semana no topo: **‹ Semana anterior · Esta semana · Próxima ›** (o filtro de período fica desativado
  nesse modo; a semana escolhida manda).
- Dentro da coluna: a ordem manual do dia (cartão 35); arrastar dentro da coluna reordena.
- Arrastar para outro dia **muda a data** da atividade (vai para o topo do novo dia).
- **Ctrl+arrastar copia** (como no Windows Explorer): cria uma cópia no dia de destino com as mesmas regras do
  "Repetir hoje" (tempo zerado, "A fazer", não registrada, tempo previsto copiado), mas com a data da coluna. O cursor
  mostra o "+" de cópia enquanto o Ctrl está pressionado.
- Atividades lançadas num dia não útil (ex.: sábado) aparecem numa coluna extra "Fim de semana" só se existirem.

## Cartão (inspirado no Jira/Trello)
```
┌──────────────────────────────────┐
▌ FSL  Implementação           ▶  │  ← faixa com a cor do tipo · projeto · tipo · cronômetro
▌ FSL-123 – Ajuste na tela de     │
▌ login do portal                 │  ← descrição (até 3 linhas, o resto no tooltip)
▌                                  │
▌ ◷ 04:32:00 · 272 min   prev 6h  │  ← tempo investido, minutos, previsto (se houver)
▌ ● Executando ˅     ✓ 📝 ☁       │  ← status (seletor do 39) · registrado · observações · planilha
└──────────────────────────────────┘
```
- Cartão cronometrado: borda/realce na cor de destaque e tempo ao vivo.
- Clique seleciona; Ctrl/Shift+clique seleciona vários; duplo clique (ou Enter) abre o painel de edição.
- Botão de copiar minutos/descrição (cartão 36) ao passar o mouse.
- No modo por dia, o status aparece no cartão; no modo por status, aparece a data ("seg 13/10").

## Colunas
- Cabeçalho: nome, quantidade e **total de tempo** da coluna (e "a registrar", se houver).
- Botão **+** no cabeçalho: nova atividade já com o status da coluna (por status) ou a data da coluna (por dia).
- Coluna vazia mostra uma área tracejada "Arraste atividades para cá".
- Colunas com largura fixa (~300px) e rolagem própria; o quadro rola na horizontal se não couber.

## Decisões (usuário, 16/10/2026)
1. **Por dia:** arrastar **move** (muda a data); **Ctrl+arrastar copia** (regras do "Repetir hoje", data da coluna).
2. **Por status:** a coluna **Concluída mostra só a semana atual**.
3. **Ctrl+L** alterna entre lista e quadro.

## Escopo
- [x] Configuração: visualização (Lista/Quadro) e agrupamento (Status/Dia) lembrados.
- [x] `ViewModels/Pages/QuadroViewModel` (colunas, cartões, semana atual, totais) alimentado pela mesma carga da lista.
- [x] `Views/Paineis/QuadroKanban` (UserControl): colunas com `ItemsControl` virtualizado, cartão em DataTemplate.
- [x] Alternância na `AtividadesPage` (lista e quadro no mesmo lugar, painel lateral compartilhado).
- [x] Arrastar e soltar entre colunas (status/data) e dentro da coluna (ordem, no modo por dia), com indicação de onde
      vai cair; Ctrl+arrastar copia no modo por dia; teclado como alternativa (Alt+←/→ move de coluna, Alt+↑/↓ reordena).
- [x] `AtividadeService`: cópia para uma data qualquer (generalizar `CriarCopiaParaHoje`).
- [x] Navegação de semana; coluna extra de fim de semana quando houver lançamentos.
- [x] Seleção (simples/múltipla), duplo clique, menu de contexto e atalhos reaproveitando os comandos da lista.
- [x] Cronômetro ao vivo no cartão; seletor de status (39); copiar (36); botão da planilha (37) se ligado.
- [x] Botão + por coluna.
- [x] Atalhos no F1 e no CLAUDE.md §4.9; descrição no CLAUDE.md §4.1/§5.
- [x] Testes: montagem das colunas por status e por dia (semana, dias úteis, fim de semana), Concluída só da semana
      atual, totais, mover de coluna (status/data/ordem), cópia com Ctrl para outro dia, semana anterior/próxima.

## Critérios de aceite
- [ ] Alternar entre lista e quadro mantém filtros, seleção e painel aberto.
- [ ] Por status: arrastar de "A fazer" para "Concluída" conclui a atividade (pausando o cronômetro se estiver nela).
- [ ] Por dia: as colunas são os dias úteis da semana escolhida; arrastar para outro dia muda a data; Ctrl+arrastar cria
      uma cópia zerada naquele dia; reordenar no dia fica salvo.
- [ ] Por status: Concluída mostra só as atividades concluídas da semana atual.
- [ ] Os totais de cada coluna batem com os da lista com os mesmos filtros.
- [ ] Fechar e abrir o app volta na última visualização.

## Notas de implementação
- **Peças**:
  - `Helpers/QuadroKanban` (puro, testado): `PorStatus` (Concluída só seg–dom da semana de hoje), `PorDia` (dias úteis
    das Configurações; coluna extra "Fim de semana"/"Outros dias" só com lançamentos, sem aceitar soltar),
    `InicioDaSemana`, `TituloDaSemana` e `OrdemAoSoltar` (posição entre os cartões visíveis, mantendo os escondidos por
    filtro no lugar, via `OrdemManual`).
  - `ViewModels/Pages/AtividadesViewModel.Quadro.cs` (parcial): modo lista/quadro, agrupamento, semana, colunas,
    seleção dos cartões, navegação por setas, botão + por coluna, mover de coluna (Alt+←/→) e `SoltarNoQuadroAsync`.
    O quadro usa a mesma carga e os mesmos itens da lista; no modo por dia, a semana substitui o período do filtro.
  - `ColunaQuadroViewModel` (título, quantidade, total HH:MM, "a registrar", realce ao arrastar).
  - `Views/Paineis/QuadroAtividades` (UserControl): barra (Agrupar por Status | Dia; ‹ semana › e "Esta semana"),
    colunas de 300px com rolagem própria (cartões virtualizados) e o cartão.
  - `AtividadeService.CriarCopia(origem, data)` (o "Repetir hoje" passou a usar a mesma rotina).
  - Configuração: `VisualizacaoAtividades` e `AgrupamentoQuadro` (lembrados).
- **Tela**: botões Lista | Quadro ao lado de "Nova atividade" (clicar no já marcado não desmarca); Ctrl+L alterna.
  O menu de contexto virou o recurso `MenuAtividade` (`x:Shared=False`), usado pela grade e pelo quadro.
  A seleção usada pelos comandos é a da grade ou a dos cartões, conforme o modo.
- **Cartão**: faixa com a cor do tipo, etiqueta do projeto, tipo, ▶/⏸, descrição (até 3 linhas), tempo ao vivo e
  minutos com botão de copiar no hover, previsto, seletor de status (cartão 39) em qualquer modo, data (no modo por
  status), ícones de registrado/observações e o botão da planilha (se ligado). Selecionado ou cronometrado: borda de
  destaque. Clique seleciona (Ctrl/Shift soma), duplo clique edita, botão direito abre o menu.
- **Arrastar**: começa depois do deslocamento mínimo do Windows (clique simples não arrasta) e não começa em cima de
  botões/seletor. Coluna realçada enquanto o cartão passa; o cursor mostra o "+" com Ctrl no modo por dia.
  Por status: muda o status (Concluída pausa e soma o cronômetro). Por dia: muda a data (topo do novo dia) e posiciona
  onde foi solto; Ctrl copia. Soltar na mesma coluna reordena o dia. No modo por status não há reordenação manual.
- **Teclado no quadro**: setas andam entre os cartões, Enter/F2 edita, Del exclui, Ctrl+Enter conclui, Alt+S abre o
  seletor de status, Alt+←/→ leva para a coluna ao lado, Alt+↑/↓ reordena no dia, Ctrl+D/R/T como na lista.
- **Desvio**: o modo por status não limita a coluna Concluída por "recolher/mostrar todos" (ficou só a semana atual,
  como decidido). Arrastar não mostra uma linha de inserção, só o realce da coluna.
- Testes: `QuadroKanbanTests` (semana, colunas por status/dia, Concluída da semana, dias úteis, fim de semana,
  posição ao soltar com itens escondidos), `CriarCopia` para outra data e preferências na `ConfiguracaoService`.
  Arrastar, seleção e teclado são de interface: conferir no app.
- Correção no primeiro build (16/10/2026): o campo do agrupamento se chamava `_agrupamento`, mesmo nome do
  `IAgrupamentoService` já existente no `AtividadesViewModel`; renomeado para `_tipoAgrupamento` (propriedade
  `TipoAgrupamento`).
