# 41 – Filtros mais simples (menos informação na tela)

**Fase:** 2 – Backlog do uso · **Status:** ✅ Concluída (verificada pelo usuário em 17/10/2026) · **Depende de:** 10, 40 · **Referência:** CLAUDE.md §4.2
**Origem:** sugestão de um colega do usuário em 17/10/2026: os filtros da listagem estão confusos, com "muita
informação na tela".

## Diagnóstico (como está hoje)
Uma barra sempre aberta com **8 controles** — busca, ciclo, período (+2 datas no personalizado), projeto, tipo, status,
registrado — e, embaixo, uma **segunda linha de chips** que repete o que já está nos combos. Somando os botões
Lista/Quadro, "Nova atividade" e a barra do quadro, são 3 faixas de controles antes da primeira atividade.
Outros pontos que pesam:
- O chip **"Ciclo: Sprint 43" aparece sempre** (o padrão já é o ciclo atual), então a linha de chips nunca some.
- Os combos mostram o valor padrão por extenso ("Registradas e não registradas", "Todos os períodos"), ocupando espaço
  para dizer "nenhum filtro".
- A mesma barra é usada em Relatórios (a mudança vale para as duas telas).

## Como outros apps resolvem
| App | Padrão |
|---|---|
| **Linear, Notion, GitHub Projects** | Só a busca + botão **"Filtro"**; cada filtro aplicado vira um **chip** ("Status: Executando ×"). Nada de combos fixos. |
| **Jira** | Busca + alguns **filtros rápidos** de um clique ("Só meus", "Atualizados recentemente") + "Mais filtros". |
| **Gmail / Outlook** | Caixa de busca única; as opções avançadas ficam num painel que abre pela setinha da busca. |
| **Azure DevOps** | Botão de **funil** que mostra/esconde a barra de filtros inteira. |

## Opções
### A) Busca + botão "Filtros" + chips (estilo Linear/Notion) — ⭐ recomendada
```
[🔍 Buscar...            ] [Sprint 43 ˅] [⚲ Filtros (2) ˅]        [≡|▦] [+ Nova atividade]
 Status: Executando ×   Não registradas ×   Limpar
```
- Fica visível só o que se usa toda hora: **busca** e **ciclo** (combo compacto, sem o prefixo).
- O botão **Filtros** abre um painel suspenso com Período, Projeto, Tipo, Status e Registrado; o número mostra quantos
  estão ativos.
- O que estiver ativo aparece como **chip removível**; sem filtros além do padrão, **a linha de chips some**.
- Ganho: de 8 controles + linha de chips para 3 controles numa linha só.

### B) Funil que mostra/esconde a barra atual (estilo Azure DevOps)
- Fica só a busca + botão de funil; clicar abre a barra como é hoje. O app lembra se estava aberta.
- Mudança pequena, mas quando aberta continua com a mesma "muita informação".

### C) Filtros rápidos (estilo Jira) — complemento da A ou da B
```
[ Hoje ] [ Esta semana ] [ Não registradas ] [ Executando ]
```
- Botões de um clique para os filtros mais usados (ligam/desligam). Liga com o cartão **27 (filtros favoritos)**:
  dá para começar com 4 fixos e depois permitir salvar os próprios.

### Ajustes que valem em qualquer opção
- Não mostrar chip para o **padrão** (ciclo atual, sem período): a linha de chips só aparece quando há filtro de verdade.
- Valores padrão curtos ou escondidos ("Período" em vez de "Todos os períodos").
- Atalho **Ctrl+F** continua indo para a busca; sugestão: **Ctrl+Shift+F** abre o painel de filtros.

## Decisões (usuário, 17/10/2026)
- **Opção A** (busca + botão "Filtros" com painel + chips). Sem filtros rápidos (C) por enquanto.
- **Filtros fixados na barra, configuráveis pelo usuário**: cada filtro pode ficar **na barra** (sempre visível) ou
  **dentro do painel**. **Padrão: só o Período na barra** (é o mais usado pelo usuário); Ciclo, Projeto, Tipo, Status e
  Registrado começam no painel.

### Como fixar/desafixar (proposta)
- No painel "Filtros", cada filtro tem um **alfinete 📌** ao lado do nome: clicar fixa na barra (o filtro sai do
  painel e aparece na barra); na barra, o botão direito do filtro (ou o alfinete dentro do painel) tira de lá.
  Inspirado no "fixar" do Azure DevOps/Jira.
