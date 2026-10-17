# 39 – Trocar o status com um clique (estilo Jira) e "Registrado" concluindo a atividade

**Fase:** 2 – Backlog do uso · **Status:** ✅ Concluída (verificada pelo usuário em 17/10/2026) · **Depende de:** 35 · **Referência:** CLAUDE.md §3.1, §4.1, §4.7, §7
**Origem:** pedido do usuário em 16/10/2026.
**Ordem sugerida:** fazer **antes do 40 (Kanban)**, que reaproveita o seletor de status.

## Objetivo
1. Mudar o status de uma atividade direto na listagem, **clicando na etiqueta de status** e escolhendo numa lista
   (como no Jira), sem abrir o painel nem usar o menu de contexto.
2. **Marcar como registrada passa a marcar como Concluída** automaticamente.

## 1. Seletor de status (estilo Jira)
- A etiqueta da coluna **Status** vira um botão discreto com uma setinha (˅) que aparece ao passar o mouse.
- Clicar abre uma lista com os três status (bolinha colorida + nome), o atual marcado com ✓.
- Escolheu, gravou, sem confirmação. Esc ou clique fora fecha sem mudar.
- Teclado: com a linha selecionada, **Alt+S** abre o seletor; setas + Enter escolhem.
- **Várias linhas selecionadas:** se a linha clicada faz parte da seleção, o status vale para todas (mesma regra do
  botão de copiar do cartão 36).
- Regras ao escolher:
  - **Concluída** = mesma ação do "Concluir" (Ctrl+Enter): se o cronômetro estiver nela, pausa e soma o tempo antes;
  - **Executando** só muda o status (não liga o cronômetro);
  - **A fazer** só muda o status.
- Feito como **controle reutilizável** (`Views/Controles/SeletorStatus`), usado na grade e nos cartões do Kanban (40).
  O combo de Status do painel de edição continua como está.

## 2. Registrado → Concluída
- Marcar como registrada (checkbox da grade, Ctrl+R, botão do rodapé, menu de contexto, checkbox do painel ou envio
  para a planilha do cartão 37) **também muda o status para Concluída**.
- **Desmarcar** o registro **não** muda o status (só vale num sentido).
- Se o cronômetro estiver na atividade, segue a regra do "Concluir": pausa e soma o tempo antes de concluir.
- A regra fica num lugar só (camada de dados/serviço), para valer em todos os caminhos.
- Painel de edição: marcar o checkbox "Já registrada" troca o combo de status para Concluída na hora (o usuário vê
  antes de salvar).
- **Muda uma decisão do cartão 35** ("Registrado continua independente do status"): atualizar o CLAUDE.md §3.1/§7.

## Decisões (usuário, 16/10/2026)
- **Sem migração:** atividades que já estão registradas e não estão Concluídas **ficam como estão**; a regra vale só
  para os registros feitos daqui para frente.

## Escopo
- [x] `Views/Controles/SeletorStatus` (botão-etiqueta + lista em Popup), com estilos de bolinha/cor iguais aos de hoje.
- [x] Grade: coluna Status usando o seletor; Alt+S; regra da seleção múltipla.
- [x] Ação única de "definir status" no ViewModel (reaproveitando `Concluir` para Concluída, com a pausa do cronômetro).
- [x] `DefinirRegistrado(…, true)` também grava `Status = Concluída`; `AtividadeService.Salvar` aplica a mesma regra;
      `RegistroPlanilhaService` herda (já usa `DefinirRegistrado`).
- [x] Fluxo de registrar na grade/rodapé/menu pausa o cronômetro se estiver numa das atividades.
- [x] Painel: checkbox "Já registrada" muda o combo para Concluída.
- [x] Atalho Alt+S no F1 e no CLAUDE.md §4.9; regra nova no CLAUDE.md §7.
- [x] Testes: registrar conclui (1 e várias), desmarcar não mexe, salvar pelo formulário com Registrado conclui,
      planilha com "marcar registrada" conclui, seletor com várias selecionadas, Concluída pelo seletor pausa o cronômetro.

