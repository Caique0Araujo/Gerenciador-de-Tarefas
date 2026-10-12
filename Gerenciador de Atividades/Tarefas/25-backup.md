# 25 – Backup automático e manual

**Fase:** 2 – Produtividade · **Status:** ⬜ Pendente · **Depende de:** 21 · **Referência:** CLAUDE.md §4.9, §6.3

## Objetivo
Proteger os dados contra perda.

## Escopo
- [ ] Backup automático diário ao abrir o app (se ainda não houve no dia) em `...\Backups\atividades_yyyyMMdd.db`, usando a API de backup do SQLite; manter os últimos N (configurável, padrão 14).
- [ ] Configurações: botões "Fazer backup agora" e "Restaurar backup" (com confirmação e backup prévio do estado atual).
- [ ] Opção de pasta de backup personalizada (ex.: OneDrive).

## Arquivos previstos
- `Services/BackupService.cs`

## Critérios de aceite
- [ ] Backup diário criado e antigos removidos conforme N.
- [ ] Restaurar volta exatamente ao estado do arquivo escolhido.

## Notas de implementação
_Registrar aqui decisões, desvios do plano e pendências encontradas durante a implementação._
