# Como publicar o Gerenciador de Atividades (gerar o executável e o instalador)

Este guia mostra como transformar o projeto em um **programa que roda em qualquer Windows**, sem precisar do
Visual Studio nem do .NET instalado, e depois como empacotar isso num **instalador**.

---

## Jeito rápido: `publicar.ps1`

Na raiz da solution (`C:\Projetos\Gerenciador de Atividades`) há um script que faz tudo de uma vez:
roda os testes → publica o `.exe` self-contained → gera um **zip portátil** → gera o **instalador**.

- **Duplo clique em `publicar.cmd`**, ou no PowerShell:
  ```powershell
  .\publicar.ps1                      # usa a versão atual do .csproj
  .\publicar.ps1 -Versao 1.1.0        # atualiza a versão e publica
  .\publicar.ps1 -SemInstalador       # só o .exe e o zip
  .\publicar.ps1 -PularTestes         # não roda os testes (não recomendado)
  .\publicar.ps1 -Runtime win-arm64   # para PCs com processador ARM
  ```
- Se o PowerShell disser que a execução de scripts está desabilitada, use o `publicar.cmd` ou rode
  `powershell -ExecutionPolicy Bypass -File .\publicar.ps1`.
- Para o instalador é preciso ter o **Inno Setup 6** (https://jrsoftware.org/isdl.php ou `winget install JRSoftware.InnoSetup`).
  Sem ele, o script gera o `.exe` e o zip e avisa.

Resultado em `Publicacao\<versão>\`:

| Arquivo | Para quê |
|---|---|
| `win-x64\Gerenciador de Atividades.exe` | O programa (roda sem o .NET instalado) |
| `GerenciadorAtividades-<versão>-win-x64-portatil.zip` | Versão portátil: descompactar e usar |
| `GerenciadorAtividades-<versão>-win-x64-instalador.exe` | Instalador (menu Iniciar, atalho, desinstalação) |

Arquivos envolvidos: `publicar.ps1`, `publicar.cmd`, `Instalador\GerenciadorAtividades.iss` e
`Gerenciador de Atividades\Properties\PublishProfiles\FolderProfile.pubxml`.

O restante deste guia explica o que o script faz por baixo dos panos e como fazer cada passo à mão.

---

## Publicar pelo GitHub Actions (sem usar o seu computador)

O workflow `.github/workflows/publicar.yml` faz tudo numa máquina Windows do GitHub: roda os testes, executa o
`publicar.ps1` (com o Inno Setup) e cria uma **Release** com o instalador e o zip portátil para baixar.

### Passo a passo de uma nova versão

**Não precisa criar branch para publicar.** A publicação é disparada por uma **tag** num commit do `master`. Branches
continuam servindo só para desenvolver (ex.: `kanban`), como já está sendo feito.

1. **Termine a funcionalidade** na branch de trabalho, compile, rode os testes e faça commit/push.
2. **Junte no `master`** (Pull Request no GitHub → Merge), como no PR do kanban.
3. **Atualize o `master` local** (Visual Studio: troque para `master` e clique em *Pull*; ou no terminal):

   ```powershell
   git checkout master
   git pull
   ```

4. **Crie a tag da versão e envie** (sempre `MAIOR.MENOR.CORREÇÃO`; com ou sem "v", prefira com):

   ```powershell
   git tag v1.4.0
   git push origin v1.4.0
   ```

   No Visual Studio: *Git → Gerenciar Branches* → botão direito no último commit do `master` → *Nova Marca* (`v1.4.0`)
   → depois *Git → Enviar por push* marcando "enviar marcas" (ou rode só o `git push origin v1.4.0`).
5. **Acompanhe** em GitHub → **Actions** → "Publicar instalador" (uns 5 a 10 minutos).
6. **Baixe** em GitHub → **Releases** → "Gerenciador de Atividades 1.4.0" (instalador e zip). Também ficam por 5 dias
   em **Artifacts**, na página da execução.

> O `git push` comum **não envia tags**. Sem o `git push origin <tag>` (ou "enviar marcas"), a tag fica só no seu
> computador e nada acontece no GitHub.

### Qual número usar
- **CORREÇÃO** (1.4.0 → 1.4.1): só correções.
- **MENOR** (1.4.0 → 1.5.0): funcionalidade nova (ex.: o quadro Kanban).
- **MAIOR** (1.x → 2.0.0): mudança grande.
- Nunca reaproveite uma tag já enviada. Se algo der errado numa versão, publique a próxima (1.4.1).

### Disparar na mão (sem tag)
GitHub → aba **Actions** → **Publicar instalador** → **Run workflow** → escolha a branch `master`, informe a versão
(ex.: `1.4.0`; **obrigatória** — vazia, a execução para com aviso) e deixe marcado "Criar/atualizar a Release". A tag `v1.4.0` é criada sozinha
no commit escolhido. Útil para refazer uma versão que falhou: rodar de novo para uma versão que já tem Release
substitui os arquivos dela.

### Se a tag não disparou nada
- **Formato da tag:** precisa ser `v1.4.0` ou `1.4.0` (três números). `v1.4` ou `versao-1.4` não disparam.
- **A tag foi enviada?** Confira em GitHub → *Code* → *Tags*. Se não estiver lá, rode `git push origin v1.4.0`.
- **A tag está num commit que tem o workflow?** O GitHub lê o `publicar.yml` do commit da tag; tags em commits
  antigos (antes do workflow existir, ou antes desta correção para tags sem "v") não disparam.
- **Tag errada?** Apague e crie de novo (só se ainda não foi usada para uma Release):

  ```powershell
  git tag -d v1.4.0
  git push origin :refs/tags/v1.4.0
  ```

### Observações
- A versão vem da tag (ou do campo da execução manual) e vale só para o build: o `.csproj` do repositório não é
  alterado. Para o número aparecer certo também ao rodar pelo Visual Studio, atualize o `<Version>` quando quiser.
- Se algum teste falhar, nada é publicado (o erro aparece no log da execução, aba Actions).
- Custo: repositório privado no plano Free tem 2.000 minutos/mês de Actions (máquinas Windows gastam mais rápido que
  Linux); cada publicação leva poucos minutos.
- Se a criação da Release falhar com erro de permissão: Settings → Actions → General → Workflow permissions →
  "Read and write permissions".

## 1. Conceitos (o "nome que você esqueceu")

| Termo | O que significa | Opção |
|---|---|---|
| **Publish** | Compila em modo Release e junta tudo o que o app precisa numa pasta de saída. | `dotnet publish` |
| **Self-contained** (implantação *independente*) | Inclui o **próprio .NET** junto com o app. Quem recebe não precisa instalar nada. | `--self-contained true` |
| **Framework-dependent** (*dependente de estrutura*) | O contrário: o app é pequeno, mas o PC precisa ter o .NET 8 Desktop Runtime. | `--self-contained false` |
| **Single-file** (arquivo único) | Empacota tudo num **único `.exe`**. | `-p:PublishSingleFile=true` |
| **RID** (runtime identifier) | Para qual sistema/arquitetura gerar. Para Windows 64 bits: `win-x64`. | `-r win-x64` |
| **ReadyToRun** | Pré-compila o código para o app **abrir mais rápido**. O arquivo fica um pouco maior. | `-p:PublishReadyToRun=true` |

> Para este projeto a combinação recomendada é **self-contained + single-file + win-x64**.
> O usuário final recebe um `.exe` e pronto.

**Não usar `PublishTrimmed`** (remoção de código não usado): **não é suportado em WPF** e quebra o app.

---

## 2. Antes de publicar

1. **Rode todos os testes** (Test Explorer ou `dotnet test`). Só publique com tudo verde.
2. **Atualize a versão** em `Gerenciador de Atividades.csproj` (ou use `.\publicar.ps1 -Versao X.Y.Z`, que faz isso):
   ```xml
   <Version>1.0.0</Version>
   ```
   A versão aparece em **Configurações → Sobre**. Use `MAIOR.MENOR.CORREÇÃO` (ex.: `1.1.0` para novidades, `1.0.1` para correções).
3. **Ícone do app:** já configurado (`Resources\icone.ico`, via `<ApplicationIcon>` no csproj). Para trocar, substitua o arquivo mantendo o nome.

> **Os dados do usuário não ficam junto do programa.** O banco, os logs e o estado da janela ficam em
> `%LOCALAPPDATA%\GerenciadorAtividades`. Por isso atualizar ou reinstalar o app **não apaga as atividades**.

---

## 3. Publicar pela linha de comando (recomendado)

Abra o **PowerShell** (ou o *Terminal do Desenvolvedor* do Visual Studio) na pasta da solution
(`C:\Projetos\Gerenciador de Atividades`) e rode:

```powershell
dotnet publish ".\Gerenciador de Atividades\Gerenciador de Atividades.csproj" `
  -c Release `
  -r win-x64 `
  --self-contained true `
  -p:PublishSingleFile=true `
  -p:IncludeNativeLibrariesForSelfExtract=true `
  -p:EnableCompressionInSingleFile=true `
  -p:PublishReadyToRun=true `
  -p:DebugType=embedded `
  -o ".\Publicacao\win-x64"
```

O resultado fica em `Publicacao\win-x64\Gerenciador de Atividades.exe`.

**O que cada opção faz:**

| Opção | Por quê |
|---|---|
| `"...\Gerenciador de Atividades.csproj"` | Publica **só o app**. Não publique a solution: ela inclui o projeto de testes. |
| `-c Release` | Compilação otimizada, sem modo de depuração. |
| `-r win-x64` | Windows 64 bits. Para PCs com processador ARM use `win-arm64`. |
| `--self-contained true` | Leva o .NET junto. Não é preciso instalar nada no PC de destino. |
| `-p:PublishSingleFile=true` | Gera um único `.exe`. |
| `-p:IncludeNativeLibrariesForSelfExtract=true` | Coloca **dentro do `.exe`** também as DLLs nativas (WPF e **SQLite**). Sem isso, elas ficam soltas ao lado do `.exe`. |
| `-p:EnableCompressionInSingleFile=true` | Comprime o `.exe` (cerca de 150 MB → 70 MB). Custa um pouco mais de tempo na primeira abertura. Pode remover se preferir abrir mais rápido. |
| `-p:PublishReadyToRun=true` | O app abre mais rápido. |
| `-p:DebugType=embedded` | Mantém as informações de depuração **dentro do `.exe`**, para que os erros no log tragam a linha do código. Use `none` para gerar sem elas. |
| `-o ".\Publicacao\win-x64"` | Pasta de saída. |

> Na primeira execução, o `.exe` extrai as DLLs nativas para uma pasta temporária do usuário
> (`%TEMP%\.net\...`). Isso é normal e só acontece uma vez por versão.

### Testar o resultado

1. Abra `Publicacao\win-x64\Gerenciador de Atividades.exe` com o Visual Studio fechado.
2. O ideal é testar também em **outro PC** (ou numa máquina virtual) **sem** o .NET instalado.
3. Confira se as atividades aparecem: o app lê o mesmo banco em `%LOCALAPPDATA%\GerenciadorAtividades`.

---

## 4. Publicar pelo Visual Studio (alternativa com assistente)

1. No **Gerenciador de Soluções**, clique com o botão direito no projeto **Gerenciador de Atividades** → **Publicar...**
2. Destino: **Pasta** → Avançar → **Pasta** → escolha `Publicacao\win-x64` → Concluir.
3. Na tela do perfil, clique em **Mostrar todas as configurações** (ou no lápis ao lado das opções) e defina:
   - **Configuração:** `Release`
   - **Estrutura de destino:** `net8.0-windows`
   - **Modo de implantação:** `Independente` *(é o self-contained)*
   - **Runtime de destino:** `win-x64`
   - **Opções de publicação de arquivo:**
     - ☑ **Produzir arquivo único**
     - ☑ **Habilitar a compilação ReadyToRun**
     - ☐ Cortar código não utilizado *(deixe desmarcado: não funciona com WPF)*
4. Salve e clique em **Publicar**.

O Visual Studio salva essas escolhas em `Properties\PublishProfiles\FolderProfile.pubxml`.
Para ficar igual à linha de comando, abra esse arquivo e confira se tem estas linhas:

```xml
<Project>
  <PropertyGroup>
    <Configuration>Release</Configuration>
    <Platform>Any CPU</Platform>
    <PublishDir>..\Publicacao\win-x64\</PublishDir>
    <PublishProtocol>FileSystem</PublishProtocol>
    <TargetFramework>net8.0-windows</TargetFramework>
    <RuntimeIdentifier>win-x64</RuntimeIdentifier>
    <SelfContained>true</SelfContained>
    <PublishSingleFile>true</PublishSingleFile>
    <IncludeNativeLibrariesForSelfExtract>true</IncludeNativeLibrariesForSelfExtract>
    <EnableCompressionInSingleFile>true</EnableCompressionInSingleFile>
    <PublishReadyToRun>true</PublishReadyToRun>
    <DebugType>embedded</DebugType>
  </PropertyGroup>
</Project>
```

Com o perfil salvo, dá para publicar também pela linha de comando:

```powershell
dotnet publish ".\Gerenciador de Atividades\Gerenciador de Atividades.csproj" -p:PublishProfile=FolderProfile
```

---

## 5. Gerar o instalador (Inno Setup)

Com o `.exe` publicado, você pode simplesmente **copiar o arquivo** para quem vai usar: ele é portátil.
Um **instalador** é mais profissional: cria atalho no menu Iniciar e na área de trabalho, aparece em
"Aplicativos instalados" e permite desinstalar.

A forma mais simples e gratuita é o **Inno Setup** (https://jrsoftware.org/isinfo.php).

1. Instale o **Inno Setup 6**.
2. O script já está no projeto em `Instalador\GerenciadorAtividades.iss` (o `publicar.ps1` o compila sozinho).
   Abaixo, uma versão resumida para entender o que ele faz (o arquivo real também fecha o app aberto antes de atualizar e suporta ARM):

```ini
; Instalador do Gerenciador de Atividades (Inno Setup 6)
#define NomeApp "Gerenciador de Atividades"
#define VersaoApp "1.0.0"          ; mantenha igual ao <Version> do csproj
#define ExeApp "Gerenciador de Atividades.exe"
#define PastaPublicacao "..\Publicacao\win-x64"

[Setup]
AppId={{8F6B2C1E-5A3D-4E7B-9C2F-1D4A6B8E0F13}
AppName={#NomeApp}
AppVersion={#VersaoApp}
AppPublisher=Caique
DefaultDirName={localappdata}\Programs\{#NomeApp}
DefaultGroupName={#NomeApp}
DisableProgramGroupPage=yes
; Instala só para o usuário atual: não pede senha de administrador.
PrivilegesRequired=lowest
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
OutputDir=Saida
OutputBaseFilename=GerenciadorAtividades-{#VersaoApp}-Instalador
Compression=lzma2
SolidCompression=yes
WizardStyle=modern
UninstallDisplayIcon={app}\{#ExeApp}
; SetupIconFile=..\Gerenciador de Atividades\Resources\icone.ico   ; descomente quando houver ícone

[Languages]
Name: "brazilianportuguese"; MessagesFile: "compiler:Languages\BrazilianPortuguese.isl"

[Tasks]
Name: "atalhoDesktop"; Description: "Criar atalho na área de trabalho"; GroupDescription: "Atalhos:"

[Files]
Source: "{#PastaPublicacao}\{#ExeApp}"; DestDir: "{app}"; Flags: ignoreversion

[Icons]
Name: "{group}\{#NomeApp}"; Filename: "{app}\{#ExeApp}"
Name: "{userdesktop}\{#NomeApp}"; Filename: "{app}\{#ExeApp}"; Tasks: atalhoDesktop

[Run]
Filename: "{app}\{#ExeApp}"; Description: "Abrir o {#NomeApp}"; Flags: nowait postinstall skipifsilent
```

3. Para compilar o instalador, abra o `.iss` no Inno Setup e clique em **Build → Compile** (ou `Ctrl+F9`).
   Pela linha de comando:
   ```powershell
   & "C:\Program Files (x86)\Inno Setup 6\ISCC.exe" ".\Instalador\GerenciadorAtividades.iss"
   ```
4. O instalador sai em `Instalador\Saida\GerenciadorAtividades-1.0.0-Instalador.exe`.

**Sobre o script:**
- `AppId` identifica o programa. **Nunca mude esse valor entre versões**: é ele que faz o instalador novo atualizar o programa em vez de instalar uma segunda cópia.
- A desinstalação **não apaga** os dados em `%LOCALAPPDATA%\GerenciadorAtividades`: o histórico de atividades é preservado.
- Se algum dia a publicação gerar arquivos soltos além do `.exe` (por exemplo, sem `IncludeNativeLibrariesForSelfExtract`), troque a linha de `[Files]` por:
  `Source: "{#PastaPublicacao}\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs`

---

## 6. Roteiro rápido para cada nova versão

1. Rodar `.\publicar.ps1 -Versao X.Y.Z` (roda os testes, atualiza a versão, publica, gera zip e instalador).
2. Abrir o `.exe` publicado e conferir que está tudo certo.
3. **Antes de instalar por cima**, é prudente fazer uma cópia de `%LOCALAPPDATA%\GerenciadorAtividades\atividades.db`.

Sem o script: aumentar `<Version>` no csproj, rodar o `dotnet publish` da seção 3 e compilar o `.iss` passando a versão
(`ISCC.exe /DVersaoApp=X.Y.Z /DPastaPublicacao=<pasta publicada> Instalador\GerenciadorAtividades.iss`).

---

## 7. Problemas comuns

| Sintoma | Causa / solução |
|---|---|
| Windows mostra **"O Windows protegeu o computador"** (SmartScreen) | O `.exe` não tem assinatura digital. Clique em **Mais informações → Executar assim mesmo**. Para eliminar o aviso é preciso um certificado de assinatura de código (pago). |
| Antivírus bloqueia o `.exe` | Executáveis single-file que extraem DLLs às vezes geram falso positivo. Adicione uma exceção ou publique sem `PublishSingleFile` (pasta com vários arquivos). |
| Erro `NETSDK1047` (falta o destino `net8.0-windows/win-x64` no `project.assets.json`) | Rode `dotnet restore` com o mesmo `-r win-x64`, ou apague `bin` e `obj` e publique de novo. |
| Erro mencionando trimming / `PublishTrimmed` | Trimming não é suportado em WPF. Remova essa opção. |
| App abre e fecha sem mensagem | Veja o log em `%LOCALAPPDATA%\GerenciadorAtividades\logs`. |
| `.exe` muito grande | É esperado no self-contained (leva o .NET). Use `EnableCompressionInSingleFile=true`, ou publique *framework-dependent* (`--self-contained false`): o arquivo fica com poucos MB, mas o PC precisa ter o **.NET 8 Desktop Runtime**. |
| Publicou o projeto de testes junto | Publique o **`.csproj` do app**, não a solution. |

---

## 8. Alternativas (para o futuro)

- **ClickOnce** (Visual Studio → Publicar → ClickOnce): permite **atualização automática** pela rede ou por um site, mas exige um local de hospedagem.
- **MSIX**: pacote moderno da Microsoft Store/Windows. Exige assinatura com certificado.