## Critérios de aceite
- [ ] Clicar no status de uma linha e escolher "Executando" muda só aquela linha (ou todas as selecionadas, se ela
      estiver na seleção), sem abrir nada além da lista.
- [ ] Marcar uma atividade "A fazer" como registrada a deixa "Concluída"; desmarcar não volta.
- [ ] Concluir pelo seletor ou pelo registro com o cronômetro ligado nela pausa e soma o tempo.

## Notas de implementação
- **Seletor** (`Views/Controles/SeletorStatus`): `ToggleButton` com a aparência da etiqueta de antes (contorno,
  bolinha, cor por status) + setinha que aparece no hover/aberto. A lista é um `ContextMenu` montado no code-behind
  (bolinha, nome, atual marcado e em negrito), aberto com `PlacementTarget` na etiqueta. Ao abrir, o foco vai para o
  status atual (setas + Enter escolhem; Esc fecha).
  - **Bug corrigido na verificação (16/10/2026):** a primeira versão usava um `Popup` declarado dentro da célula; os
    cliques nas opções subiam pela árvore lógica até a `DataGridCell`, cujo tratador (que roda mesmo com o evento já
    tratado) inicia a seleção de linhas e captura o mouse — o botão da opção nunca recebia o "soltar" e o status não
    mudava. O `ContextMenu` sem pai lógico não repassa os cliques para a grade. Propriedades: `Status`, `Item` e
  `Comando` (recebe um `EscolhaStatus(Item, Status)`); escolher o mesmo status não faz nada.
- Grade: a coluna Status usa o seletor (largura 130 → 145). Por ser botão, clicar nele não muda a seleção, então
  dá para selecionar várias linhas e trocar o status de todas clicando em qualquer uma delas.
- **Alt+S** no `PreviewKeyDown` da grade abre o seletor da linha selecionada.
- `AtividadesViewModel.EscolherStatus`: regra da seleção do cartão 36 (`CopiaListagem.ItensParaCopiar`), ignora as que
  já estão no status escolhido; Concluída usa o mesmo `ConcluirAsync` do Ctrl+Enter (pausa e soma o cronômetro).
- **Registrar conclui**:
  - `AtividadeRepositorio.DefinirRegistrado`: `Status = 2` só na passagem de não registrada → registrada (no SQL
    `Registrado = 0` ainda é o valor antigo). Vale para checkbox, Ctrl+R, rodapé, menu e planilha (cartão 37).
  - `AtividadeService.Salvar`: mesma regra comparando com o que está no banco (nova já registrada nasce Concluída;
    uma que já estava registrada pode ter o status trocado à mão).
  - Painel: marcar "Já registrada" troca o combo para Concluída na hora; desmarcar não volta; com "Registrado", o
    status de uma atividade nova não volta a "A fazer" ao zerar o tempo.
  - Cronômetro: marcar na grade/rodapé/menu pausa (com a pergunta de tempo suspeito) antes; se o usuário cancelar,
    nada é marcado e o checkbox volta. Salvar pelo painel com o cronômetro na atividade também pausa e leva os segundos
    somados para a atividade salva.
  - Sem migração (decisão do usuário): as já registradas ficaram como estavam.
- CLAUDE.md: §3.1 (Status), §4.7, §4.7.1, §4.9 (Alt+S) e regra 9 do §7; F1 com Alt+S.
- Testes: repositório (registrar conclui várias, desmarcar não volta, já registrada mantém o status escolhido),
  serviço (nova registrada nasce concluída, passagem para registrada conclui, já registrada respeita a escolha),
  formulário (marcar troca o combo, desmarcar não volta, nova registrada não volta a "A fazer") e planilha (envio com
  "marcar registrada" conclui). O seletor e o Alt+S são de interface: conferir no app.
