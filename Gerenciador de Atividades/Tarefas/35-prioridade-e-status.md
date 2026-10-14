# 35 – Ordem manual (prioridade) e status (com "Executando" automático pelo cronômetro)

**Fase:** 2 – Backlog do uso · **Status:** ✅ Concluída (verificada pelo usuário em 14/10/2026) · **Depende de:** 22 · **Referência:** CLAUDE.md §3.1, §4.1, §4.2, §4.8
**Origem:** anotação do usuário em 13/10/2026: *"alguma forma de organizar as atividades por prioridade e um status de 'executando' (automaticamente fica ativo quando o usuário clicar pra despausar o cronômetro, mas não tira o status caso ele pause)"*.

## Objetivo
Organizar o trabalho do dia: **reordenar as atividades manualmente** na listagem (a ordem é a prioridade) e acompanhar o
**status** de cada uma, com **"Executando" ligado automaticamente** quando o cronômetro é iniciado/retomado — e
**mantido** quando o cronômetro é pausado (pausar não significa terminar).

## Decisões (confirmadas pelo usuário em 13/10/2026)

### Status
| Status | Quando |
|---|---|
| **A fazer** | Atividade criada **sem tempo** (planejamento). |
| **Executando** | Ligado automaticamente ao **iniciar/retomar o cronômetro**. Pausar **não** muda. Também pode ser escolhido à mão. |
| **Concluída** | Escolhido pelo usuário, ou automático ao criar uma atividade **já com tempo**. |

- **Atividades existentes na migração:** as de **hoje** (data da migração) ficam **A fazer**; as de **antes de hoje** ficam **Concluída**.
- **Criar com tempo** → nasce **Concluída**; **sem tempo** → **A fazer**.
- **Concluir com o cronômetro ligado** → pausa o cronômetro e **soma o tempo**.
- **Registrado** continua independente do status (marcar como registrada não conclui, e vice-versa).

### Prioridade = ordem manual
- **Não haverá níveis** (Alta/Média/Baixa) nem campo visível de prioridade: a prioridade é a **posição na lista**, reorganizada na própria interface.
- Para a ordem **não se perder** ao fechar o app ou trocar de filtro, ela é guardada numa coluna interna (`Ordem`), sem aparecer na tela.
- A ordem vale **dentro de cada dia** (os dias continuam do mais recente para o mais antigo).
- Formas de reordenar:
  - **Alt+↑ / Alt+↓** na atividade selecionada (e itens "Mover para cima / para baixo" no menu de contexto);
  - **arrastar e soltar** a linha dentro do mesmo dia (se a grade agrupada permitir sem perder a virtualização; senão fica só o teclado/menu).
- Atividade nova entra no **topo** do seu dia (como hoje); "Repetir hoje" de várias mantém a ordem relativa entre elas.
- Clicar no cabeçalho de uma coluna continua ordenando temporariamente; um item "Voltar à ordem manual" (ou clicar de novo) restaura.

## Escopo
- [x] Migração `004_OrdemStatus.sql`:
  - coluna `Status INTEGER NOT NULL` (0 = A fazer, 1 = Executando, 2 = Concluída) com a regra da migração (hoje → A fazer; antes → Concluída);
  - coluna `Ordem INTEGER NOT NULL` inicializada pela ordem atual (mais recente primeiro dentro do dia);
  - índice `(Data, Ordem)`.
- [x] Modelo, repositórios (listagem ordenada por `Data DESC, Ordem`), `AtividadeService` (status padrão ao criar; concluir).
- [x] Repositório: `Reordenar(data, idsNaNovaOrdem)` em transação; nova atividade recebe a menor ordem do dia (topo).
- [x] Cronômetro: `Iniciar` marca a atividade como **Executando**; `Pausar` não altera.
- [x] Ação **Concluir** (menu de contexto, atalho — sugestão `Ctrl+Enter`; botão no painel): muda para Concluída e pausa/soma o cronômetro se estiver nela.
- [x] Grade: coluna/etiqueta **Status** (A fazer / Executando / Concluída) com destaque da linha **Executando**; reordenação por Alt+↑/↓, menu e, se viável, arrastar.
- [x] Painel: campo **Status**.
- [x] Barra de filtros: **Status** (múltipla escolha, com chips).
- [x] Atalhos no F1 e no CLAUDE.md §4.9.
- [x] Testes: migração (regra hoje/antes), status padrão ao criar, iniciar → Executando, pausar mantém, concluir pausa e soma, reordenar persiste.

