# 33 – [Bug] Só a coluna Descrição aparece ao abrir o app

**Fase:** 2 – Backlog do uso · **Status:** ✅ Concluída · **Tipo:** Investigação / correção · **Depende de:** — · **Referência:** CLAUDE.md §4.1
**Origem:** anotação do usuário em 13/10/2026 após uso real: *"quando entra no app e tem atividade registrada, elas não mostram por completo"*.

## Objetivo
Confirmar se é um bug e corrigi-lo: ao abrir o app, a listagem deve mostrar todas as atividades do filtro padrão (ciclo atual), com todas as linhas e colunas visíveis, sem precisar rolar, redimensionar ou mexer nos filtros.

## Informações coletadas (13/10/2026)
- [x] **Sintoma:** ao abrir o app, a grade mostra **só a coluna Descrição** (sem o botão do cronômetro, Projeto, Tipo, Tempo, Minutos, Registrado, Observações — inclusive os títulos). O cabeçalho do dia também ficou com o texto grudado ("seg, 12/10**2 atividades**").
- [x] **O que conserta:** qualquer recarga da grade (ex.: clicar no botão do cronômetro).
- [x] Print enviado pelo usuário.

## Hipóteses (do código atual)
1. **Duas cargas simultâneas na abertura**: a página carrega ao ser exibida (`AoEntrar`) e, logo depois, `MainWindowViewModel.InicializarAsync` restaura o cronômetro, que dispara `Alterado` → nova `RecarregarAsync`. Há proteção por versão, mas vale conferir se `Selecionada`/`ItensView` não ficam com a primeira lista parcial.
2. **Virtualização com agrupamento**: a grade usa `IsVirtualizingWhenGrouping=True` + `ScrollUnit=Pixel`. Na primeira medição (durante a animação de entrada `FadeInWithSlide` do NavigationView) o WPF pode realizar só parte das linhas, que aparecem em branco até rolar (hipótese mais provável para o caso **b**).
3. **Largura inicial das colunas**: a grade é medida antes de a janela restaurar o tamanho salvo (`janela.json`), deixando colunas `*` estreitas/cortadas (caso **c**). ← **causa confirmada (variação abaixo)**
4. **Grupos recolhidos**: o estado do `ToggleButton` do cabeçalho do dia pode ser reaproveitado pelo container reciclado (`VirtualizationMode=Recycling`) e aparecer recolhido.

## Escopo
- [x] Reproduzir/confirmar a causa pelo print e pelo comportamento ("recarregar conserta").
- [x] Corrigir a causa (ver notas).
- [x] Cabeçalho do dia ocupando a largura toda, com o total separado da data.

## Critérios de aceite
- [x] Abrir o app 5 vezes seguidas (com e sem cronômetro ligado) sempre mostra a listagem completa do ciclo atual.
- [x] Rodapé e cabeçalhos dos dias batem com as linhas exibidas.
- [x] Nenhuma regressão em rolagem/desempenho com muitas atividades (testes de desempenho continuam verdes).

## Notas de implementação
**Causa:** a coluna **Ciclo** é escondida quando o filtro está num ciclo específico (tarefa 21). Na abertura, o filtro é preenchido ao navegar para a página (`AoEntrar` → `Filtros.Carregar`), **antes** do `Loaded` do DataGrid, e a visibilidade da coluna era alterada nesse momento. Mudar a visibilidade de uma coluna antes de o DataGrid carregar é um problema conhecido do WPF: o cálculo de larguras fica inconsistente e as colunas de largura fixa ficam com **largura zero**, sobrando só a coluna `*` (Descrição). Qualquer troca de `ItemsSource` (recarga) refazia o cálculo — por isso clicar no cronômetro "consertava".

**Correção** (`Views/Pages/AtividadesPage.xaml.cs`):
- A visibilidade da coluna Ciclo só é aplicada com a grade carregada (`Grade.IsLoaded`); no `Loaded` ela é aplicada.
- Depois de mudar a visibilidade — e sempre que a página é exibida — as larguras são reatribuídas (`RecalcularLarguras`), forçando o DataGrid a recalcular.
- Cabeçalho do dia: `ToggleButton` esticado na largura da linha e margem entre a data e o total.

Não há teste automatizado (problema puramente visual do DataGrid); verificação pelo roteiro dos critérios de aceite.

Verificado pelo usuário em 13/10/2026.
