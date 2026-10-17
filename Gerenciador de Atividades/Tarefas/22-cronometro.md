# 22 – Cronômetro

**Fase:** 2 – Produtividade · **Status:** ✅ Concluída (verificada pelo usuário em 17/10/2026) · **Depende de:** 21 · **Referência:** CLAUDE.md §4.8

## Objetivo
Medir o tempo de uma atividade em tempo real.

## Escopo
- [x] `Services/CronometroService.cs`: iniciar/pausar/parar; apenas um ativo (iniciar outro pausa o atual); grava o horário de início no banco (tabela/coluna nova via migração `002`) para sobreviver a fechar/reabrir.
- [x] Botão ▶/⏸ por linha da grade e no painel de edição; ao pausar, soma ao `DuracaoSegundos`.
- [x] Exibição do cronômetro ativo na barra superior (descrição + tempo correndo); clicar seleciona a atividade.
- [x] Iniciar cronômetro numa atividade de outro dia: oferecer "Repetir hoje e iniciar".
- [x] Aviso se o cronômetro passar de X horas ou atravessar a meia-noite.

## Arquivos previstos
- `Services/CronometroService.cs`
- `Data/Migracoes/002_Cronometro.sql`

## Critérios de aceite
- [ ] Cronômetro continua correto após fechar e reabrir o app.
- [ ] Iniciar um segundo cronômetro pausa o primeiro e soma o tempo dele.
- [ ] Minutos arredondados corretamente com os segundos medidos.

## Notas de implementação
- Migração `002_Cronometro.sql`: tabela com no máximo uma linha (atividade + início); `ON DELETE CASCADE` com a atividade.
- `Services/CronometroService.cs` (estado, gravação, soma ao pausar; testado em `CronometroServiceTests` com relógio controlado) + `Services/FluxoCronometroService.cs` (diálogos).
- O tempo só é somado à atividade ao **pausar** (`AdicionarTempo` no banco), então editar a atividade com o cronômetro ligado não perde nada.
- Onde fica: botão ▶/⏸ na primeira coluna da grade, `Ctrl+T`, menu de contexto, botão de cronômetro no painel ("Salvar e ligar o cronômetro") e, na barra superior, descrição + tempo correndo + pausar. Clicar na descrição leva à atividade na listagem.
- A linha cronometrada mostra o tempo subindo ao vivo (em destaque).
- "Tempo suspeito" = 10 h ou mais, ou passou da meia-noite: aviso durante a contagem, aviso ao reabrir o app e pergunta Somar/Descartar ao pausar.
- Excluir a atividade cronometrada pausa o cronômetro antes (somando), para o "Desfazer" restaurar com o tempo.
