<#
.SYNOPSIS
    Publica o Gerenciador de Atividades: testes -> executável self-contained (arquivo único) -> zip portátil -> instalador.

.DESCRIPTION
    Gera em Publicacao\<versão>\:
      - <runtime>\Gerenciador de Atividades.exe         (roda sem o .NET instalado)
      - GerenciadorAtividades-<versão>-<runtime>-portatil.zip
      - GerenciadorAtividades-<versão>-<runtime>-instalador.exe   (se o Inno Setup 6 estiver instalado)

.PARAMETER Versao
    Nova versão no formato MAIOR.MENOR.CORREÇÃO (ex.: 1.1.0). Atualiza o <Version> do .csproj antes de publicar.
    Sem este parâmetro, usa a versão atual do .csproj.

.PARAMETER Runtime
    win-x64 (padrão) ou win-arm64.

.PARAMETER PularTestes
    Não roda os testes antes de publicar (não recomendado).

.PARAMETER SemInstalador
    Gera só o executável e o zip, sem compilar o instalador.

.EXAMPLE
    .\publicar.ps1
.EXAMPLE
    .\publicar.ps1 -Versao 1.1.0
.EXAMPLE
    .\publicar.ps1 -PularTestes -SemInstalador
#>
[CmdletBinding()]
param(
    [string]$Versao,
    [ValidateSet('win-x64', 'win-arm64')]
    [string]$Runtime = 'win-x64',
    [switch]$PularTestes,
    [switch]$SemInstalador
)

$ErrorActionPreference = 'Stop'
$inicio = Get-Date

$raiz = $PSScriptRoot
$projeto = Join-Path $raiz 'Gerenciador de Atividades\Gerenciador de Atividades.csproj'
$projetoTestes = Join-Path $raiz 'Gerenciador de Atividades.Testes\Gerenciador de Atividades.Testes.csproj'
$scriptInstalador = Join-Path $raiz 'Instalador\GerenciadorAtividades.iss'
$nomeExe = 'Gerenciador de Atividades.exe'

function Escrever-Etapa([string]$texto) {
    Write-Host ''
    Write-Host "==> $texto" -ForegroundColor Cyan
}

function Encerrar-ComErro([string]$texto) {
    Write-Host ''
    Write-Host "ERRO: $texto" -ForegroundColor Red
    exit 1
}

function Formatar-Tamanho([long]$bytes) {
    '{0:N1} MB' -f ($bytes / 1MB)
}

# ---------------------------------------------------------------------------
# 0. Pré-requisitos
# ---------------------------------------------------------------------------
if (-not (Get-Command dotnet -ErrorAction SilentlyContinue)) {
    Encerrar-ComErro 'O comando "dotnet" não foi encontrado. Instale o SDK do .NET 8 (ou abra o "Developer PowerShell" do Visual Studio).'
}
if (-not (Test-Path -LiteralPath $projeto)) {
    Encerrar-ComErro "Projeto não encontrado: $projeto"
}

# ---------------------------------------------------------------------------
# 1. Versão
# ---------------------------------------------------------------------------
$utf8SemBom = New-Object System.Text.UTF8Encoding($false)
$conteudoCsproj = [System.IO.File]::ReadAllText($projeto)

if ($Versao) {
    if ($Versao -notmatch '^\d+\.\d+\.\d+$') {
        Encerrar-ComErro "Versão inválida: '$Versao'. Use o formato MAIOR.MENOR.CORREÇÃO, por exemplo 1.1.0."
    }

    $conteudoCsproj = [regex]::Replace($conteudoCsproj, '<Version>[^<]*</Version>', "<Version>$Versao</Version>")
    [System.IO.File]::WriteAllText($projeto, $conteudoCsproj, $utf8SemBom)
}

$correspondencia = [regex]::Match($conteudoCsproj, '<Version>([^<]+)</Version>')
if (-not $correspondencia.Success) {
    Encerrar-ComErro 'Não encontrei <Version> no .csproj.'
}
$versaoAtual = $correspondencia.Groups[1].Value.Trim()

$pastaVersao = Join-Path $raiz "Publicacao\$versaoAtual"
$pastaSaida = Join-Path $pastaVersao $Runtime

Write-Host "Gerenciador de Atividades $versaoAtual ($Runtime)" -ForegroundColor White

# ---------------------------------------------------------------------------
# 2. Testes
# ---------------------------------------------------------------------------
if ($PularTestes) {
    Escrever-Etapa 'Testes PULADOS (-PularTestes)'
}
else {
    Escrever-Etapa 'Rodando os testes'
    & dotnet test $projetoTestes -c Release --nologo
    if ($LASTEXITCODE -ne 0) {
        Encerrar-ComErro 'Há testes falhando. Corrija antes de publicar (ou use -PularTestes por sua conta e risco).'
    }
}

