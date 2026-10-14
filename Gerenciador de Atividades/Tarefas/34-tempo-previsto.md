# 34 – Tempo previsto (opcional) por atividade

**Fase:** 2 – Backlog do uso · **Status:** ✅ Concluída (verificada pelo usuário em 14/10/2026) · **Depende de:** 21 · **Referência:** CLAUDE.md §3.1, §4.1, §4.3, §4.6
**Origem:** anotação do usuário em 13/10/2026: *"inserir coluna de tempo previsto, totalmente opcional"*.

## Objetivo
Permitir informar uma **estimativa de tempo** para a atividade (opcional), exibida como referência ao lado do tempo investido.

## Decisões (confirmadas pelo usuário em 13/10/2026)
- **Campo apenas de referência**: sem comportamento "impactante" — sem destaque de cor ao estourar, sem avisos, sem barra de progresso.
- Campo **`TempoPrevistoSegundos`** (nulo = sem previsão), com a mesma digitação flexível do tempo (`2h`, `1:30`, `90`).
- **Grade:** coluna "Tempo previsto" (vazia quando não houver).
- **Painel:** campo "Tempo previsto (opcional)".
- **Repetir hoje:** **copia** o tempo previsto.
- **Cronômetro:** **sem aviso** ao atingir o previsto.
- **Relatórios/daily:** sem mudanças obrigatórias (no máximo uma coluna informativa "Previsto" no relatório por atividade, se couber sem poluir).

## Escopo
- [x] Migração `003_TempoPrevisto.sql`: coluna `TempoPrevistoSegundos INTEGER NULL CHECK (>= 0)` em `Atividade`.
- [x] Modelo, repositório (inserir/atualizar/restaurar/listar), `AtividadeService` (validação: não negativo) e cópia no "Repetir hoje" (`CriarCopiaParaHoje`).
- [x] Formulário: campo opcional com o mesmo parser de tempo; vazio = sem previsão.
- [x] Grade: coluna "Tempo previsto" (só exibição, sem destaque).
- [ ] (Opcional — não feito) Relatório por atividade: coluna informativa "Previsto" (soma dos lançamentos que têm previsão).
- [x] Testes: repositório, serviço, formulário (vazio = nulo), cópia no "Repetir hoje".

## Critérios de aceite
- [x] Atividades sem previsão continuam exatamente como hoje (campo e coluna vazios, sem destaque).
- [x] Informar `2h` mostra "02:00:00" na coluna "Tempo previsto"; nada muda no comportamento do app ao passar disso.
- [x] "Repetir hoje" leva o tempo previsto para a cópia.

## Notas de implementação
- Migração `003_TempoPrevisto.sql`; campo `Atividade.TempoPrevistoSegundos` (nulo = sem previsão).
- Formulário: campo "Tempo previsto (opcional)" ao lado do Status, com o mesmo parser do tempo; ao sair do campo vira `HH:MM:SS`; vazio = nulo; texto inválido mostra aviso e bloqueia salvar.
- Grade: coluna "Tempo previsto" alinhada à direita, **escondida automaticamente** quando nenhuma atividade da listagem tem previsão (mesmo cuidado da coluna Ciclo do bug 33: só mexe com a grade carregada e recalcula larguras).
- `AtividadeService.Validar`: previsto negativo ou acima do máximo é inválido. `CriarCopiaParaHoje` copia o previsto.
- A coluna "Previsto" no relatório ficou de fora para não poluir (dá para fazer depois, se fizer falta).
- Testes: repositório (grava/atualiza/limpa), serviço (cópia e validação), formulário (2h / 1:30 / 90, vazio = nulo, inválido).
