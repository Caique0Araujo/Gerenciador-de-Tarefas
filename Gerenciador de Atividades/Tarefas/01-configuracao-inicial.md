# 01 – Configuração inicial do projeto

**Fase:** 0 – Base · **Status:** ✅ Concluída · **Depende de:** — · **Referência:** CLAUDE.md §6.1, §6.2, §6.5

## Objetivo
Deixar o projeto .NET 8 compilando com os pacotes base, o Generic Host configurado e a estrutura de pastas criada.

## Escopo
- [x] Apagar `bin/`, `obj/` e `Gerenciador de Atividades.csproj.net472.bak`; confirmar que o projeto compila e abre a janela vazia.
- [x] Instalar pacotes (versão estável mais recente): `WPF-UI`, `CommunityToolkit.Mvvm`, `Microsoft.Extensions.Hosting`, `Microsoft.Data.Sqlite`, `Dapper`.
- [x] Criar as pastas: `Models/`, `ViewModels/`, `Views/Pages/`, `Views/Paineis/`, `Views/Dialogos/`, `Services/`, `Data/Repositorios/`, `Data/Migracoes/`, `Helpers/`, `Resources/`.
- [x] Configurar o Generic Host em `App.xaml.cs` (`OnStartup`/`OnExit`): `IHost`, registro de serviços, ViewModels e Views; remover `StartupUri` do `App.xaml`.
- [x] Definir a cultura `pt-BR` para a aplicação inteira (`CultureInfo.DefaultThreadCurrentCulture` / `UICulture` + `FrameworkElement.LanguageProperty`).
- [x] Tratamento global de exceções não tratadas (`DispatcherUnhandledException`, `AppDomain.UnhandledException`) com log simples em arquivo em `%LOCALAPPDATA%\GerenciadorAtividades\logs\`.
- [x] Criar o projeto de testes `Gerenciador de Atividades.Testes` (xUnit, `net8.0-windows`) referenciando o projeto principal e adicioná-lo à solution.

## Arquivos previstos
- `Gerenciador de Atividades.csproj`
- `App.xaml` / `App.xaml.cs`
- `Helpers/Log.cs`
- Projeto `Gerenciador de Atividades.Testes`

## Critérios de aceite
- [x] O projeto compila sem avisos de migração e abre uma janela vazia.
- [x] A janela é resolvida via DI (não por `StartupUri`).
- [x] Datas formatadas com `ToString("d")` saem como `dd/MM/yyyy`.
- [x] Uma exceção forçada gera registro no arquivo de log e mensagem amigável, sem fechar o app abruptamente.
- [x] `dotnet test` roda (mesmo com um teste vazio).

## Notas de implementação
- Pacotes: CommunityToolkit.Mvvm 8.4.0, Dapper 2.1.35, Microsoft.Data.Sqlite 8.0.11, Microsoft.Extensions.Hosting 8.0.1, WPF-UI 4.3.0, WPF-UI.DependencyInjection 4.3.0.
- Removidos `App.config` e `Properties/Settings.*` (não usados; configurações ficarão no banco). `AssemblyInfo.cs` agora só tem o `ThemeInfo`; título/versão vêm do csproj.
- Projetos WPF não incluem `System.IO` nos implicit usings: adicionado em `GlobalUsings.cs`.
- Caminhos centralizados em `Helpers/CaminhosApp.cs`; log em `Helpers/Log.cs` (`log_yyyyMMdd.txt`).
- Projeto de testes criado em `../Gerenciador de Atividades.Testes` e incluído no `Gerenciador de Atividades.slnx`.
- Build, execução e testes confirmados pelo usuário no Visual Studio em 12/10/2026.