- Também dá para escolher em **Configurações → Filtros**: "Mostrar na barra: ☑ Período ☐ Ciclo ☐ Projeto…".
- A escolha é lembrada e vale para as duas telas que usam a barra (Atividades e Relatórios).
- O que estiver fixado na barra não vira chip (já está visível); o que estiver no painel e ativo vira chip.

```
Padrão:        [🔍 Buscar...            ] [Todos os períodos ˅] [⚲ Filtros (1) ˅]
               Status: Executando ×   Limpar
Com Ciclo fixado também:
               [🔍 Buscar...            ] [Sprint 43 ˅] [Esta semana ˅] [⚲ Filtros ˅]
```

## Escopo
- [x] `BarraFiltros`: busca + filtros fixados (controles compactos, na ordem Ciclo, Período, Projeto, Tipo, Status,
      Registrado) + botão "Filtros (n)" com painel suspenso (os não fixados, cada um com o alfinete) e "Limpar filtros".
- [x] Configuração `FiltrosNaBarra` (lista; padrão: Período) + seção nas Configurações com as caixinhas.
- [x] `FiltrosViewModel`: contador de filtros ativos no painel (sem contar o padrão); chips só dos ativos que estão
      no painel; chip do ciclo só quando não for o atual.
- [x] Linha de chips escondida quando não houver filtros além do padrão.
- [x] Ctrl+Shift+F abre o painel (F1 e CLAUDE.md §4.9).
- [x] Conferir a tela de Relatórios com a barra nova.
- [x] Testes: contador de ativos, chips (sem chip do padrão nem dos fixados), limpar, fixar/desafixar e configuração
      lembrada.

## Critérios de aceite
- [ ] Ao abrir o app (filtro padrão), a área de filtros ocupa **uma linha** e não mostra chips.
- [ ] Todos os filtros de hoje continuam disponíveis (no máximo a um clique de distância).
- [ ] Fixar o Ciclo no painel faz ele aparecer na barra e continuar lá depois de fechar e abrir o app.
- [ ] Filtro aplicado fica visível como chip e sai com um clique no ×.

## Notas de implementação
- **Configuração**: `FiltrosNaBarra` (enum `FiltroBarra`: Ciclo, Período, Projeto, Tipo, Status, Registrado),
  gravada como lista separada por vírgula; sem valor = padrão (só Período); lista vazia é uma escolha válida.
- **`FiltrosViewModel`**: `NaBarraX` por filtro, `AlternarFixacao` (alfinete; grava e manda
  `FiltrosNaBarraAlteradosMensagem` para a outra barra e as Configurações), `QuantidadeNoPainel`/`TextoBotaoFiltros`
  ("Filtros (2)"), `TemChips`, `PainelAberto` + `AbrirPainel`. A configuração é opcional no construtor (testes antigos
  continuam criando a barra sem ela).
- **Chips**: só dos filtros ativos que estão no painel; o ciclo só quando não for o atual (e o × volta para o ciclo
  atual, não para "Todos os ciclos"); a busca continua virando chip. A linha (com "Limpar filtros") some sem chips.
- **`BarraFiltros`**: busca, filtros fixados (mesmos controles de antes, cada um visível só se fixado), botão
  "Filtros" (ToggleButton) e o painel (Popup) com todos os filtros em linhas: rótulo, controle (ou "Fixado na barra") e
  alfinete. No painel, Projeto/Tipo/Status viram caixinhas (sem menu dentro de menu); na barra continuam como menus.
  Clicar no botão com o painel aberto fecha sem reabrir (mesmo cuidado do seletor de status).
- **Configurações → Filtros**: "Mostrar na barra" com as seis caixinhas.
- **Ctrl+Shift+F** abre o painel em Atividades e Relatórios; F1 e CLAUDE.md §4.2/§4.9 atualizados.
- Testes: padrão sem chips, período fixado não vira chip, desafixar volta a virar chip, ciclo diferente vira chip e o ×
  volta ao atual, contador do botão, fixação lembrada e propagada entre barras, configuração (padrão, gravar, vazio).
  Os testes antigos de chips foram ajustados (o chip do ciclo atual deixou de existir).
