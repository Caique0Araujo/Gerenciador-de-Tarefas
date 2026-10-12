# 08 – Ciclos e ciclo atual

**Fase:** 1 – MVP · **Status:** ✅ Concluída · **Depende de:** 02, 04 · **Referência:** CLAUDE.md §3.4, §7 regras 2–3

## Objetivo
Gerenciar ciclos sem datas, com um único ciclo atual e a ação "Iniciar novo ciclo".

## Escopo
- [x] `Services/CicloService.cs`: obter ciclo atual, definir atual (garantindo exatamente um), sugerir próximo nome (incrementa o último número: "Sprint 42" → "Sprint 43"; sem número → nome + " 2").
- [x] Primeira execução sem ciclos: diálogo pedindo o nome do primeiro ciclo (não deixa seguir sem).
- [x] `CiclosPage`: lista (mais recente primeiro) com nome, quantidade de atividades, tempo total e indicador de atual; renomear, definir como atual, excluir (só sem atividades).
- [x] Barra superior: seletor de ciclo (atalho para filtrar) e item "Iniciar novo ciclo" que abre diálogo com o nome sugerido.
- [x] Evento/mensagem (`WeakReferenceMessenger`) `CicloAtualAlterado` para as outras telas reagirem.
- [x] Testes do `CicloService` (sugestão de nome e unicidade do atual).

## Arquivos previstos
- `Services/CicloService.cs`
- `Views/Pages/CiclosPage.xaml`
- `Views/Dialogos/NovoCicloDialog.xaml`
- `ViewModels/CiclosViewModel.cs`

## Critérios de aceite
- [x] Sempre existe exatamente um ciclo atual.
- [x] "Iniciar novo ciclo" cria o ciclo com o nome sugerido (editável) e o torna atual.
- [x] Ciclo com atividades não pode ser excluído.

## Notas de implementação
- `Services/CicloService.cs` (regras) + `Services/FluxoCicloService.cs` (diálogos de primeiro ciclo e de novo ciclo, usados pela barra superior e pela página).
- Primeiro ciclo: diálogo obrigatório (sem Cancelar) ao abrir o app sem ciclos; sugestão inicial "Sprint 1".
- Sugestão de nome incrementa o último número e mantém zeros à esquerda ("Sprint 09" → "Sprint 10"); pula nomes já usados.
- O ciclo atual não pode ser excluído (além de ciclos com atividades).
- Barra superior: botão com o nome do ciclo atual e menu "Iniciar novo ciclo..." / "Gerenciar ciclos". **A troca de ciclo para filtrar a listagem fica para a tarefa 10** (filtros), que já prevê esse sincronismo.
- Mensagem `CicloAtualAlteradoMensagem` (IMessenger) atualiza a barra superior e a página Ciclos.
- Verificado pelo usuário em 12/10/2026. Um caso de teste estava errado ("Ciclo 7 - Q4"): a regra incrementa o último número, então o esperado é "Ciclo 7 - Q5". Teste corrigido.
