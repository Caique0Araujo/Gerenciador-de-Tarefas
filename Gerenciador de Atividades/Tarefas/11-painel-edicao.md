# 11 – Painel de criar/editar atividade

**Fase:** 1 – MVP · **Status:** ✅ Concluída · **Depende de:** 09 · **Referência:** CLAUDE.md §4.3, §3.1, §7 regras 1 e 4

## Objetivo
Formulário em painel lateral para criar e editar atividades rapidamente, inclusive só pelo teclado.

## Escopo
- [x] Painel lateral (não modal) na `AtividadesPage` com: Data (DatePicker), Tipo, Projeto, Descrição, Tempo (HH:MM:SS), Minutos (com botão copiar), Ciclo, Registrado, Observações (multilinha).
- [x] Novo: Data = hoje, Ciclo = atual, Tipo = último usado, Projeto = último usado (se o tipo exigir), foco na Descrição.
- [x] Regra Tipo × Projeto: tipo com `ExigeProjeto` habilita e torna obrigatório o Projeto; demais tipos desabilitam o campo, mostram "Geral" e limpam o valor.
- [x] Tempo e Minutos sincronizados ao sair do campo (usa `Helpers/Tempo`); minutos sempre arredondados.
- [x] Autocompletar da Descrição com o histórico (descrições distintas mais recentes); escolher uma sugere tipo e projeto da última vez.
- [x] Validação inline (descrição obrigatória, tempo válido, projeto quando exigido) com `ObservableValidator`.
- [x] `Ctrl+S` salva e fecha o painel; botão "Salvar e criar outra" (`Ctrl+Shift+S`) salva e reabre em modo novo; `Esc` cancela, pedindo confirmação se houver alterações.
- [x] Após salvar: atualizar a grade, selecionar a linha e mostrar snackbar "Atividade salva".

## Arquivos previstos
- `Views/Paineis/AtividadePainel.xaml`
- `ViewModels/AtividadeFormViewModel.cs`

## Critérios de aceite
- [x] Criar uma atividade só pelo teclado em menos de 10 s (Ctrl+N → digitar → Ctrl+S).
- [x] Digitar `4h 32m` no tempo mostra 272 em minutos e vice-versa.
- [x] Tipo Implementação sem projeto não salva; tipo Reuniões salva sem projeto.
- [x] Editar uma atividade existente carrega todos os campos corretamente.

## Notas de implementação
- `ViewModels/AtividadeFormViewModel.cs` + `Views/Paineis/AtividadePainel.xaml`; regras de negócio e padrões em `Services/AtividadeService.cs` (testado).
- Ordem dos campos pensada para digitação rápida: **Descrição** (foco inicial) → Tipo/Projeto → Tempo/Minutos → Data/Ciclo → Registrado → Observações.
- "Último usado" = tipo/projeto da última atividade cadastrada (sobrevive a reiniciar o app).
- Autocompletar com o `AutoSuggestBox` do WPF-UI (últimas 200 descrições distintas).
- `Ctrl+S` salva e fecha; `Ctrl+Shift+S` / "Salvar e criar outra" salva e reabre vazio; `Esc` fecha (pergunta se houver alterações). Duplo clique, Enter ou F2 na grade abrem a edição.
- Tempo e minutos sincronizam ao sair do campo; minutos com botão de copiar.
- Verificado pelo usuário em 12/10/2026.
