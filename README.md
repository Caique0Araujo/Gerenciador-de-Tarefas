# Gerenciador de Atividades

Aplicativo desktop para Windows que **registra e acompanha as atividades do dia a dia de trabalho**, substituindo a
planilha de controle de horas. Tem cronômetro embutido, resumo pronto para a reunião diária (daily) e relatórios que
somam o tempo investido em cada card.

![.NET 8](https://img.shields.io/badge/.NET-8-512BD4) ![WPF](https://img.shields.io/badge/WPF-Fluent%20(WPF--UI)-0078D4) ![SQLite](https://img.shields.io/badge/dados-SQLite-003B57) ![Versão](https://img.shields.io/badge/vers%C3%A3o-1.0.0-7C3AED)

---

## Funcionalidades

- **Listagem de atividades** agrupada por dia, com totais do dia e do filtro (tempo total e quanto falta registrar).
- **Filtros dinâmicos**: ciclo (padrão: o atual), período, projeto (incluindo "Geral"), tipo, registrado e busca de texto.
- **Painel de criar/editar** pensado para o teclado: `Ctrl+N` → digitar → `Ctrl+S`.
  - Tempo em qualquer formato (`4h 32m`, `4:32`, `1,5h`, `272`), sincronizado com os **minutos** (4h 32m = 272).
  - Digitar `FSL-123 …` seleciona o projeto pela **sigla do Jira**, e `123 …` completa para `FSL-123 – …`.
  - Sugestões a partir das descrições anteriores.
- **Cronômetro**: ▶/⏸ em cada atividade, tempo ao vivo na barra superior; avisa se ficou esquecido ligado, pausa ao encerrar o app e tem **hora limite** opcional (pergunta ou pausa sozinho no fim do expediente).
- **Quadro Kanban** (`Ctrl+L`): as mesmas atividades em cartões, por status ou pelos dias da semana, com arrastar e
  soltar (muda status/data; Ctrl+arrastar copia para outro dia).
- **Repetir hoje** (`Ctrl+D`): copia atividades recorrentes com a data de hoje e o tempo zerado.
- **Controle de registro**: marca o que já foi lançado no sistema oficial, com indicador "HH:MM a registrar".
- **Registro em planilhas do Google Sheets** (opcional): botão em cada atividade que adiciona uma linha na planilha
  do tipo dela, com colunas configuráveis em JSON. Veja "Registro em planilhas" abaixo.
- **Resumo para a daily** (`Ctrl+Shift+D`): o que foi feito no dia útil anterior, agrupado e somado, pronto para copiar.
- **Relatórios** por atividade, projeto e tipo: atividades com o mesmo código de card (ex.: `FSL-123`) somam numa linha só.
- **Ícone na bandeja** perto do relógio: nova atividade, daily e pausar/retomar o cronômetro sem abrir a janela; opção de fechar para a bandeja.
- **Abre uma vez só**: abrir o app de novo traz a janela que já está aberta para frente.
- **Excluir com desfazer**, tema claro/escuro (ou acompanhando o Windows) e atalhos para tudo (`F1` lista todos).
- Cadastros de **tipos**, **projetos** (sigla do Jira opcional) e **ciclos** (sprints, sem datas fixas).

## Tecnologias

| | |
|---|---|
| Plataforma | .NET 8 · WPF (`net8.0-windows`) |
| Interface | [WPF-UI](https://github.com/lepoco/wpfui) 4 (visual Windows 11 / Fluent) |
| Arquitetura | MVVM com [CommunityToolkit.Mvvm](https://learn.microsoft.com/dotnet/communitytoolkit/mvvm/) · Generic Host (injeção de dependência) |
| Dados | SQLite (`Microsoft.Data.Sqlite`) + Dapper, com migrações versionadas |
| Testes | xUnit |
| Instalador | Inno Setup 6 |

## Requisitos para desenvolver

- Windows 10 (1809+) ou 11
- [SDK do .NET 8](https://dotnet.microsoft.com/download/dotnet/8.0)
- Visual Studio 2022 **17.13 ou mais recente** (carga de trabalho "Desenvolvimento para desktop com .NET"); a solution usa o formato `.slnx`
- Opcional: [Inno Setup 6](https://jrsoftware.org/isdl.php), para gerar o instalador

## Como rodar

```powershell
git clone <url-do-repositório>
cd "Gerenciador de Atividades"
dotnet run --project ".\Gerenciador de Atividades\Gerenciador de Atividades.csproj"
```

Ou abra `Gerenciador de Atividades.slnx` no Visual Studio e pressione `F5`.

Na primeira execução o banco é criado automaticamente, com os tipos e projetos padrão, e o app pede o nome do ciclo atual.

## Testes

```powershell
dotnet test ".\Gerenciador de Atividades.Testes\Gerenciador de Atividades.Testes.csproj"
```

São cerca de 300 testes: regras de negócio, repositórios (banco SQLite temporário), parser de tempo, daily, relatórios,
cronômetro (com relógio simulado) e desempenho com 5.000 atividades.

## Publicar (executável e instalador)

```powershell
.\publicar.ps1                 # ou duplo clique em publicar.cmd
.\publicar.ps1 -Versao 1.1.0   # atualiza a versão e publica
```

Gera em `Publicacao\<versão>\` o `.exe` **self-contained** (roda sem o .NET instalado), um zip portátil e o instalador.
Detalhes, opções e problemas comuns: [PUBLICACAO.md](Gerenciador%20de%20Atividades/PUBLICACAO.md).

**Pelo GitHub Actions** (sem usar o computador): envie uma tag de versão (`git tag v1.2.0` e `git push origin v1.2.0`)
ou rode **Actions → Publicar instalador → Run workflow**. O instalador e o zip saem numa **Release** do repositório.
Veja "Publicar pelo GitHub Actions" no [PUBLICACAO.md](Gerenciador%20de%20Atividades/PUBLICACAO.md).

## Registro em planilhas (Google Sheets)

Opcional, desligado por padrão (Configurações → Registro em planilhas). Cada **planilha** atende um ou mais tipos
de atividade; o app manda as células prontas para um script publicado na própria planilha (Google Apps Script),
que grava na **próxima linha vazia** (pela coluna de referência).

1. Configurações → Registro em planilhas → ligue a chave e clique em **Nova planilha**.
2. Clique em **Copiar script** (ele já leva o token secreto desta planilha).
3. Na planilha: **Extensões → Apps Script**, apague o que houver, cole e salve.
4. **Implantar → Nova implantação → App da Web**, com "Executar como: **Eu**" e "Quem pode acessar: **Qualquer pessoa**".
   Autorize o acesso quando o Google pedir.
5. Copie a **URL do App da Web** para o campo do app, marque os **tipos** que vão para essa planilha e ajuste o
   **mapeamento** (a prévia mostra a linha que seria gravada).
6. Salve e, se quiser, clique em **Testar envio** (confere tudo sem gravar e diz qual é a próxima linha livre).

Na listagem aparece a coluna **Planilha**: ☁ envia, ✓ indica que já foi enviada (enviar de novo pede confirmação).
Se mudar o script, publique em **Gerenciar implantações → editar → Nova versão** para manter a mesma URL. Se gerar
um novo token, cole o script de novo.

Mapeamento (exemplo):

```json
{
  "aba": "Página1",
  "colunaReferencia": "A",
  "fixos": { "Responsavel": "Seu nome" },
  "colunas": [
    { "valor": "{Agora}", "tipo": "datahora" },
    { "valor": "{Data}", "tipo": "data" },
    { "valor": "{Responsavel}" },
    { "valor": "{CodigoCard} – {DescricaoSemCodigo}" },
    { "valor": "{Minutos}", "tipo": "numero" },
    { "valor": "" },
    { "valor": "Sprint {Ciclo}" }
  ]
}
```

Cada item de `colunas` é uma coluna a partir da A (`{ "valor": "" }` pula uma; `"coluna": "F"` manda para uma letra).
Campos: `Agora` (data e hora do envio, como o "Carimbo de data/hora" de planilhas de formulário), `Data`, `DiaSemana`, `Tipo`, `Projeto`, `ProjetoSigla`, `ProjetoRotulo`, `Descricao`, `CodigoCard`,
`DescricaoSemCodigo`, `Tempo`, `Minutos`, `Horas`, `TempoPrevisto`, `MinutosPrevistos`, `Ciclo`, `Status`,
`Observacoes` (formatos com `{Data:MM/yyyy}`, `{Horas:0.0}`). `tipo`: `texto` (padrão), `numero`, `data` ou `datahora`.

**Planilha de respostas de um Google Forms:** use a coluna do carimbo de data/hora (normalmente a A) como
`colunaReferencia`, preenchida com `{ "valor": "{Agora}", "tipo": "datahora" }`; as demais colunas seguem a ordem das
perguntas.

## Onde ficam os dados

Tudo em `%LOCALAPPDATA%\GerenciadorAtividades\`, fora da pasta do programa: atualizar, reinstalar ou desinstalar
**não apaga** o histórico.

| Arquivo | Conteúdo |
|---|---|
| `atividades.db` | Banco SQLite (atividades, tipos, projetos, ciclos, configurações, cronômetro) |
| `logs\log_AAAAMMDD.txt` | Log de erros e eventos |
| `janela.json` | Tamanho e posição da janela |

## Estrutura

```
Gerenciador de Atividades/                 ← raiz da solution
├── Gerenciador de Atividades/             ← aplicativo WPF
│   ├── Models/          entidades e filtros
│   ├── ViewModels/      MVVM (páginas, diálogos, filtros, formulário)
│   ├── Views/           janela, páginas, painéis, diálogos, controles
│   ├── Services/        regras de negócio (ciclos, daily, relatórios, cronômetro, siglas…)
│   ├── Data/            conexão, migrações SQL e repositórios
│   ├── Helpers/         tempo, datas, log, conversores
│   ├── Resources/       estilos e ícone
│   ├── Tarefas/         plano de implementação e progresso
│   ├── CLAUDE.md        especificação do projeto
│   └── PUBLICACAO.md    guia de publicação
├── Gerenciador de Atividades.Testes/      ← testes (xUnit)
├── Instalador/          script do Inno Setup
├── publicar.ps1         publicação automatizada (publicar.cmd para duplo clique)
└── Gerenciador de Atividades.slnx
```

## Atalhos principais

| Atalho | Ação |
|---|---|
| `Ctrl+N` | Nova atividade (de qualquer tela) |
| `Ctrl+S` / `Ctrl+Shift+S` | Salvar / salvar e criar outra |
| `Ctrl+D` | Repetir hoje |
| `Ctrl+T` | Iniciar/pausar o cronômetro |
| `Ctrl+R` | Marcar/desmarcar como registrada |
| `Del` / `Ctrl+Z` | Excluir / desfazer exclusão |
| `Ctrl+F` | Buscar |
| `Ctrl+Shift+D` | Resumo para a daily |
| `F1` | Lista completa de atalhos |

## Documentação e roadmap

- [CLAUDE.md](Gerenciador%20de%20Atividades/CLAUDE.md): especificação completa (regras de negócio, modelo de dados, decisões).
- [Tarefas](Gerenciador%20de%20Atividades/Tarefas/README.md): plano em mini tarefas com o status de cada uma.
  - ✅ Fase 0 (base) e Fase 1 (MVP) concluídas.
  - Fase 2 em andamento: cronômetro, publicação e ícone na bandeja prontos. Próximos: backup automático, exportação para Excel, filtros favoritos.
