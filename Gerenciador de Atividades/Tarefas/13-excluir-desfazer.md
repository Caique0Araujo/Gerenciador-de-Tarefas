# 13 – Excluir com desfazer

**Fase:** 1 – MVP · **Status:** ✅ Concluída · **Depende de:** 09 · **Referência:** CLAUDE.md §4.3

## Objetivo
Excluir atividades sem caixa de confirmação, com opção de desfazer.

## Escopo
- [x] Comando Excluir (tecla `Del`, menu de contexto, barra de ações) para uma ou várias selecionadas.
- [x] Remover da grade imediatamente e mostrar snackbar "N atividade(s) excluída(s) — Desfazer" por ~6 s.
- [x] Implementação: excluir de fato no banco e guardar cópia em memória para reinserir (mantendo o `Id`) ao desfazer; `Ctrl+Z` também desfaz a última exclusão.
- [x] Totais recalculados nas duas direções.

## Arquivos previstos
- `ViewModels/AtividadesViewModel.cs`
- `Services/DesfazerService.cs`

## Critérios de aceite
- [x] Excluir e desfazer restaura exatamente as mesmas atividades (mesmos dados e posição).
- [x] Excluir várias de uma vez funciona com um único desfazer.

## Notas de implementação
- O "desfazer" ficou no próprio `AtividadesViewModel` (guarda a última exclusão) em vez de um `DesfazerService` separado: só a listagem usa.
- Notificação com botão "Desfazer" (`INotificacaoService.ComAcao`), visível por ~7 s; `Ctrl+Z` desfaz a última exclusão mesmo depois disso (até a próxima exclusão). Dentro de campos de texto, o Ctrl+Z continua desfazendo o texto.
- Excluir: tecla Del na grade, menu de contexto ou botão de lixeira no rodapé (aparece com seleção).
- Verificado pelo usuário em 12/10/2026.
