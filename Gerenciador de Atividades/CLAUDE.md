# Gerenciador de Atividades — Instruções Gerais do Projeto

> Documento vivo com a visão, as regras de negócio e as decisões técnicas do projeto.
> Toda implementação deve seguir o que está aqui. Ao mudar uma decisão, atualize este arquivo primeiro.

---

## 1. Visão

Aplicação desktop (Windows) para registrar e acompanhar atividades do dia a dia de trabalho, substituindo a planilha atual.
Prioridades, nesta ordem:

1. **Registrar rápido** — criar/repetir uma atividade deve levar poucos segundos e poder ser feito só pelo teclado.
2. **Encontrar fácil** — filtros dinâmicos, com a visão padrão mostrando apenas o ciclo (sprint) atual.
3. **Extrair valor** — resumo para a daily e totalizadores de tempo prontos para copiar/consultar.
4. **Interface moderna** — visual no estilo Windows 11 / Fluent (referências: Microsoft To Do, Notion, Linear, Toggl Track).

---

## 2. Glossário

| Termo | Significado |
|---|---|
| **Atividade** | Um registro de trabalho feito em um dia (ex.: "FSL-123 – Ajuste na tela de login" ou "Planejar treinamento", 01:30:00). |
| **Tipo** | Categoria da atividade, cadastrada pelo usuário (ex.: Implementação, Melhorias, Reuniões). |
| **Projeto** | Produto/sistema de um card de implementação (ex.: FalconSL), com a sigla do Jira opcional (ex.: `FSL`). Atividades de outros tipos ficam como **Geral**. |
| **Geral** | Como aparecem as atividades sem projeto (envolvem vários projetos ou nenhum). Não é um projeto cadastrado. |
| **Chave de agrupamento** | Valor calculado a partir da Descrição para somar atividades relacionadas (ver §7, regra 7). Não é um campo digitado. |
| **Ciclo** | Nome genérico para "sprint": um agrupador de atividades (ex.: "Sprint 42"). Não tem datas — a duração real varia. |
| **Registrado** | Indica se o tempo já foi lançado no sistema oficial (Jira, Azure DevOps, timesheet etc.). |
| **Daily** | Resumo do que foi feito no dia útil anterior, para a reunião diária. |

> **Nome do campo "Sprint":** adotado **"Ciclo"** na interface e no código.

---

## 3. Modelo de dados