# ---------------------------------------------------------------------------
# 3. Publicação self-contained em arquivo único
# ---------------------------------------------------------------------------
Escrever-Etapa "Publicando em $pastaSaida"
if (Test-Path -LiteralPath $pastaSaida) {
    Remove-Item -LiteralPath $pastaSaida -Recurse -Force
}

& dotnet publish $projeto `
    -c Release `
    -r $Runtime `
    --self-contained true `
    -p:PublishSingleFile=true `
    -p:IncludeNativeLibrariesForSelfExtract=true `
    -p:EnableCompressionInSingleFile=true `
    -p:PublishReadyToRun=true `
    -p:DebugType=embedded `
    -o $pastaSaida `
    --nologo
if ($LASTEXITCODE -ne 0) {
    Encerrar-ComErro 'Falha no dotnet publish.'
}

$exe = Join-Path $pastaSaida $nomeExe
if (-not (Test-Path -LiteralPath $exe)) {
    Encerrar-ComErro "O executável não foi gerado: $exe"
}

# ---------------------------------------------------------------------------
# 4. Zip portátil (o .exe roda direto, sem instalar)
# ---------------------------------------------------------------------------
Escrever-Etapa 'Gerando o zip portátil'
$zip = Join-Path $pastaVersao "GerenciadorAtividades-$versaoAtual-$Runtime-portatil.zip"
if (Test-Path -LiteralPath $zip) {
    Remove-Item -LiteralPath $zip -Force
}
Compress-Archive -Path (Join-Path $pastaSaida '*') -DestinationPath $zip -CompressionLevel Optimal

# ---------------------------------------------------------------------------
# 5. Instalador (Inno Setup 6)
# ---------------------------------------------------------------------------
$instalador = $null
if ($SemInstalador) {
    Escrever-Etapa 'Instalador PULADO (-SemInstalador)'
}
else {
    Escrever-Etapa 'Gerando o instalador'

    # Locais comuns de instalação (o instalador oficial e o winget por usuário)
    $candidatos = @()
    foreach ($base in @(${env:ProgramFiles(x86)}, $env:ProgramFiles, $env:LOCALAPPDATA)) {
        if ($base) {
            $candidatos += (Join-Path $base 'Inno Setup 6\ISCC.exe')
            $candidatos += (Join-Path $base 'Programs\Inno Setup 6\ISCC.exe')
        }
    }
    $iscc = $candidatos | Where-Object { Test-Path -LiteralPath $_ } | Select-Object -First 1
    if (-not $iscc) {
        $comando = Get-Command ISCC.exe -ErrorAction SilentlyContinue
        if ($comando) { $iscc = $comando.Source }
    }

    if (-not $iscc) {
        Write-Host 'Inno Setup 6 não encontrado: o instalador não foi gerado.' -ForegroundColor Yellow
        Write-Host '  Instale em https://jrsoftware.org/isdl.php (ou: winget install JRSoftware.InnoSetup) e rode o script de novo.' -ForegroundColor Yellow
        Write-Host '  O executável e o zip portátil já estão prontos.' -ForegroundColor Yellow
    }
    else {
        & $iscc "/DVersaoApp=$versaoAtual" "/DPastaPublicacao=$pastaSaida" "/DRuntime=$Runtime" "/O$pastaVersao" /Q $scriptInstalador
        if ($LASTEXITCODE -ne 0) {
            Encerrar-ComErro 'Falha ao compilar o instalador (Inno Setup).'
        }
        $instalador = Join-Path $pastaVersao "GerenciadorAtividades-$versaoAtual-$Runtime-instalador.exe"
    }
}

# ---------------------------------------------------------------------------
# 6. Resumo
# ---------------------------------------------------------------------------
$duracao = (Get-Date) - $inicio
Write-Host ''
Write-Host "Pronto! Versão $versaoAtual publicada em $([int]$duracao.TotalSeconds) s." -ForegroundColor Green
Write-Host ''
Write-Host ("  Executável : {0} ({1})" -f $exe, (Formatar-Tamanho (Get-Item -LiteralPath $exe).Length))
Write-Host ("  Portátil   : {0} ({1})" -f $zip, (Formatar-Tamanho (Get-Item -LiteralPath $zip).Length))
if ($instalador -and (Test-Path -LiteralPath $instalador)) {
    Write-Host ("  Instalador : {0} ({1})" -f $instalador, (Formatar-Tamanho (Get-Item -LiteralPath $instalador).Length))
}
Write-Host ''
Write-Host 'Dica: antes de instalar por cima da versão anterior, faça uma cópia de %LOCALAPPDATA%\GerenciadorAtividades\atividades.db' -ForegroundColor DarkGray
