# 02 – Janela principal, navegação e tema

**Fase:** 0 – Base · **Status:** ✅ Concluída · **Depende de:** 01 · **Referência:** CLAUDE.md §5.1, §5.2

## Objetivo
Montar o "esqueleto" visual: janela Fluent com menu lateral, barra superior e páginas vazias, com tema claro/escuro.

## Escopo
- [x] Converter `MainWindow` para `FluentWindow` (WPF-UI) com barra de título própria e efeito Mica.
- [x] `NavigationView` com os itens: Atividades, Relatórios, Projetos, Tipos, Ciclos e, no rodapé, Configurações (ícones Segoe Fluent).
- [x] Criar páginas vazias com ViewModel para cada item (`AtividadesPage`, `RelatoriosPage`, `ProjetosPage`, `TiposPage`, `CiclosPage`, `ConfiguracoesPage`), registradas no DI e com navegação via serviço de navegação do WPF-UI.
- [x] Barra superior com espaços reservados: seletor de ciclo, cronômetro (oculto por enquanto) e botão de destaque "Daily".
- [x] Tema seguindo o Windows por padrão (`SystemThemeWatcher`), com serviço `ITemaService` para trocar manualmente depois.
- [x] Serviços de UI reutilizáveis: `ISnackbarService` (notificações) e `IContentDialogService` (diálogos), registrados no DI.
- [x] Dicionário `Resources/Estilos.xaml` com espaçamentos, tamanhos de fonte e estilos base de DataGrid/TextBox.
- [x] Lembrar tamanho/posição/estado da janela entre execuções.

## Arquivos previstos
- `MainWindow.xaml(.cs)`
- `ViewModels/MainWindowViewModel.cs`
- `Views/Pages/*.xaml`
- `ViewModels/*PageViewModel.cs`
- `Services/TemaService.cs`
- `Resources/Estilos.xaml`

## Critérios de aceite
- [x] Clicar em cada item do menu troca a página.
- [x] Trocar o tema do Windows muda o tema do app em tempo real.
- [x] Snackbar de teste aparece e some sozinho.
- [x] A janela reabre com o mesmo tamanho e posição.

## Notas de implementação
- Estrutura baseada no exemplo oficial MVVM do WPF-UI 4.3.0 (`FluentWindow` + `NavigationView` + `TitleBar` + `ContentDialogHost`).
- `MainWindow` movida para `Views/`. Barra superior implementada no `Header` do `NavigationView` (título da página, ciclo, cronômetro oculto, botão Daily).
- Botão **Daily** mostra uma notificação "Em breve" — serve de teste do snackbar até a tarefa 17.
- `INotificacaoService` (Sucesso/Info/Aviso/Erro) encapsula o `ISnackbarService` do WPF-UI.
- Tema: `ITemaService` (Sistema/Claro/Escuro). A página Configurações já tem o seletor de tema (persistência na tarefa 20).
- Estado da janela salvo em `%LOCALAPPDATA%\GerenciadorAtividades\janela.json` (não no banco, que só existe a partir da tarefa 03); ignora posições fora da tela.
- Build, execução e testes confirmados pelo usuário no Visual Studio em 12/10/2026.
