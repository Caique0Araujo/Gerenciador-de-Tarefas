# 17 – Resumo para a daily

**Fase:** 1 – MVP · **Status:** ✅ Concluída · **Depende de:** 16 · **Referência:** CLAUDE.md §4.5, §7 regra 6

## Objetivo
Gerar o texto da daily com o que foi feito no dia útil anterior, pronto para copiar.

## Escopo
- [x] `Services/ResumoDailyService.cs` (usa `TimeProvider`): calcular dia útil anterior conforme dias úteis configurados (segunda → sexta); se não houver atividades nele, informar e oferecer o último dia com lançamentos.
- [x] Agrupar pela chave de agrupamento somando tempo; ordenar por tempo desc; formato `• FSL-123 – Ajuste na tela de login (02:30)`.
- [x] Seção "Hoje" opcional com as atividades já lançadas hoje (ex.: `• Continuar FSL-123`).
- [x] Diálogo `ResumoDailyDialog`: seletor da data de referência, opção incluir/omitir tempos e seção Hoje, pré-visualização editável, botão Copiar (snackbar "Copiado").
- [x] Botão "Daily" da barra superior e atalho `Ctrl+Shift+D`.
- [x] Testes: segunda-feira pega sexta; feriado/dia sem lançamentos; agrupamento correto.

## Arquivos previstos
- `Services/ResumoDailyService.cs`
- `Views/Dialogos/ResumoDailyDialog.xaml`
- `ViewModels/ResumoDailyViewModel.cs`
- Testes: `ResumoDailyServiceTests.cs`

## Critérios de aceite
- [x] Numa segunda-feira, o resumo mostra as atividades de sexta agrupadas e com tempos somados.
- [x] O texto copiado cola formatado no Teams/Slack.
- [x] Trocar a data de referência regenera o texto.

## Notas de implementação
- "Ontem" é usado para o último dia útil até 4 dias antes da daily (cobre fim de semana e feriado); mais antigo que isso aparece como "Em qua, 07/10".
- Seção "Hoje": lista o que já foi lançado hoje (sem tempos); se não houver nada, deixa um marcador vazio para completar.
- Dia útil anterior vazio: o diálogo oferece "Usar o último dia com lançamentos".
- O diálogo copia ao clicar em "Copiar" e mostra a notificação "Resumo copiado".
- Correção após teste do usuário: no Windows dele, a abreviação do dia em pt-BR vem com ponto ("sex."). Criado `Helpers/FormatoData.cs`, que remove o ponto; usado na daily e no cabeçalho dos dias da listagem.
- Verificado pelo usuário em 12/10/2026.
