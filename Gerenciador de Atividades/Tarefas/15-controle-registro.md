# 15 – Controle de registro

**Fase:** 1 – MVP · **Status:** ✅ Concluída · **Depende de:** 09 · **Referência:** CLAUDE.md §4.7, §7 regra 8

## Objetivo
Facilitar marcar o que já foi lançado no sistema oficial e mostrar o que falta.

## Escopo
- [x] Checkbox "Registrado" clicável direto na grade (salva na hora).
- [x] Ação em lote: "Marcar como registradas" / "Desmarcar" para as selecionadas; atalho `Ctrl+R` alterna.
- [x] Gravar `DataRegistro` ao marcar e limpar ao desmarcar.
- [x] Indicador na barra superior: "X h pendentes de registro" do ciclo atual; clicar aplica o filtro Registrado = Não.
- [ ] Linhas não registradas com destaque sutil (opcional, avaliar visualmente).

## Arquivos previstos
- `ViewModels/AtividadesViewModel.cs`
- `ViewModels/MainWindowViewModel.cs`

## Critérios de aceite
- [x] Marcar na grade persiste sem abrir o formulário.
- [x] O indicador de pendentes atualiza imediatamente após marcar/desmarcar.
- [x] Clicar no indicador filtra as não registradas.

## Notas de implementação
- Coluna "Reg." agora é uma caixa de seleção que salva ao clicar.
- Ações em lote: menu de contexto ("Marcar como registrada" / "Desmarcar registro"), botão "Registrado" no rodapé e Ctrl+R (com foco na grade).
- Indicador "HH:MM a registrar" na barra superior (cor de atenção), atualizado pela mensagem `AtividadesAlteradasMensagem`; some quando não há pendências. Clicar abre a listagem com "Não registradas" do ciclo atual.
- Destaque visual das linhas não registradas não foi feito: a coluna e o total "Não registrado" no rodapé já cumprem o papel. Pode ser reavaliado no uso.
- Verificado pelo usuário em 12/10/2026.
