# 30 – Empacotamento e publicação

**Fase:** 2 – Produtividade · **Status:** ✅ Concluída (verificada pelo usuário em 17/10/2026) · **Depende de:** 21 · **Referência:** CLAUDE.md §6.1

## Objetivo
Gerar uma versão instalável/portátil.

## Escopo
- [x] Ícone do aplicativo (.ico) e metadados (versão, produto).
- [x] Perfil de publicação: self-contained, `win-x64`, `PublishSingleFile`, `ReadyToRun`.
- [x] Script `publicar.ps1` que gera a pasta/zip em `Publicacao/`.
- [x] Opcional: instalador simples (Inno Setup) com atalho no menu Iniciar.

## Arquivos previstos
- `Properties/PublishProfiles/*.pubxml`
- `publicar.ps1`

## Critérios de aceite
- [ ] O executável roda em uma máquina sem o .NET instalado.
- [ ] Dados do usuário (em `%LOCALAPPDATA%`) preservados ao atualizar.

## Notas de implementação
- Guia completo em `PUBLICACAO.md` (jeito rápido com o script + passo a passo manual + problemas comuns).
- Ícone `Resources/icone.ico` (16–256 px; no 16 px vira só o ✓) usado no .exe, na janela/barra de tarefas e no instalador.
- Metadados no csproj (versão **1.0.0**, descrição, empresa, copyright).
- Perfil `Properties/PublishProfiles/FolderProfile.pubxml`: self-contained, arquivo único, nativas embutidas, compressão, ReadyToRun, sem trimming.
- `publicar.ps1` (raiz da solution): `-Versao`, `-Runtime win-x64|win-arm64`, `-PularTestes`, `-SemInstalador`. Roda testes → publish → zip portátil → instalador (se o Inno Setup 6 estiver instalado) e mostra os tamanhos. `publicar.cmd` permite rodar com duplo clique, contornando a política de execução.
- Instalador (`Instalador/GerenciadorAtividades.iss`): instala por usuário (sem administrador), em português, atalho no menu Iniciar e opcional na área de trabalho, fecha o app aberto antes de atualizar, `AppId` fixo para atualizações, não apaga os dados do usuário ao desinstalar.
- Validado pelo Claude: sintaxe do script (PowerShell 7) e lógica de versão. **Falta o usuário:** rodar no Windows e testar o .exe numa máquina sem .NET.
