# 20 – Tela de Configurações

**Fase:** 1 – MVP · **Status:** ✅ Concluída · **Depende de:** 02, 04 · **Referência:** CLAUDE.md §3.5

## Objetivo
Centralizar as preferências do usuário.

## Escopo
- [x] `Services/ConfiguracaoService.cs` com valores tipados e padrões (lê/grava na tabela `Configuracao`).
- [x] Opções: tema (Sistema/Claro/Escuro), dias úteis (checkbox por dia da semana), padrão do código do card (regex, com campo de teste ao vivo), incluir tempos no resumo por padrão.
- [x] Seção "Dados": mostrar caminho do banco e botão "Abrir pasta".
- [x] Seção "Sobre": versão do app.

## Arquivos previstos
- `Services/ConfiguracaoService.cs`
- `Views/Pages/ConfiguracoesPage.xaml`
- `ViewModels/ConfiguracoesViewModel.cs`

## Critérios de aceite
- [x] Mudar o tema aplica na hora e persiste.
- [x] Desmarcar sexta nos dias úteis faz a daily de segunda pegar quinta.
- [x] Regex inválida é recusada com mensagem.

## Notas de implementação
- `Services/ConfiguracaoService.cs` (valores tipados e padrões; testado em `ConfiguracaoServiceTests`).
- Tema agora é salvo e aplicado ao abrir o app.
- Dias úteis: botões seg…dom (pelo menos um dia sempre marcado).
- Padrão do código do card: campo + "Salvar" + "Restaurar padrão" + teste ao vivo com uma descrição de exemplo. Ao salvar, relatórios e daily já usam o novo padrão.
- Extra: opções padrão do diálogo da daily (incluir tempos / incluir "Hoje").
- Seção Dados mostra o caminho do banco com "Abrir pasta".
- Verificado pelo usuário em 12/10/2026. MVP concluído.
