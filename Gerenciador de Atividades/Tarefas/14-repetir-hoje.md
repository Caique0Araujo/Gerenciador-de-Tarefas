# 14 – Repetir atividade hoje

**Fase:** 1 – MVP · **Status:** ✅ Concluída · **Depende de:** 11 · **Referência:** CLAUDE.md §4.4, §7 regra 5

## Objetivo
Criar rapidamente uma nova atividade a partir de outra, com a data de hoje.

## Escopo
- [x] Comando "Repetir hoje" (`Ctrl+D`, menu de contexto, barra de ações).
- [x] Uma selecionada: abre o painel em modo novo com Projeto, Tipo, Descrição e Observações copiados; Data = hoje; Ciclo = atual; Tempo = 0; Registrado = não; foco no campo Tempo.
- [x] Várias selecionadas: cria todas direto (tempo zerado) e mostra snackbar "N atividades criadas para hoje" com Desfazer.
- [x] Se o projeto/tipo de origem estiver desativado, avisar e deixar o campo para escolha.

## Arquivos previstos
- `ViewModels/AtividadesViewModel.cs`
- `ViewModels/AtividadeFormViewModel.cs`

## Critérios de aceite
- [x] Ctrl+D numa atividade de ontem abre o formulário com data de hoje, tempo zerado e não registrada.
- [x] Repetir 3 atividades cria 3 registros no ciclo atual.

## Notas de implementação
- Disponível por Ctrl+D (com foco na grade), menu de contexto e botão "Repetir hoje" no rodapé quando há seleção.
- Uma atividade: abre o painel já preenchido com o cursor no **Tempo**.
- Várias: cria todas direto (na ordem cronológica original) e oferece "Desfazer"; as que têm tipo/projeto desativado são ignoradas e contadas na mensagem.
- Regra em `AtividadeService.CriarCopiaParaHoje` (testada).
- Verificado pelo usuário em 12/10/2026.
