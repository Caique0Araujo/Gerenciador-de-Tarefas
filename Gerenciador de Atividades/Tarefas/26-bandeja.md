# 26 – Ícone na bandeja do sistema

**Fase:** 2 – Produtividade · **Status:** ✅ Concluída (verificada pelo usuário em 17/10/2026) · **Depende de:** 22 · **Referência:** CLAUDE.md §4.9

## Objetivo
Acesso rápido sem a janela aberta.

## Escopo
- [x] Ícone na bandeja (NotifyIcon do WPF-UI ou `H.NotifyIcon.Wpf`) com menu: Nova atividade, Resumo da daily, Cronômetro (pausar/retomar), Abrir, Sair.
- [x] Opção nas Configurações: "Fechar minimiza para a bandeja".
- [x] Tooltip do ícone com o cronômetro ativo.

## Critérios de aceite
- [ ] Fechar a janela com a opção ativa mantém o app na bandeja.
- [ ] Ações do menu funcionam com a janela oculta.

## Notas de implementação
- Pacote `WPF-UI.Tray` 4.3.0 (mesma família do WPF-UI): `tray:NotifyIcon` na `MainWindow`, com o ícone do app.
- Clique esquerdo abre a janela; clique direito mostra o menu: **Abrir**, **Nova atividade**, **Resumo da daily**, **Pausar cronômetro / Retomar cronômetro: <última atividade>**, **Sair**.
- "Retomar" usa a última atividade cronometrada na sessão (`ICronometroService.UltimaAtividadeId`); se ela for de outro dia, oferece "Repetir hoje e iniciar" (a janela é mostrada para a pergunta).
- Dica do ícone mostra o cronômetro em andamento ("⏱ 00:12:34 · FSL-123 – ...", limitado a 120 caracteres pelo Windows).
- Configurações → "Fechar para a bandeja" (desligado por padrão). Com ele ligado, o X esconde a janela; "Sair" no menu da bandeja encerra. Desligar/sair do Windows sempre encerra.
- Ao encerrar, o ícone é removido na hora (sem ícone "fantasma").
