# 07 – Cadastro de Projetos

**Fase:** 1 – MVP · **Status:** ✅ Concluída · **Depende de:** 02, 04 · **Referência:** CLAUDE.md §3.3, §7 regra 4

## Objetivo
Tela para gerenciar projetos com sigla do Jira opcional.

## Escopo
- [x] `ProjetosPage`: lista com etiqueta (sigla ou nome), nome, sigla, ativo.
- [x] Formulário: nome (obrigatório, único), sigla (opcional; maiúsculas, sem espaços, só letras/números, até 10, única quando preenchida), cor, ativo.
- [x] A sigla é convertida para maiúsculas enquanto digita.
- [x] Excluir só sem atividades vinculadas; caso contrário, desativar.
- [x] Aviso ao alterar a sigla de um projeto que já tem atividades (descrições antigas não são alteradas).

## Arquivos previstos
- `Views/Pages/ProjetosPage.xaml`
- `ViewModels/ProjetosViewModel.cs`

## Critérios de aceite
- [x] Criar projeto com e sem sigla funciona.
- [x] Sigla repetida é bloqueada com mensagem clara.
- [x] Os 4 projetos padrão aparecem na primeira execução.

## Notas de implementação
- Formulário em diálogo (`Views/Dialogos/ProjetoDialog`); sigla convertida para maiúsculas enquanto digita (`CharacterCasing`), limitada a 10 caracteres, só letras sem acento e números.
- Mensagem de sigla repetida informa qual projeto já a usa.
- Etiqueta da lista mostra a sigla (ou o nome, quando não há sigla), na cor do projeto.
- Verificado pelo usuário em 12/10/2026.
