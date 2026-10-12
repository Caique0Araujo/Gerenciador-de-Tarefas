# 06 – Cadastro de Tipos de atividade

**Fase:** 1 – MVP · **Status:** ✅ Concluída · **Depende de:** 02, 04 · **Referência:** CLAUDE.md §3.2, §7 regra 4

## Objetivo
Tela para gerenciar os tipos: nome, cor, ordem, ativo e "Exige projeto".

## Escopo
- [x] `TiposPage`: lista com etiqueta colorida, nome, "Exige projeto", ativo; botões Novo/Editar/Desativar.
- [x] Formulário (painel lateral ou diálogo) com nome, seletor de cor (paleta pré-definida), "Exige projeto" e ativo.
- [x] Reordenar (subir/descer ou arrastar) atualizando `Ordem`.
- [x] Validações: nome obrigatório e único.
- [x] Excluir só é permitido se não houver atividades; caso contrário, oferecer desativar.
- [x] Alterar "Exige projeto" de um tipo com atividades: avisar que atividades existentes não serão alteradas.

## Arquivos previstos
- `Views/Pages/TiposPage.xaml`
- `ViewModels/TiposViewModel.cs`

## Critérios de aceite
- [x] Criar, editar, reordenar e desativar tipos funciona e persiste.
- [x] Tipo desativado some dos combos de novas atividades, mas continua visível no histórico.
- [x] Não é possível excluir um tipo em uso.

## Notas de implementação
- Formulário em diálogo (`Views/Dialogos/TipoDialog`), com validação que mantém o diálogo aberto enquanto houver erro.
- Paleta fixa de 12 cores (`Models/PaletaCores.cs`); novos cadastros já sugerem uma cor ainda não usada.
- Reordenação com botões ↑/↓ (sem arrastar).
- Excluir tipo em uso oferece desativar; tipo sem uso pede confirmação.
- Validações em `Services/ValidacaoCadastros.cs` (testadas em `ValidacaoCadastrosTests`).
- `IDialogoService` centraliza os diálogos (confirmar, alertar e formulários).
- Verificado pelo usuário em 12/10/2026.
