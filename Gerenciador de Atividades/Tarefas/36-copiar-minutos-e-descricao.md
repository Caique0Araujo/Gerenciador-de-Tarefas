# 36 – Copiar minutos e descrição direto da listagem

**Fase:** 2 – Backlog do uso · **Status:** ✅ Concluída (verificada pelo usuário em 15/10/2026) · **Depende de:** 09, 35 · **Referência:** CLAUDE.md §4.1
**Origem:** pedido do usuário em 14/10/2026: *"uma forma fácil de copiar a minutagem e a descrição de cada atividade na listagem, de forma individual"*.

## Objetivo
Lançar uma atividade no sistema oficial é copiar **descrição** e **minutos** de cada linha. Hoje só dá para copiar
os minutos pelo painel de edição. Este cartão permite copiar cada um dos dois direto da grade, com 1 clique ou 1 atalho,
sem abrir o painel.

## Opções (para o usuário decidir)

### A) Botão de copiar ao passar o mouse — ⭐ recomendada
Um ícone pequeno de copiar 📋 aparece **dentro da célula** de Descrição e de Minutos quando o mouse passa sobre a linha
(ou quando a linha está selecionada). Clicou, copiou: aparece a notificação "Copiado: 272".
- ✅ 1 clique, fica no lugar do dado e não polui a grade (o ícone só aparece no hover).
- ✅ Não atrapalha selecionar, dar duplo clique para editar nem a navegação por teclado.
- ⚠️ É preciso passar o mouse na linha para ver o botão (quem usa sabe que ele está lá).

### B) Botões sempre visíveis
Igual à A, mas os ícones ficam visíveis o tempo todo, ou numa coluna estreita de ações no fim.
- ✅ Óbvio de achar.
- ⚠️ Com muitas linhas a grade fica carregada de ícones repetidos.

### C) Célula como caixa de texto somente leitura
O texto da célula vira selecionável: dá para clicar, arrastar e dar Ctrl+C.
- ✅ Permite copiar **só um trecho** da descrição.
- ❌ São 3 ações (clicar, selecionar, Ctrl+C) contra 1 das outras opções.
- ❌ Briga com a grade: clicar no texto não seleciona a linha direito, o duplo clique para editar passa a selecionar a
  palavra, e as setas do teclado ficam presas dentro do texto. Na grade agrupada e virtualizada isso dá bug.
- Não recomendada.

### D) Atalhos de teclado + menu de contexto — complemento de qualquer opção
- `Ctrl+C` na grade → copia a **descrição** da selecionada.
- `Ctrl+Shift+C` → copia os **minutos**.
- Menu de contexto (botão direito): "Copiar descrição", "Copiar minutos".
- ✅ É o mais rápido para quem já navega pela grade com as setas.
- Decidir o que fazer com várias selecionadas: copiar só a primeira, ou uma por linha (bom para colar numa planilha).

### Extra (opcional) – "Copiar para lançar"
Uma terceira ação que copia os dois juntos, ex.: `FSL-123 – Ajuste login⇥272` (separados por tab, para colar em
duas colunas) ou em duas linhas. Só faz sentido se o sistema oficial aceitar colar assim; senão fica de fora.

**Sugestão:** A + D (botão no hover para o mouse, atalhos para o teclado), sem C.

## Decisões (confirmadas pelo usuário em 14/10/2026)
- **Opção A:** botão de copiar dentro das células de Descrição e Minutos, visível com o mouse sobre a linha ou com a linha selecionada.
- **Várias selecionadas → copia todas:** clicar no botão de uma linha que faz parte da seleção copia o campo de **todas
  as selecionadas**, um por linha, na ordem em que aparecem na grade. Clicar numa linha fora da seleção copia só ela.
  Notificação com a quantidade, ex.: "3 descrições copiadas" ou "3 minutagens copiadas".
- **Sem "Copiar para lançar"** e sem atalhos novos (a opção D ficou de fora). O botão direito ganha só os itens de menu
  equivalentes, que seguem a mesma regra da seleção.

