# 43 – Abrir o aplicativo uma vez só (instância única)

**Fase:** 2 – Backlog do uso · **Status:** 🔎 Aguardando verificação · **Depende de:** 26 · **Referência:** CLAUDE.md §3
**Origem:** pedido do usuário em 20/10/2026.

## Objetivo
Impedir duas cópias do app abertas ao mesmo tempo, porque duas instâncias com o mesmo banco e o mesmo cronômetro dão
conflito.

## Decisões
- **Mutex nomeado** por usuário do Windows (`Local\GerenciadorAtividades-<AppId>`), adquirido no início do `App.OnStartup`.
  Ele vem antes do host, do banco e das migrações.
- Ao abrir a segunda vez, a nova instância **não mostra erro**: avisa a primeira (`EventWaitHandle` nomeado) e se fecha.
  A primeira **traz a janela para frente**: restaura da bandeja (card 26) ou de minimizada e ativa.
- O instalador ganha `AppMutex` com o mesmo nome. Assim, ao instalar uma versão nova com o app aberto, o Inno Setup pede
  para fechá-lo.

## Escopo
- [x] `Helpers/InstanciaUnica.cs` (mutex + sinal + espera em thread de fundo → `Dispatcher` mostra a janela).
- [x] `App.xaml.cs`: checagem no início; liberar no `OnExit`.
- [x] `MainWindow`: método para mostrar/restaurar/ativar (reaproveitar o "Abrir" da bandeja).
- [x] `Instalador/GerenciadorAtividades.iss`: `AppMutex`.
- [x] CLAUDE.md e README.

## Critérios de aceite
- [x] Abrir o app com ele já aberto (inclusive minimizado ou na bandeja) só traz a janela existente para frente.
- [x] Fechar o app e abrir de novo funciona normalmente (o mutex é liberado, mesmo após um fechamento forçado).

## Notas
- 20/10/2026 – Implementado:
  - `Helpers/InstanciaUnica.cs`: mutex `Local\GerenciadorAtividades-<AppId>`, mais um `EventWaitHandle` esperado pelo
    `ThreadPool`.
  - `App.OnStartup` checa antes do host e do banco. Se o app já estiver aberto, avisa a instância aberta e chama
    `Shutdown(0)`. A instância aberta chama `MainWindow.MostrarJanela()` pelo Dispatcher.
  - O mutex é liberado no `OnExit`. Se o processo morrer, o Windows libera sozinho (mutex abandonado é tratado).
  - Instalador: `AppMutex` com o mesmo nome. Instalar com o app aberto pede para fechá-lo.
