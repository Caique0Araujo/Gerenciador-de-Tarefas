; =============================================================================
; Instalador do Gerenciador de Atividades (Inno Setup 6 — https://jrsoftware.org/isinfo.php)
;
; Normalmente é compilado pelo publicar.ps1, que informa a versão e a pasta publicada:
;   ISCC.exe /DVersaoApp=1.0.0 /DPastaPublicacao=C:\...\Publicacao\1.0.0\win-x64 GerenciadorAtividades.iss
; Também pode ser aberto e compilado direto no Inno Setup (usa os valores padrão abaixo).
; =============================================================================

#ifndef VersaoApp
  #define VersaoApp "1.0.0"
#endif
#ifndef PastaPublicacao
  #define PastaPublicacao "..\Publicacao\win-x64"
#endif
#ifndef Runtime
  #define Runtime "win-x64"
#endif

#define NomeApp "Gerenciador de Atividades"
#define ExeApp "Gerenciador de Atividades.exe"

[Setup]
; NUNCA altere o AppId: é ele que faz uma versão nova atualizar a instalada (em vez de instalar duas vezes).
AppId={{8F6B2C1E-5A3D-4E7B-9C2F-1D4A6B8E0F13}
; Mesmo nome do mutex do app (Helpers/InstanciaUnica.cs): com o app aberto, o instalador pede para fechá-lo.
AppMutex=GerenciadorAtividades-8F6B2C1E-5A3D-4E7B-9C2F-1D4A6B8E0F13
AppName={#NomeApp}
AppVersion={#VersaoApp}
AppVerName={#NomeApp} {#VersaoApp}
AppPublisher=Caique
VersionInfoVersion={#VersaoApp}
VersionInfoDescription=Instalador do {#NomeApp}
; Instala só para o usuário atual, sem pedir senha de administrador.
PrivilegesRequired=lowest
DefaultDirName={localappdata}\Programs\{#NomeApp}
DefaultGroupName={#NomeApp}
DisableProgramGroupPage=yes
DisableDirPage=auto
#if Runtime == "win-arm64"
ArchitecturesAllowed=arm64
ArchitecturesInstallIn64BitMode=arm64
#else
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
#endif
MinVersion=10.0.17763
OutputDir=..\Publicacao
OutputBaseFilename=GerenciadorAtividades-{#VersaoApp}-{#Runtime}-instalador
SetupIconFile=..\Gerenciador de Atividades\Resources\icone.ico
UninstallDisplayIcon={app}\{#ExeApp}
UninstallDisplayName={#NomeApp}
Compression=lzma2/max
SolidCompression=yes
WizardStyle=modern
; Fecha o app aberto antes de atualizar (e reabre depois, se estava aberto).
CloseApplications=yes
RestartApplications=yes

[Languages]
Name: "brazilianportuguese"; MessagesFile: "compiler:Languages\BrazilianPortuguese.isl"

[Tasks]
Name: "atalhoDesktop"; Description: "Criar atalho na área de trabalho"; GroupDescription: "Atalhos:"

[Files]
; Publicação self-contained em arquivo único: basta o .exe.
Source: "{#PastaPublicacao}\{#ExeApp}"; DestDir: "{app}"; Flags: ignoreversion

[Icons]
Name: "{group}\{#NomeApp}"; Filename: "{app}\{#ExeApp}"
Name: "{group}\Desinstalar {#NomeApp}"; Filename: "{uninstallexe}"
Name: "{userdesktop}\{#NomeApp}"; Filename: "{app}\{#ExeApp}"; Tasks: atalhoDesktop

[Run]
Filename: "{app}\{#ExeApp}"; Description: "Abrir o {#NomeApp}"; Flags: nowait postinstall skipifsilent

; Observação: a desinstalação NÃO apaga os dados do usuário em %LOCALAPPDATA%\GerenciadorAtividades
; (banco de atividades, logs e preferências). Assim, reinstalar ou atualizar preserva o histórico.
