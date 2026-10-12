# 32 – Integração com o Jira

**Fase:** 3 – Extras · **Status:** ⬜ Pendente · **Depende de:** 21 · **Referência:** CLAUDE.md §4.9

## Objetivo
Lançar o tempo direto no Jira e marcar como registrado.

## Escopo
- [ ] Configuração: URL do Jira, e-mail e token de API (armazenar com DPAPI / `ProtectedData`).
- [ ] Para atividades com código de card (`FSL-123`): ação "Lançar no Jira" criando worklog com a data e os minutos; marcar Registrado em caso de sucesso.
- [ ] Lançamento em lote das não registradas com relatório de sucesso/erro.
- [ ] Atividades sem código (Geral) ficam fora.

## Critérios de aceite
- [ ] Worklog criado no card correto com o tempo certo.
- [ ] Falhas não marcam como registrado e mostram o motivo.

## Notas de implementação
_Registrar aqui decisões, desvios do plano e pendências encontradas durante a implementação._