### 3.1 Atividade
| Campo | Tipo | Obrigatório | Observações |
|---|---|---|---|
| `Id` | int | sim | Chave primária, autoincremento. |
| `Data` | date | não | Dia em que a atividade foi (ou será) realizada. Padrão: hoje. **Vazia = "Sem data"** (issue #10, tarefa 45): atividade planejada, o dia é escolhido depois (botão "Sem data" no painel). |
| `TipoId` | int | sim | FK para `TipoAtividade`. |
| `ProjetoId` | int | condicional | FK para `Projeto`. **Obrigatório** quando o tipo exige projeto (Implementação); **vazio** nos demais tipos, exibido como "Geral". |
| `Descricao` | texto (até 500) | sim | Descrição livre. Pode começar com o código do card (`FSL-123 – Ajuste login`) ou não ter código (`Planejar treinamento`). Autocompletar a partir do histórico. |
| `DuracaoSegundos` | int | sim | **Única fonte da verdade do tempo.** Padrão 0. |
| `CicloId` | int | sim | FK para `Ciclo`. Padrão: o ciclo atual; pode ser trocado no formulário. |
| `Registrado` | bool | sim | Padrão `false`. |
| `DataRegistro` | datetime | não | Preenchido automaticamente ao marcar como registrado. |
| `Observacoes` | texto longo | não | As **Anotações** da atividade (rótulo na interface). Editáveis no painel ou direto na linha expandida da lista, gravando enquanto digita. |
| `Subtarefas` | JSON | não | Passo a passo opcional (tarefa 44): `[{"Texto","Concluida"}]`. Não muda o status. Na lista: progresso "2/5" e uma **seta na ponta esquerda de cada linha** (ou Espaço) que abre embaixo a hierarquia com as subtarefas (marcar grava na hora) e as anotações editáveis; sem subtarefas nem anotações a seta fica apagada. No quadro: progresso com a lista no tooltip. |
| `TempoPrevistoSegundos` | int | não | Estimativa opcional, **só referência** (sem avisos nem destaque ao estourar). Copiada pelo "Repetir hoje". |
| `Status` | int | sim | 0 = A fazer, 1 = Executando, 2 = Concluída. Nova sem tempo → A fazer; com tempo → Concluída; iniciar o cronômetro → Executando (pausar não muda). Marcar como registrada → Concluída (desmarcar não muda). Na grade, clicar na etiqueta abre a lista de status (Alt+S). |
| `Ordem` | int | sim | Ordem manual dentro do dia (prioridade), interna. Nova atividade entra no topo do dia; Alt+↑/↓ reordena. |
| `CriadoEm` / `AlteradoEm` | datetime | sim | Auditoria simples. |

**Campos derivados (não gravados no banco, calculados a partir de `DuracaoSegundos`):**
- **Tempo investido** — formato `HH:MM:SS` (horas podem passar de 24, ex.: `26:15:00`).
- **Minutos totais** — inteiro (ex.: 04:32:00 → **272**). É o valor usado para lançar no sistema oficial, por isso aparece
  em destaque no formulário e na grade, com botão de copiar.

Regras do tempo:
- O usuário pode editar **qualquer um dos dois** (HH:MM:SS ou minutos); o outro é recalculado na hora.
- Aceitar entradas flexíveis no campo de tempo: `1:30` → 01:30:00, `90m` → 01:30:00, `1h30` → 01:30:00, `1,5h` → 01:30:00, `4h 32m` → 04:32:00.
- **Arredondamento:** os minutos são calculados e arredondados no próprio campo, ao minuto mais próximo
  (`04:32:00` → 272; `04:32:29` → 272; `04:32:30` → 273). Só importa quando há segundos (ex.: tempo vindo do cronômetro).

### 3.2 TipoAtividade (cadastro local)
| Campo | Tipo | Observações |
|---|---|---|
| `Id` | int | |
| `Nome` | texto (até 50) | Único. |
| `Cor` | texto (hex) | Usada como "etiqueta" colorida na listagem. |
| `Ativo` | bool | Tipos usados não são excluídos, apenas desativados (somem dos combos, continuam no histórico). |
| `Ordem` | int | Ordem de exibição nos combos. |
| `ExigeProjeto` | bool | Se `true`, a atividade desse tipo precisa ter projeto; se `false`, o campo Projeto fica desabilitado e vazio. |

Tipos iniciais (criados na primeira execução, editáveis): **Melhorias, Impedimentos, Implementação, Reuniões, Outros**.
Apenas **Implementação** vem com `ExigeProjeto = true`. Se no futuro outro tipo também tiver card de projeto, basta marcar a opção no cadastro do tipo.

### 3.3 Projeto (cadastro local)
| Campo | Tipo | Observações |
|---|---|---|
| `Id` | int | |
| `Nome` | texto (até 80) | Único. |
| `Sigla` | texto (até 10) | **Opcional.** Sigla do projeto no Jira, informada na criação. Única quando preenchida; gravada em maiúsculas, sem espaços. |
| `Cor` | texto (hex) | Etiqueta na listagem. |
| `Ativo` | bool | Projetos usados não são excluídos, apenas desativados. |

Projetos iniciais (criados na primeira execução, editáveis):

| Nome | Sigla |
|---|---|
| Eagle Gestão | `EG` |
| FalconSL | `FSL` |
| Eagle Gestão WEB | `EGW` |
| Supper Gestor IA | `SGI` |

Uso da sigla no dia a dia:
- **Projeto detectado pela descrição:** ao digitar uma descrição que começa com `FSL-123`, o projeto FalconSL é selecionado
  automaticamente. Se o tipo atual não aceita projeto, o tipo muda para Implementação (o usuário pode desfazer trocando o tipo).
- **Atalho de digitação:** com um projeto com sigla selecionado, digitar só o número do card no início da descrição
  (`123 Ajuste login`) completa para `FSL-123 – Ajuste login`.
- Na grade, o projeto aparece como etiqueta com a sigla (ou o nome, quando não houver sigla), com o nome completo no tooltip.

### 3.4 Ciclo
| Campo | Tipo | Observações |
|---|---|---|
| `Id` | int | |
| `Nome` | texto | Único. Ex.: "Sprint 42". |
| `Atual` | bool | Exatamente um ciclo é o atual. |
| `CriadoEm` | datetime | Usado para ordenar os ciclos (mais recente primeiro). |

- **Ciclo não tem data de início nem de fim**, porque a duração real é inconsistente. Uma atividade pertence a um ciclo
  porque foi vinculada a ele, e não pela data.
- **Ciclo atual** = o ciclo marcado como `Atual`. É o padrão para novas atividades e para o filtro inicial.
- **Iniciar novo ciclo:** ação na barra superior que cria o ciclo e já o marca como atual, sugerindo o nome
  incrementado ("Sprint 42" → "Sprint 43"). O anterior continua disponível nos filtros e relatórios.
- Na primeira execução, se não houver ciclos, o app pede o nome do primeiro.

### 3.5 Configurações
Chave/valor: tema, dias úteis, modelo do resumo da daily, última visão de filtros, etc.

### 3.6 Registro em planilhas (tarefa 37)
- `DestinoPlanilha`: `Nome` (único), `UrlWebApp` (App da Web do Apps Script), `TokenProtegido` (DPAPI, nunca em texto
  puro), `Mapeamento` (JSON: aba, coluna de referência, fixos e colunas).
- `DestinoPlanilhaTipo`: tipo → destino (cada tipo em no máximo um destino; vários tipos podem dividir o mesmo).
  Excluir o tipo ou o destino remove o vínculo.
- `EnvioPlanilha`: histórico dos envios bem-sucedidos (`AtividadeId`, `DestinoNome`, `Linha`, `EnviadoEm`), sem chave
  estrangeira para a atividade (desfazer exclusão mantém o histórico).

---

## 4. Funcionalidades

Legenda de prioridade: **[MVP]** essencial para a primeira versão · **[V2]** logo em seguida · **[Futuro]** ideias para depois.

### 4.1 Listagem de atividades [MVP]
- Grade (DataGrid) com as colunas: Projeto (etiqueta com sigla), Tipo (etiqueta colorida), Descrição, Tempo (HH:MM:SS),
  Minutos, Ciclo, Registrado (checkbox clicável direto na grade), Observações (ícone com tooltip quando houver).
- Agrupamento visual por **dia** (cabeçalho "Hoje · seg, 12/10 — 3 atividades · 07:45:00"), recolhível. A data fica no cabeçalho do dia, não em coluna.
  As atividades sem data ficam num grupo **"Sem data"**, sempre no topo.
- Ordenar por coluna ordena dentro de cada dia; os dias ficam sempre do mais recente para o mais antigo.
- Ordenação por qualquer coluna; padrão: data mais recente primeiro.
- **Rodapé com totalizador** do que está filtrado: quantidade de atividades, tempo total e tempo ainda não registrado.
- Duplo clique (ou `Enter`) abre a edição; seleção múltipla para ações em lote.
- **Quadro Kanban** [V2] (alternativa à lista, `Ctrl+L`; o app lembra a última escolha): cartões em colunas
  **por status** (A fazer · Executando · Concluída — esta só com a semana atual) ou **por dia** (dias úteis da semana
  escolhida, com navegação de semana; lançamentos em dias não úteis vão para uma coluna extra; as sem data, para a coluna **"Sem data"** à esquerda, de onde se
  arrasta para o dia, e vice-versa). Arrastar muda o status
  ou a data (e a ordem no dia); Ctrl+arrastar no modo por dia copia (regras do "Repetir hoje", com a data da coluna).
  Botão + por coluna, totais por coluna, cronômetro, seletor de status, copiar minutos e planilha no cartão. Filtros,
  painel, atalhos e menu de contexto são os mesmos da lista; no modo por dia, a semana substitui o filtro de período.
- **Copiar da grade** [V2]: botão 📋 nas células de Descrição e Minutos (aparece com o mouse sobre a linha ou com a
  linha selecionada) e itens "Copiar descrição/minutos" no botão direito. Se a linha faz parte de uma seleção múltipla,
  copia todas as selecionadas, uma por linha, na ordem da grade.
- Estado vazio amigável ("Nenhuma atividade neste ciclo. Pressione Ctrl+N para criar a primeira").

### 4.2 Filtros dinâmicos [MVP]
- **Padrão ao abrir: ciclo atual.**
- Filtros combináveis: Ciclo (incluindo "Todos"), período de datas (com atalhos: Hoje, Ontem, Esta semana, Semana passada,
  Este mês), **Sem data** (só as sem data) e, com um período de datas, a caixa **"+ sem data"** (ex.: "sem data e hoje"), Projeto (múltipla seleção, incluindo "Geral"), Tipo (múltipla seleção), Registrado (Todos / Sim / Não), busca de texto livre (Descrição e Observações).
- Aplicação instantânea (sem botão "Filtrar"), com pequeno atraso na busca de texto para não travar.
- **Barra enxuta** (tarefa 41, estilo Linear/Notion): busca + filtros **fixados na barra** + botão **"Filtros (n)"**
  (`Ctrl+Shift+F`) com o painel dos demais. Cada filtro tem um alfinete 📌 no painel para fixar/desafixar; também em
  Configurações → Filtros. Padrão: só o **Período** na barra. A escolha vale para Atividades e Relatórios.
- Filtros ativos **que estão no painel** viram **chips** removíveis (os fixados já estão à vista; o padrão não vira
  chip) + "Limpar filtros" (volta para o ciclo atual). Sem filtros além do padrão, a linha de chips some.
- [V2] Salvar filtros favoritos (ex.: "Não registradas do ciclo").

### 4.3 Criar / editar / excluir [MVP]
- Formulário em **painel lateral** (não janela modal) para não perder o contexto da lista.
- Ao criar: Data = hoje, Ciclo = atual, Tipo = último usado (e Projeto = último usado, se o tipo exigir), foco no campo Descrição.
- O campo Projeto fica **habilitado e obrigatório só quando o tipo exige projeto**; nos outros tipos aparece desabilitado como "Geral".
  Trocar para um tipo sem projeto limpa o campo.
- Autocompletar da Descrição com base no histórico; escolher uma descrição já usada sugere o projeto e o tipo da última vez.
- Validação inline (campos obrigatórios, tempo válido).
- Exclusão com **"Desfazer"** em uma notificação discreta (snackbar) por alguns segundos, em vez de caixa de confirmação.

### 4.4 Nova atividade a partir de outra ("Repetir hoje") [MVP]
- Disponível no menu de contexto, na barra de ações e pelo atalho `Ctrl+D`.
- Copia: Projeto, Tipo, Descrição e Observações. Se houver subtarefas, pergunta se vão junto (desmarcadas); vale também
  para Ctrl+arrastar no quadro e "Repetir hoje e iniciar".
- Define: **Data = hoje**, Ciclo = atual, Registrado = não, **Tempo = zerado** (sempre).
- Abre o painel de edição já preenchido, com foco no tempo, para o usuário só ajustar e salvar.
- Com várias linhas selecionadas, repete todas de uma vez (útil para rotinas: daily, reuniões fixas etc.).

### 4.5 Resumo para a daily [MVP]
- Botão de destaque na barra superior + atalho `Ctrl+Shift+D`.
- Considera o **dia útil anterior** (na segunda-feira, pega a sexta). Dias úteis configuráveis.
  Permite trocar a data de referência no próprio diálogo.
- Agrupa pela chave de agrupamento (§7, regra 7), somando o tempo.
- Seção opcional **"Hoje"** com o que já foi lançado/está com cronômetro ativo no dia corrente.
- Pré-visualização editável + botão **"Copiar"** (texto pronto para colar no Teams/Slack).
- Exemplo de saída:
  ```
  Ontem (sex, 09/10):
  • FSL-123 – Ajuste na tela de login (02:30)
  • EGW-45 – Code review do módulo de relatórios (01:00)
  • Planejar treinamento (00:45)
  Hoje:
  • Continuar FSL-123
  ```
- [V2] Modelo do resumo configurável (com/sem tempos, marcadores, Markdown).

### 4.6 Totalizadores e relatórios [MVP básico / V2 completo]
Tela **"Relatórios"** (aba própria), respeitando os mesmos filtros da listagem (padrão: ciclo atual):
- **Por Atividade** [MVP]: agrupa pela chave de agrupamento (§7, regra 7) e mostra quantidade de lançamentos,
  tempo total (HH:MM:SS e minutos), primeiro e último dia trabalhado e tempo não registrado.
  Ex.: `FSL-123 – Ajuste login` (01:00) + `FSL-123 – Testes` (02:30) → uma linha `FSL-123 · 2 lançamentos · 03:30:00 · 210 min`.
  `Planejar treinamento` em 3 dias diferentes → uma linha `Planejar treinamento · 3 lançamentos`.
- **Por Projeto** [MVP]: tempo total e percentual do ciclo por projeto, com uma linha "Geral" para as atividades sem projeto.
- **Por Tipo** [MVP]: tempo total e percentual do ciclo (com gráfico de barras/rosca simples).
- **Por Dia** [V2]: horas por dia no período.
- **Por Ciclo** [V2]: comparação entre ciclos.
- Clicar em uma linha do relatório abre a listagem já filtrada por aquele item (drill-down).
- Copiar tabela e exportar para CSV/Excel.
- Atalho rápido na listagem: clique direito em uma atividade → "Ver total desta atividade".

### 4.7 Controle de registro [MVP]
- Marcar/desmarcar "Registrado" direto na grade ou em lote (seleção múltipla → "Marcar como registradas").
- Marcar como registrada também conclui a atividade (regra 9 do §7).
- Indicador sempre visível: **"X h pendentes de registro"** no ciclo atual; clicar aplica o filtro "Não registradas".

### 4.7.1 Registro em planilhas do Google Sheets [V2, opcional]
- Desligado por padrão. Ligado, a listagem ganha a coluna **Planilha** com um botão por atividade que adiciona uma
  linha na planilha configurada para o **tipo** da atividade (o projeto não influencia).
- Independente do checkbox Registrado: marcar à mão não envia; o envio bem-sucedido marca Registrado (e, com isso,
  Concluída) se a opção
  "Marcar a atividade como registrada quando o envio der certo" estiver ligada (padrão).
- Sempre na **próxima linha vazia**: abaixo da última célula com conteúdo visível na coluna de referência, com trava no
  script contra dois envios na mesma linha. A coluna de referência precisa sair preenchida em todo envio; em planilhas
  de respostas de formulário, é a do carimbo de data/hora, preenchida com `{Agora}` (`"tipo": "datahora"`).
- Atividade sem data não é enviada (pede para escolher o dia antes: a coluna de referência costuma ser a {Data}).
- Uma atividade por vez; já enviada → pergunta antes de reenviar; cronômetro ligado nela → pausa e soma antes;
  tempo zerado → confirma. Falha não marca nada e mostra o motivo.
- Conexão: script genérico do app (botão "Copiar script", já com o token) publicado como App da Web
  ("Executar como: Eu", "Qualquer pessoa"). A URL é validada só no formato; "Testar envio" é opcional.

### 4.8 Cronômetro [V2] — sugestão
- Botão ▶ em cada atividade (e na atividade em edição) para medir o tempo em tempo real; soma ao `DuracaoSegundos`.
- Apenas um cronômetro ativo por vez (iniciar outro pausa o atual).
- Cronômetro visível na barra superior e no ícone da bandeja. O horário de início fica gravado no banco.
- **Encerrar o app pausa o cronômetro** e soma o tempo (tarefa 42): "Sair" da bandeja, X sem "Fechar para a bandeja",
  desligar/sair do Windows. Fechar para a bandeja **não** pausa. Exceção: tempo suspeito sem hora limite fica gravado
  para decidir na próxima abertura. Se o app cair, o cronômetro gravado é restaurado ao abrir.
- **Hora limite** (tarefa 42, Configurações → Cronômetro; desligada por padrão, 18:00): o cronômetro que **atravessa**
  a hora limite é pausado somando só **até ela**. Com "Perguntar antes de pausar" (padrão), pergunta "Pausar" ou
  "Continuar contando" (uma vez por cronômetro); sem, pausa sozinho e avisa. Cronômetro iniciado depois da hora limite
  só é lembrado na do dia seguinte. Vale todos os dias. Regras em `Helpers/HoraLimite.cs`; `VigiaCronometroService`
  verifica a cada 15 s, ao abrir o app e ao encerrar.
- Aviso se ficar ativo por tempo muito longo (ex.: esqueceu ligado de um dia para o outro).
- Ao pausar um tempo suspeito (10 h ou mais, ou que passou da meia-noite), o app pergunta: **Somar** ou **Descartar**.
- Cronometrar uma atividade de outro dia oferece **"Repetir hoje e iniciar"** (cópia para hoje) ou iniciar na própria.
  Cronometrar uma atividade **sem data** coloca a data de hoje nela (com aviso).

### 4.9 Outras melhorias de usabilidade
- **Atalhos de teclado** [MVP] (exibidos nos tooltips):

  | Atalho | Ação |
  |---|---|
  | `Ctrl+N` | Nova atividade |
  | `Ctrl+D` | Repetir atividade selecionada hoje |
  | `Enter` / `F2` | Editar selecionada |
  | `Ctrl+S` | Salvar formulário |
  | `Esc` | Fechar painel / cancelar |
  | `Del` | Excluir (com desfazer) |
  | `Ctrl+F` | Focar a busca |
  | `Ctrl+R` | Alternar "Registrado" das selecionadas |
  | `Ctrl+Shift+D` | Resumo da daily |
  | `Ctrl+Z` | Desfazer última exclusão |
  | `Ctrl+Shift+S` | Salvar e criar outra |
  | `Ctrl+T` | Iniciar/pausar o cronômetro da selecionada |
  | `Ctrl+Enter` | Concluir a selecionada (pausa e soma o cronômetro, se estiver nela) |
  | `Alt+↑` / `Alt+↓` | Mover a atividade para cima/baixo dentro do dia (ordem manual) |
  | `Alt+S` | Abrir a lista de status da atividade selecionada |
  | `Espaço` | Mostrar/ocultar subtarefas e anotações da selecionada |
  | `Ctrl+L` | Alternar entre lista e quadro Kanban |
  | `Ctrl+Shift+F` | Abrir o painel de filtros |
  | Setas / `Alt+←` `Alt+→` (quadro) | Andar entre os cartões / levar o cartão para a coluna ao lado |
  | `F1` | Lista de atalhos |

  `Ctrl+N`, `Ctrl+Shift+D` e `F1` funcionam em qualquer tela; `Ctrl+D`, `Ctrl+R`, `Ctrl+T`, `Ctrl+Enter`, `Alt+↑/↓`, `Alt+S`, `Del`, `Enter`/`F2` valem com o foco na grade.

- **Tema claro/escuro** [MVP], seguindo o tema do Windows por padrão.
- **Importar da planilha atual** (CSV/Excel) [V2], para não perder o histórico.
- **Backup** [V2]: cópia automática diária do banco, mantendo os últimos N arquivos; exportar/importar manualmente.
- **Ícone na bandeja** [V2] ✅: menu rápido (abrir, nova atividade, daily, pausar/retomar cronômetro, sair), dica com o cronômetro e opção "Fechar para a bandeja" nas Configurações.
- **Instância única** ✅ (tarefa 43): abrir o app de novo só traz a janela aberta para frente (mutex
  `Local\GerenciadorAtividades-<AppId>` + sinal; `Helpers/InstanciaUnica.cs`). O instalador usa o mesmo nome em `AppMutex`.
- **Atalho global** [Futuro]: abrir "nova atividade rápida" de qualquer lugar do Windows.
- **Integração** [Futuro]: lançar o tempo direto no Jira/Azure DevOps e marcar "Registrado" automaticamente.

---

## 5. Interface (UI/UX)

### 5.1 Estrutura da janela
```
┌──────────────────────────────────────────────────────────────────────────┐
│  ☰  Gerenciador de Atividades     [ Sprint 42 ▾ ]   ⏱ 00:12:34  [Daily]  │
├────────┬─────────────────────────────────────────────────────┬───────────┤
│ 📋 Ativ│ 🔍 Buscar... [Semana][Projeto▾][Tipo▾][Registrado▾]│  Painel   │
│ 📊 Rel.│ chips: Ciclo: Sprint 42 ✕   Não registradas ✕       │  lateral  │
│ 📁 Proj│ ───────────────────────────────────────────────── │  de       │
│ 🏷 Tipos│ ▾ Seg, 12/10 ·························· 07:45:00   │  edição   │
│ 🔁 Cicl│  FSL ■Impl  FSL-123 – Ajuste login 02:30:00 150 ☑  │           │
│        │ Geral ■Reun Daily                  00:15:00  15 ☐  │           │
│ ⚙ Conf.│ ───────────────────────────────────────────────── │           │
│        │ 23 atividades · 38:20:00 · 05:10:00 pendentes      │           │
└────────┴─────────────────────────────────────────────────────┴───────────┘
```
- Menu lateral (NavigationView) com: Atividades, Relatórios, Projetos, Tipos, Ciclos, Configurações.
- Barra superior com seletor rápido de ciclo (com "Iniciar novo ciclo"), cronômetro ativo e botão de destaque "Daily".

### 5.2 Diretrizes visuais
- Estilo **Fluent / Windows 11**: cantos arredondados, espaçamento generoso, tipografia Segoe UI Variable, ícones Segoe Fluent Icons.
- Cores usadas com parcimônia: cor de destaque para ações principais; cores dos tipos apenas como etiquetas.
- Linhas da grade confortáveis (≈ 40px), sem bordas pesadas; destaque suave ao passar o mouse.
- Notificações não bloqueantes (snackbar/InfoBar) em vez de MessageBox sempre que possível.
- Todas as ações acessíveis pelo teclado; ordem de tabulação lógica nos formulários.
- Formatos brasileiros: datas `dd/MM/yyyy`, dia da semana abreviado em português, cultura `pt-BR`.

---

## 6. Arquitetura e stack técnica

### 6.1 Plataforma
- **WPF – .NET 8** (`net8.0-windows`, projeto no formato SDK, `Nullable` e `ImplicitUsings` habilitados).
  Migrado do .NET Framework 4.7.2 em 12/10/2026; o csproj antigo ficou em `Gerenciador de Atividades.csproj.net472.bak` (pode ser apagado).
- Requer Visual Studio 2022 (17.8+) com a carga de trabalho ".NET desktop".
- Publicação: executável único self-contained. Passo a passo completo (linha de comando, Visual Studio e instalador Inno Setup) em [`PUBLICACAO.md`](PUBLICACAO.md).

### 6.2 Padrão: MVVM
- **CommunityToolkit.Mvvm** — `ObservableObject`, `[ObservableProperty]`, `[RelayCommand]` (source generators).
- Code-behind das Views somente para lógica puramente visual.
- **Microsoft.Extensions.Hosting** (Generic Host) no `App.xaml.cs`: injeção de dependência, configuração e logging.

### 6.3 Persistência
- **SQLite** local (arquivo único, sem instalação), acesso com **Dapper** (leve e simples).
  Driver: `Microsoft.Data.Sqlite`.
- Banco em `%LOCALAPPDATA%\GerenciadorAtividades\atividades.db`; backups em `...\Backups\`.
- Migrações simples versionadas (tabela `VersaoSchema` + scripts SQL numerados executados na inicialização).

### 6.4 Interface
- **WPF-UI** (lepoco/wpfui) — visual Windows 11 / Fluent: NavigationView, Snackbar, InfoBar, efeito Mica, tema claro/escuro.
- Gráficos (relatórios): barras desenhadas no próprio XAML (sem biblioteca de gráficos). Avaliar LiveCharts2 só se surgir necessidade de gráficos mais complexos (tarefa 28).
- Exportação Excel [V2]: **ClosedXML**.

### 6.5 Estrutura de pastas
```
Gerenciador de Atividades/
├── Models/            # Entidades: Atividade, TipoAtividade, Projeto, Ciclo, Configuracao
├── ViewModels/        # Um ViewModel por tela/painel
├── Views/             # XAML: MainWindow, Pages, painéis e diálogos
├── Services/          # Regras de negócio: ResumoDailyService, CicloService, RelatorioService, CronometroService
├── Data/              # Conexão, repositórios, migrações SQL
├── Helpers/           # Conversores (TimeSpan↔texto), parser de tempo, extensões
├── Resources/         # Estilos, temas, ícones
├── Tarefas/           # Mini tarefas de implementação e progresso
└── CLAUDE.md          # Este documento

../Gerenciador de Atividades.Testes/   # Projeto de testes (xUnit)
../Gerenciador de Atividades.slnx      # Solution
../publicar.ps1 / publicar.cmd         # Publicação: testes + .exe self-contained + zip + instalador
../Instalador/GerenciadorAtividades.iss # Script do instalador (Inno Setup 6)
```

### 6.6 Convenções de código
- Domínio em **português** (classes, propriedades, métodos de negócio): `Atividade`, `DuracaoSegundos`, `GerarResumoDaily()`.
- Aproveitar recursos do C# moderno: `record` para DTOs de relatório, `DateOnly` para datas sem hora, tipos anuláveis habilitados.
- Sufixos técnicos em inglês quando forem padrão do ecossistema: `ViewModel`, `Service`, `Repository`, `Converter`.
- Regras de negócio (cálculo de tempo, dia útil anterior, ciclo atual, agrupamentos) ficam em **Services testáveis**, nunca na View.
- Datas: usar `TimeProvider` (nativo do .NET 8) para permitir testes do resumo da daily.
- Projeto de testes (MSTest ou xUnit) para Services e parser de tempo.

---

## 7. Regras de negócio consolidadas

1. O tempo é armazenado somente em segundos; HH:MM:SS e minutos são sempre derivados (minutos arredondados ao mais próximo).
2. O ciclo de uma atividade é escolhido (padrão: o atual) e não depende da data; mudar a data não muda o ciclo.
3. Existe sempre exatamente um ciclo atual; ciclos com atividades vinculadas não podem ser excluídos.
4. Atividade de tipo que exige projeto não pode ser salva sem projeto; atividade de tipo que não exige é salva sem projeto ("Geral").
   Tipos e projetos com atividades vinculadas não são excluídos, apenas desativados. Sigla de projeto é opcional, mas única quando preenchida.
5. "Repetir hoje" sempre nasce com tempo zerado e como não registrada.
6. O resumo da daily usa o dia útil anterior à data de referência; se não houver atividades nele, informa e oferece buscar o último dia com lançamentos.
7. **Chave de agrupamento** dos totalizadores e da daily, calculada a partir da Descrição:
   - Se a descrição **começa com um código de card** (padrão `SIGLA-NÚMERO`, ex.: `FSL-123`, `EGW-45`), a chave é o código.
     Assim `FSL-123 – Ajuste login` e `FSL-123 – Testes` somam juntos.
   - Caso contrário, a chave é a **descrição inteira** (`Planejar treinamento`), combinada com o projeto quando houver.
   - Comparação sempre ignorando maiúsculas/minúsculas, acentos e espaços extras.
   - O padrão do código fica nas Configurações (expressão regular), para adaptar a outros formatos de card.
8. Marcar como registrado grava `DataRegistro`; desmarcar limpa.
9. Marcar como registrada uma atividade que ainda não estava registrada a deixa **Concluída** (por qualquer caminho:
   grade, Ctrl+R, menu, painel ou envio para a planilha); se o cronômetro estiver nela, pausa e soma o tempo antes.
   Desmarcar o registro não muda o status. Atividades registradas antes desta regra ficaram como estavam.

---

## 8. Roadmap sugerido

> O detalhamento em mini tarefas, com o progresso de cada uma, está em [`Tarefas/README.md`](Tarefas/README.md).
> Implementar uma tarefa por vez, seguindo o fluxo descrito lá.

| Fase | Entregas |
|---|---|
| **0 – Base** | Pacotes, estrutura de pastas, DI, SQLite + migrações, tema e janela principal com navegação. |
| **1 – MVP** | Cadastro de Projetos, Tipos e Ciclos · Listagem com filtros e totalizador · Criar/editar/excluir com desfazer · Repetir hoje · Resumo da daily · Relatório por Atividade, por Projeto e por Tipo · Atalhos · Tema claro/escuro. |
| **2 – Produtividade** | Cronômetro · Importação da planilha · Exportação CSV/Excel · Backup automático · Bandeja · Filtros favoritos · Relatórios por dia/ciclo · Modelo do resumo configurável. |
| **3 – Extras** | Atalho global · Integrações externas. |

---

## 9. Critérios de aceite do MVP (resumo)

- Abrir o app mostra somente as atividades do ciclo atual, agrupadas por dia, com o total no rodapé.
- Criar uma atividade só pelo teclado em menos de 10 segundos (`Ctrl+N` → digitar → `Ctrl+S`).
- `Ctrl+D` em uma atividade de ontem cria a cópia com a data de hoje e tempo zerado.
- Editar minutos atualiza HH:MM:SS e vice-versa, imediatamente; `4h 32m` resulta em 272 minutos.
- Resumo da daily numa segunda-feira mostra as atividades de sexta, agrupadas pela chave de agrupamento, prontas para copiar.
- Duas atividades começando com `FSL-123` aparecem somadas em uma única linha no relatório por atividade.

---

## 10. Decisões

### Tomadas
- [x] **Plataforma:** .NET 8 (migrado do .NET Framework 4.7.2).
- [x] **Sem campo Identificador separado:** nem toda atividade tem card (ex.: "Planejar treinamento"). O agrupamento usa o código no início da descrição, quando houver (§7, regra 7).
- [x] **Nome do campo:** "Ciclo" (fixo).
- [x] **Repetir hoje:** sempre zera o tempo.
- [x] **Minutos:** inteiros, calculados e arredondados no próprio campo (4h 32m → 272 min).
- [x] **Biblioteca de UI:** WPF-UI.
- [x] **Ciclo sem datas:** a atividade pertence ao ciclo em que foi vinculada; o ciclo atual é marcado manualmente.
- [x] **Sem meta diária de horas** por enquanto.
- [x] **Projeto:** obrigatório só em tipos marcados com "Exige projeto" (padrão: Implementação); nos demais fica vazio e aparece como "Geral".
  Cadastro com sigla do Jira opcional. Padrões: EG, FSL, EGW, SGI.
- [x] **"Geral" não é um projeto cadastrado:** é só o rótulo exibido para atividades sem projeto (evita um projeto falso nos cadastros e combos).
- [x] **Tipos padrão:** Melhorias, Impedimentos, Implementação, Reuniões, Outros.

### Em aberto
- Nenhuma no momento.
