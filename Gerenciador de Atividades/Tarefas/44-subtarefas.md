# 44 – Subtarefas (passo a passo) e anotações na listagem

**Fase:** 2 – Backlog do uso · **Status:** 🔎 Aguardando verificação · **Depende de:** 11, 14, 40 · **Referência:** CLAUDE.md §3.1, §4.1, §4.4
**Origem:** issue do usuário em 30/11/2026.

## Objetivo
Organizar atividades feitas em várias etapas com uma lista de subtarefas opcional, visível na listagem e no quadro, e
poder expandir a atividade na lista para ver o passo a passo e as anotações.

## Decisões
- **Anotações = campo Observações**, que já existia. Ele passa a aparecer na linha expandida da lista.
- Subtarefas gravadas como **JSON na própria atividade** (`Atividade.Subtarefas`, migração 006): desfazer exclusão,
  cópias e o painel levam junto sem tabela nova. Cada uma tem `Texto` e `Concluida`.
- Marcar/desmarcar uma subtarefa não muda o status da atividade.
- **Copiar** ("Repetir hoje", Ctrl+arrastar no quadro, "Repetir hoje e iniciar" do cronômetro): se alguma atividade
  copiada tiver subtarefas, pergunta "Copiar com subtarefas" / "Só a atividade" / Cancelar. As copiadas vêm desmarcadas.

## Escopo
- [x] Migração `006_Subtarefas.sql`, `Models/Subtarefa.cs`, handler do Dapper e repositório (`DefinirSubtarefas`).
- [x] `AtividadeService.CriarCopia(..., comSubtarefas)` e `DialogoServiceExtensoes.PerguntarCopiarSubtarefasAsync`.
- [x] Painel: seção "Subtarefas (opcional)" (marcar, editar, remover; Enter adiciona).
- [x] Lista: progresso "2/5" na descrição, seta para expandir (ou Espaço) com subtarefas clicáveis e observações.
- [x] Quadro: progresso "2/5" no cartão, com a lista no tooltip.
- [x] Testes (repositório e cópia).

## Critérios de aceite
- [ ] Atividade sem subtarefas funciona e aparece como antes.
- [ ] Criar/editar subtarefas no painel e salvar; marcar uma na linha expandida grava na hora e atualiza o "2/5".
- [ ] Copiar uma atividade com subtarefas pergunta se elas vão junto; Cancelar não cria nada.

## Notas
- 30/11/2026 – Ajuste após o primeiro teste do usuário:
  - A seta ficava espremida dentro da Descrição e **não expandia nada**. O DataGrid põe os bindings da linha num
    `BindingGroup` e só grava ao terminar a edição da linha (que nunca acontece numa grade só leitura). Correção:
    `UpdateSourceTrigger=PropertyChanged` explícito em `Expandida` e `Concluida`, como já era no "Registrado".
  - A seta foi para a ponta esquerda de **todas** as linhas (antes do ▶) e abre uma hierarquia com linha vertical:
    "Subtarefas 2/3" e "Anotações". Sem subtarefas nem anotações, a seta fica apagada.
  - **Anotações editáveis na própria lista**, gravando a cada alteração (`DefinirObservacoes`). Enquanto se digita nelas,
    os atalhos da grade (Espaço, Enter, Del, Ctrl+D/R/T) e o duplo clique ficam desligados.
  - O campo Observações passou a se chamar **Anotações** na interface (painel e cabeçalho da coluna).