## Critérios de aceite
- [x] Iniciar o cronômetro numa atividade "A fazer" muda o status para **Executando**; pausar mantém **Executando**.
- [x] "Concluir" muda para **Concluída** (e pausa o cronômetro se estiver ligado, conforme decisão).
- [x] Alt+↑/↓ muda a posição da atividade dentro do dia e a ordem continua igual depois de fechar e abrir o app.
- [x] Criar com tempo → Concluída; sem tempo → A fazer.
- [x] Filtrar por "Executando" mostra só essas atividades.
- [x] Após a migração: atividades de hoje aparecem como A fazer e as anteriores como Concluída.

## Notas de implementação
- Migração `004_OrdemStatus.sql`: `Status` (hoje → A fazer; antes → Concluída, pela data local da migração) e `Ordem` (mais recente primeiro no dia, como a listagem já mostrava), índice `(Data, Ordem)`.
- Listagem ordenada por `Data DESC, Ordem, Id DESC`. Nova atividade recebe `MIN(Ordem) - 1` do dia (topo); ao **mudar a data** numa edição, ela vai para o topo do novo dia; no mesmo dia mantém a posição. Desfazer exclusão restaura a ordem original.
- Repositório: `ListarIdsDoDia`, `Reordenar` (transação) e `DefinirStatus`. Helper `Helpers/OrdemManual.Mover` troca de lugar com a **vizinha visível**: com filtro ativo, as atividades escondidas entre as duas mantêm a posição relativa.
- Cronômetro: `Iniciar` marca **Executando** (inclusive se estava Concluída); `Pausar` não mexe no status.
- Formulário: combo **Status**. Em atividade nova o status acompanha o tempo (com tempo → Concluída, sem → A fazer) até o usuário escolher à mão; na edição o tempo não muda o status.
- **Concluir** (`Ctrl+Enter` na grade, menu de contexto): se o cronômetro estiver na atividade, pausa pelo fluxo normal (com a pergunta de tempo suspeito) e soma; se o usuário cancelar a pausa, não conclui. Menu "Status ▸ A fazer / Executando / Concluída" para as selecionadas.
- Grade: coluna **Status** (etiqueta com contorno e bolinha: cinza A fazer, cor de destaque Executando, verde Concluída) e Descrição em negrito quando Executando. Alt+↑/↓ tratados no `PreviewKeyDown` (com Alt a tecla vem em `SystemKey`); depois de reordenar o foco volta à linha, então dá para apertar várias vezes seguidas.
- Clique no cabeçalho: crescente → decrescente → **volta à ordem manual** (3º clique). Ao recarregar a grade, as setas de ordenação dos cabeçalhos são limpas.
- "Repetir hoje" de várias cria as cópias de baixo para cima, então elas mantêm a mesma ordem relativa das originais.
- **Arrastar e soltar não foi feito**: na grade agrupada e virtualizada o risco de bugs é alto; ficou o teclado e o menu. O painel não ganhou botão "Concluir" (o combo de Status resolve).
- Filtro **Status** (múltipla escolha, com chips) na barra de filtros; vale também nos relatórios.
- Atalhos no F1 (`DialogoService.Atalhos`) e no CLAUDE.md §4.9; campos novos no CLAUDE.md §3.1.
- Testes: migração 004 (hoje/antes, ordem), topo do dia, reordenar persiste, mudança de data, restaurar, filtro e `DefinirStatus`, cronômetro (iniciar → Executando, pausar mantém, concluída volta a executando), formulário (status automático/manual, ordem preservada), filtros (status + chip + limpar) e `OrdemManual`.
