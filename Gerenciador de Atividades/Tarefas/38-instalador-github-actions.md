# 38 – Gerar o instalador pelo GitHub Actions

**Fase:** 2 – Backlog do uso · **Status:** ✅ Concluída (verificada pelo usuário em 16/10/2026) · **Depende de:** 30 · **Referência:** PUBLICACAO.md
**Origem:** pedido do usuário em 15/10/2026: automatizar a geração do instalador, de graça, com o GitHub Actions.

## Objetivo
Gerar o instalador e o zip portátil numa máquina Windows do GitHub, sem depender do computador do usuário, e
publicá-los numa **Release** do repositório.

## Decisões (usuário, 15/10/2026)
- Repositório **privado** no plano Free (2.000 minutos/mês de Actions; Windows consome mais rápido que Linux; cada
  publicação leva poucos minutos).
- Disparo **pelos dois jeitos**: tag de versão (`v1.2.0`) e botão manual (Run workflow).

## Escopo
- [x] `.github/workflows/publicar.yml` (na raiz do repositório):
  - gatilhos: `push` de tags `v*.*.*` e `workflow_dispatch` com `versao` (opcional) e `criar_release` (padrão: sim);
  - `windows-latest`, .NET 8 (`actions/setup-dotnet`), cache dos pacotes NuGet;
  - versão: da tag (sem o "v"), do campo manual ou do `<Version>` do `.csproj`; validada no formato X.Y.Z;
  - Inno Setup instalado via Chocolatey só se a máquina não tiver;
  - roda o **mesmo `publicar.ps1`** (testes → publish self-contained → zip → instalador); teste falhando = nada publicado;
  - confere se o instalador foi gerado; guarda `.exe` e `.zip` como artefato da execução (5 dias);
  - cria a Release `vX.Y.Z` (com notas automáticas) ou, se já existir, substitui os arquivos; na execução manual a tag
    é criada no commit da execução.
- [x] Documentação: seção "Publicar pelo GitHub Actions" no PUBLICACAO.md e resumo no README.

## Critérios de aceite
- [ ] `git push origin v1.2.0` gera a Release "Gerenciador de Atividades 1.2.0" com o instalador e o zip.
- [ ] Run workflow com a versão informada faz o mesmo (criando a tag).
- [ ] Teste falhando interrompe a execução sem publicar.
- [ ] O instalador baixado instala e abre a versão certa (Configurações → Sobre).

## Notas de implementação
- Permissão `contents: write` declarada no workflow (para criar a Release e a tag com o `GITHUB_TOKEN`). Se a conta
  restringir, liberar em Settings → Actions → General → Workflow permissions → "Read and write permissions".
- A versão é aplicada só durante o build (o `publicar.ps1` grava no `.csproj` da máquina do GitHub); nada é commitado
  de volta. Atualizar o `<Version>` no repositório continua opcional (vale para builds locais).
- Entradas digitadas no Run workflow chegam ao script por variável de ambiente, nunca interpoladas no código.
- Sem assinatura de código (certificado pago): o SmartScreen continua avisando na primeira instalação.
- Ações usadas na versão `v4` (checkout, setup-dotnet, cache, upload-artifact); dá para subir de versão quando o GitHub
  pedir.
- Não testado aqui (precisa rodar no GitHub). Ver o checklist no fim da conversa de 15/10/2026 / PUBLICACAO.md.
- Ajuste (16/10/2026): as tags `1.2.6` e `1.3.1` foram criadas sem o "v" e não dispararam o workflow (o filtro era
  só `v*.*.*`). Agora o gatilho aceita `v*.*.*` e `[0-9]*.[0-9]*.[0-9]*`, e a Release usa o nome da própria tag (antes
  criaria uma segunda tag `v…`). Passo a passo completo de publicação (sem branch nova; tag no `master`) no PUBLICACAO.md.
- Ajuste (17/10/2026): uma execução manual sem versão usou o `<Version>` do `.csproj` (1.0.0, nunca atualizado no
  repositório) e publicou a Release `v1.0.0` com o código novo. A versão passou a ser **obrigatória** na execução
  manual. Pendente de confirmação: tag `v1.3.3` enviada deu 403 ao criar a Release (tag já existente), enquanto a
  manual com tag nova funcionou — teste sugerido: Run workflow com 1.3.3.
