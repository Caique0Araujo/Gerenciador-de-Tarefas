# Tarefas de implementação

Plano de implementação do Gerenciador de Atividades dividido em mini tarefas, da configuração inicial à versão final.
A especificação completa está no [`CLAUDE.md`](../CLAUDE.md); cada tarefa referencia as seções relevantes.

## Como usar

- Executar **uma tarefa por vez**, na ordem numérica (respeitando a coluna "Depende de").
- Ao começar: mudar o status no arquivo e nesta tabela para 🟡 **Em andamento**.
- Durante: marcar os itens de **Escopo** conforme forem feitos e registrar decisões em **Notas de implementação**.
- Ao terminar: todos os **Critérios de aceite** marcados, build e testes passando → status ✅ **Concluída**.
- Se uma decisão mudar a especificação, atualizar o `CLAUDE.md` antes.
- Novas ideias ou tarefas descobertas: criar um novo arquivo com o próximo número livre e incluir na tabela.

**Legenda:** ⬜ Pendente · 🟡 Em andamento · 🔎 Aguardando verificação (implementada, falta compilar/testar no Visual Studio) · ✅ Concluída · ⏸ Pausada

## Progresso

### Fase 0 – Base

| # | Tarefa | Depende de | Status |
|---|---|---|---|
| 01 | [Configuração inicial do projeto](01-configuracao-inicial.md) | — | ✅ |
| 02 | [Janela principal, navegação e tema](02-janela-principal-tema.md) | 01 | ✅ |
| 03 | [Banco de dados SQLite, migrações e dados iniciais](03-banco-de-dados.md) | 01 | ✅ |
| 04 | [Modelos e repositórios](04-modelos-repositorios.md) | 03 | ✅ |
| 05 | [Serviço de tempo (parser, formatação e minutos)](05-servico-de-tempo.md) | 01 | ✅ |

### Fase 1 – MVP

| # | Tarefa | Depende de | Status |
|---|---|---|---|
| 06 | [Cadastro de Tipos de atividade](06-cadastro-tipos.md) | 02, 04 | ✅ |
| 07 | [Cadastro de Projetos](07-cadastro-projetos.md) | 02, 04 | ✅ |
| 08 | [Ciclos e ciclo atual](08-ciclos.md) | 02, 04 | ✅ |
| 09 | [Listagem de atividades](09-listagem-atividades.md) | 05, 06, 07, 08 | ✅ |
| 10 | [Filtros dinâmicos](10-filtros.md) | 09 | ✅ |
| 11 | [Painel de criar/editar atividade](11-painel-edicao.md) | 09 | ✅ |
| 12 | [Detecção de projeto pela sigla e atalho de digitação](12-sigla-na-descricao.md) | 11 | ✅ |
| 13 | [Excluir com desfazer](13-excluir-desfazer.md) | 09 | ✅ |
| 14 | [Repetir atividade hoje](14-repetir-hoje.md) | 11 | ✅ |
| 15 | [Controle de registro](15-controle-registro.md) | 09 | ✅ |
| 16 | [Chave de agrupamento](16-chave-agrupamento.md) | 04 | ✅ |
| 17 | [Resumo para a daily](17-resumo-daily.md) | 16 | ✅ |
| 18 | [Relatórios: por Atividade, por Projeto e por Tipo](18-relatorios.md) | 10, 16 | ✅ |
| 19 | [Atalhos de teclado](19-atalhos-teclado.md) | 11, 13, 14, 15, 17 | ✅ |
| 20 | [Tela de Configurações](20-configuracoes.md) | 02, 04 | ✅ |
| 21 | [Revisão e polimento do MVP](21-revisao-mvp.md) | 06 a 20 | ✅ |

### Fase 2 – Produtividade

| # | Tarefa | Depende de | Status |
|---|---|---|---|
| 22 | [Cronômetro](22-cronometro.md) | 21 | ✅ |
| 23 | [Importar da planilha atual](23-importar-planilha.md) _(opcional)_ | 21 | ⬜ |
| 24 | [Exportação CSV/Excel](24-exportacao.md) | 18 | ⬜ |
| 25 | [Backup automático e manual](25-backup.md) | 21 | ⬜ |
| 26 | [Ícone na bandeja do sistema](26-bandeja.md) | 22 | ✅ |
| 27 | [Filtros favoritos](27-filtros-favoritos.md) | 10 | ⬜ |
| 28 | [Relatórios por Dia e por Ciclo](28-relatorios-dia-ciclo.md) | 18 | ⬜ |
| 29 | [Modelo do resumo da daily configurável](29-modelo-resumo.md) | 17, 20 | ⬜ |
| 30 | [Empacotamento e publicação](30-publicacao.md) | 21 | ✅ |

### Fase 2 – Backlog do uso (anotações de 13/10/2026)

| # | Tarefa | Depende de | Status |
|---|---|---|---|
| 33 | [[Bug] Só a coluna Descrição aparece ao abrir o app](33-bug-listagem-incompleta.md) | — | ✅ |
| 34 | [Tempo previsto (opcional) por atividade](34-tempo-previsto.md) | 21 | ✅ |
| 35 | [Ordem manual (prioridade) e status (com "Executando" automático)](35-prioridade-e-status.md) | 22 | ✅ |
| 36 | [Copiar minutos e descrição direto da listagem](36-copiar-minutos-e-descricao.md) | 09, 35 | ✅ |
| 37 | [Registrar atividade em planilhas do Google Sheets (por tipo)](37-registrar-no-google-sheets.md) | 20, 35, 36 | 🔎 |
| 38 | [Gerar o instalador pelo GitHub Actions](38-instalador-github-actions.md) | 30 | ✅ |
| 39 | [Trocar o status com um clique (estilo Jira) e "Registrado" concluindo](39-status-rapido-e-registrado-conclui.md) | 35 | ✅ |
| 40 | [Visualização em quadro Kanban (alternativa à lista)](40-quadro-kanban.md) | 35, 39 | ✅ |
| 41 | [Filtros mais simples (menos informação na tela)](41-filtros-simplificados.md) | 10, 40 | ✅ |
| 42 | [Hora limite do cronômetro e pausar ao fechar o app](42-hora-limite-cronometro.md) | 22 | 🔎 |
| 43 | [Abrir o aplicativo uma vez só (instância única)](43-instancia-unica.md) | 26 | 🔎 |
| 44 | [Subtarefas (passo a passo) e anotações na listagem](44-subtarefas.md) | 11, 14, 40 | 🔎 |
| 45 | [Atividades sem data (planejar e escolher o dia depois)](45-data-opcional.md) | 10, 40, 44 | 🔎 |

### Fase 3 – Extras

| # | Tarefa | Depende de | Status |
|---|---|---|---|
| 31 | [Atalho global e nova atividade rápida](31-atalho-global.md) | 26 | 🔎 |
| 32 | [Integração com o Jira](32-integracao-jira.md) | 21 | ⬜ |