## Escopo
- [x] `AtividadesViewModel`: comandos `CopiarDescricao(item)` e `CopiarMinutos(item)` com fallback para a selecionada
      (o atual `CopiarMinutos` do painel passa a se chamar `CopiarMinutosFormulario`, ou é reaproveitado); tratar
      `Clipboard` ocupado (tentar de novo uma vez e avisar se falhar).
- [x] Notificação curta: "Descrição copiada" / "272 minutos copiados".
- [x] Grade: botão de copiar dentro das células de Descrição e Minutos, visível só com o mouse sobre a linha ou com a
      linha selecionada, `Focusable=False` (não rouba o foco nem a seleção) e tooltip com o atalho.
- [x] Regra da seleção: se a linha clicada está entre as selecionadas, copia todas (ordem da grade, `\n` entre elas);
      senão, só a clicada. Montagem do texto num método puro, testável.
- [x] Menu de contexto: "Copiar descrição" e "Copiar minutos" (mesma regra).
- [x] Testes: a descrição vai sem espaços nas pontas; os minutos são os arredondados (04:32:30 → 273), inclusive com
      o cronômetro ligado (tempo ao vivo); várias selecionadas viram uma por linha na ordem da grade; linha fora da
      seleção copia só ela.

## Critérios de aceite
- [x] Com 1 clique, a descrição de qualquer linha vai para a área de transferência, sem abrir o painel.
- [x] Idem para os minutos, no mesmo valor exibido na coluna "Minutos".
- [x] Com 3 linhas selecionadas, clicar no botão de uma delas copia as 3, uma por linha.
- [x] Selecionar linha, duplo clique para editar, reordenar (Alt+↑/↓) e o checkbox "Registrado" continuam funcionando igual.

## Notas de implementação
- `Helpers/CopiaListagem`: regra da seleção (`ItensParaCopiar`) e montagem do texto (`Montar`, um valor por linha com
  `Environment.NewLine`), métodos puros e testados. A "ordem da grade" é a da `ItensView`, então respeita a ordenação
  por coluna que estiver aplicada.
- `AtividadesViewModel`: comandos `CopiarDescricaoDaLinha` e `CopiarMinutosDaLinha` (parâmetro nulo, como no menu de
  contexto, usa a selecionada). O `CopiarMinutos` do painel continua com o mesmo nome e passou a usar o mesmo
  `CopiarParaAreaDeTransferencia`, que tenta de novo uma vez se outro programa estiver segurando a área de
  transferência e mostra erro se falhar de novo.
- Descrição: copiada sem espaços nas pontas. Minutos: o mesmo valor da coluna (arredondado, com o tempo ao vivo do cronômetro).
- Grade: o botão fica num `Border` com o estilo `AreaBotaoCopiar` (gatilhos `IsMouseOver`/`IsSelected` da
  `DataGridRow`), com `Visibility=Hidden` para o texto não pular. Fica à direita na Descrição e à esquerda do número
  em Minutos (a coluna passou de 100 para 110 e virou `DataGridTemplateColumn`, ordenando por `Minutos`). O botão é
  `Focusable=False` e, por ser botão, não mexe na seleção ao ser clicado: dá para selecionar várias linhas e clicar
  no 📋 de qualquer uma delas.
- Menu de contexto: "Copiar descrição" e "Copiar minutos" (mesma regra).
- Sem atalhos novos (decisão do usuário).
- Ajuste pós-verificação (15/10/2026): na coluna Minutos o botão ficava na borda esquerda da célula e parecia
  pertencer à coluna anterior; agora fica colado à esquerda do número (os dois alinhados à direita).
- Segundo ajuste (15/10/2026): o botão passou para **depois** do número, com 6px de respiro; o cabeçalho "Minutos"
  ganhou recuo do tamanho do botão para continuar alinhado com os números (coluna de 110 para 120).
