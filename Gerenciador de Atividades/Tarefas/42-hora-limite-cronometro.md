# 42 – Hora limite do cronômetro e pausar ao fechar o app

**Fase:** 2 – Backlog do uso · **Status:** 🔎 Aguardando verificação · **Depende de:** 22 · **Referência:** CLAUDE.md §4.8
**Origem:** pedido do usuário em 20/10/2026: não deixar o cronômetro correndo depois do fim do expediente.

## Objetivo
Uma **hora limite** configurável. Se houver cronômetro correndo quando o relógio chegar nela, o app **pergunta** se
quer pausar ou **pausa sozinho**, conforme uma segunda configuração.

## Decisões
- **Configurações → Cronômetro** (card novo):
  - `HoraLimiteCronometroAtiva`: liga/desliga a funcionalidade. Padrão **desligado**.
  - `HoraLimiteCronometro`: hora no formato `HH:mm`. Padrão **18:00**.
  - `HoraLimiteCronometroPerguntar`: **ligado** = pergunta antes de pausar; **desligado** = pausa direto. Padrão **ligado**.
- **Quando dispara:** só quando o cronômetro **atravessa** a hora limite, ou seja, começou antes dela e ainda corre.
  Quem inicia um cronômetro **depois** da hora limite (hora extra consciente) não é incomodado naquele dia.
  Dispara **uma vez** por cronômetro.
- **Tempo contado até a hora limite:** ao pausar por causa do limite (automático, ou "Pausar" na pergunta), soma-se o
  tempo **até a hora limite**, e não até o momento do clique. Assim, responder a pergunta 20 min depois não conta esses
  20 min. Na pergunta, há uma opção "Continuar contando" que mantém o cronômetro.
- **App fechado e reaberto depois da hora limite**, com o cronômetro salvo: aplica a mesma regra ao abrir.
- Pausa automática gera uma notificação: "Cronômetro pausado às 18:00 (hora limite)".
- Vale **todos os dias** (inclusive fim de semana).
- **Pausa todos os cronômetros em andamento.** Hoje o app só permite **um** cronômetro correndo por vez (iniciar outro
  pausa o atual, card 22). A regra é escrita para "todos os ativos", para continuar valendo se isso mudar um dia.
- **Pausar ao fechar o app (pedido em 20/10/2026).** Hoje **não** pausa: o cronômetro sobrevive a fechar/reabrir (card 22).
  Passa a ser assim:
  - **Encerrar de verdade** pausa o cronômetro e soma o tempo até aquele momento. Contam como encerrar: o "Sair" da
    bandeja, o X com "Fechar para a bandeja" desligado, e desligar/sair do Windows.
  - **Fechar para a bandeja** continua **sem pausar**, porque o app segue aberto.
  - Se o app cair ou for morto pelo Gerenciador de Tarefas, não há como pausar. Na próxima abertura vale o comportamento
    de hoje: restaura o cronômetro e avisa se o tempo ficou suspeito. Com a hora limite ligada, ele é pausado na hora
    limite daquele dia.

## Escopo
- [x] Chaves em `ChavesConfiguracao` + leitura/gravação no `ConfiguracaoService`.
- [x] `CronometroService`: pausar somando até um horário informado (`Pausar(..., ate: DateTime)`).
- [x] Verificação da hora limite (helper puro e testável) chamada pelo tick do cronômetro e na abertura do app.
- [x] `FluxoCronometroService`: pergunta (`IDialogoService`) ou pausa direta + notificação.
- [x] Pausar ao encerrar: `App.OnExit` / `SessionEnding` → `CronometroService.Pausar(somarTempo: true)` antes de parar o host.
- [x] Card "Cronômetro" em Configurações (toggle, campo de hora validado, toggle "Perguntar antes de pausar").
- [x] Testes com `RelogioFixo`: antes/depois do limite, iniciado após o limite, dispara só uma vez, soma até o limite.
- [x] CLAUDE.md §4.8 e README.

## Critérios de aceite
- [x] Com a funcionalidade desligada, nada muda.
- [x] Ligada + perguntar: na hora limite aparece a pergunta; "Pausar" soma só até a hora limite; "Continuar" não pergunta de novo.
- [x] Ligada sem perguntar: o cronômetro pausa sozinho na hora limite e avisa.
- [x] Iniciar um cronômetro depois da hora limite não dispara nada.
- [x] Encerrar o app com cronômetro correndo soma o tempo e, ao reabrir, nenhum cronômetro está ativo.
- [x] Fechar para a bandeja não pausa.

## Notas
- 20/10/2026 – Implementado:
  - `Helpers/HoraLimite.cs` (regras puras) e `Services/VigiaCronometroService.cs`. A verificação roda a cada 15 s pelo
    tick do cronômetro e também na abertura do app, depois de restaurar o cronômetro.
  - A pergunta mostra a janela antes, caso o app esteja na bandeja.
  - "Continuar contando", ou fechar a pergunta com Esc, não pergunta de novo naquele cronômetro.
  - Se o usuário pausar ou trocar de atividade com a pergunta aberta, "Pausar" não faz nada.
  - `CronometroService.Pausar(somarTempo, ate)` conta só até o horário dado, nunca mais que o decorrido.
  - Pausa ao encerrar: `App.OnExit` + `OnSessionEnding` → `VigiaCronometroService.PausarAoEncerrar()`.
    - Hora limite atravessada e ainda não respondida: soma só até ela.
    - Tempo suspeito (10 h+ ou virou o dia) sem hora limite tratada: **não soma às cegas**. O cronômetro fica gravado
      e, ao abrir, o aviso de sempre deixa somar ou descartar.
  - Configurações → seção "Cronômetro" (toggle, horário validado ao digitar, "Perguntar antes de pausar").
  - Testes: `HoraLimiteTests`, `VigiaCronometroServiceTests`, mais casos em `CronometroServiceTests` e
    `ConfiguracaoServiceTests`.
