# 45 – Atividades sem data (planejar e escolher o dia depois)

**Fase:** 2 – Backlog do uso · **Status:** 🔎 Aguardando verificação · **Depende de:** 10, 40, 44 · **Referência:** CLAUDE.md §3.1, §4.1, §4.2
**Origem:** issue #10 (01/12/2026).

## Objetivo
Cadastrar as atividades já conhecidas da semana sem data e informar o dia na hora de fazer. Poder filtrar as sem data,
inclusive junto com um dia (ex.: "sem data e hoje").

## Decisões
- `Atividade.Data` passa a ser opcional (nula = "Sem data"). Migração 007 recria a tabela (o SQLite não altera coluna),
  guardando o cronômetro em andamento (o `DROP` dispararia o `ON DELETE CASCADE`) e o contador do `AUTOINCREMENT`
  (para Ids apagados não voltarem e herdarem o histórico de envios da planilha).
- Nova atividade continua nascendo com hoje; o botão **"Sem data"** do painel tira a data.
- Lista: grupo **"Sem data"** sempre no topo (também ao ordenar por coluna). Ordem manual (Alt+↑/↓) vale dentro dele.
- Filtro de período: opção **"Sem data"** (só as sem data) e caixa **"+ sem data"** quando o período é um intervalo
  ("Qualquer data" já traz as sem data).
- Quadro por dia: coluna **"Sem data"** à esquerda (só quando há alguma); arrastar dela para um dia define a data, e o
  contrário tira a data. Por status: concluídas sem data continuam visíveis na coluna Concluída.
- Cronometrar uma sem data coloca hoje nela (começou a fazer agora). Planilha: não envia sem data.
- Daily, "dias com lançamento" dos relatórios e "primeiro/último lançamento" ignoram as sem data.

## Escopo
- [x] Migração 007, modelo, repositório (`IS @Data` na ordem manual, filtros, `DefinirData`).
- [x] Painel, lista (grupo e ordenação), filtros (barra, painel e chips), quadro (coluna "Sem data").
- [x] Cronômetro, planilha, relatórios.
- [x] Testes: migração com dados e cronômetro, repositório, filtros, quadro e serviço.

## Critérios de aceite
- [ ] Criar uma atividade sem data e vê-la no grupo "Sem data".
- [ ] Filtro "Hoje" + "sem data" mostra as de hoje e as sem data.
- [ ] No quadro por dia, arrastar da coluna "Sem data" para um dia define a data.
