# 37 – Registrar atividade em planilhas do Google Sheets (uma por tipo)

**Fase:** 2 – Backlog do uso · **Status:** 🔎 Aguardando verificação · **Depende de:** 20, 35, 36 · **Referência:** CLAUDE.md §3.5, §4.1, §4.4
**Origem:** ideia do usuário em 15/10/2026.

## Objetivo
Cada linha da listagem ganha um **botão "Registrar na planilha"**. Ao clicar, o app **adiciona uma linha** na planilha
do Google Sheets **configurada para o tipo da atividade** (tipos diferentes podem ir para planilhas diferentes), com
colunas e conteúdo **personalizáveis** (campos da atividade e/ou textos fixos). Se o envio der certo, a atividade pode ser marcada como **Registrada**.

## O que já está definido (pedido do usuário)
- **Botão por atividade** na listagem, separado do checkbox **Registrado**: o checkbox continua funcionando sozinho
  (marcar à mão não envia nada), e o envio bem-sucedido **pode marcar** o Registrado.
- **Botão habilitado só com as configurações preenchidas e válidas.** O formato do link/ID é validado ao salvar, mas
  **sem testar a conexão** (no máximo um botão opcional "Testar envio" para o usuário usar quando quiser).
- **Mapeamento das colunas configurável** (JSON ou parecido) nas Configurações: quais colunas existem, em que ordem e o
  que vai em cada uma, usando **campos da atividade** e/ou **valores fixos** definidos na própria configuração.

## Decisões (usuário, 15/10/2026)
- **Planilha da empresa (Google Workspace)** → a funcionalidade é **opcional**: chave "Ativar registro na planilha"
  nas Configurações, **desligada por padrão**. Desligada, o botão nem aparece na grade (a coluna some).
- **Uma configuração de planilha por tipo de atividade** (correção do usuário, 15/10/2026): atividades de tipos
  diferentes são registradas em planilhas diferentes. **O projeto não influencia** o destino (confirmado). Ver
  "Planilhas por tipo" abaixo.
- **Uma atividade por vez** (sem envio em lote, por enquanto).
- **Reenvio:** pergunta se quer enviar de novo.
- **Sempre inserir na próxima linha vazia.** É requisito: se não der para garantir isso, a funcionalidade não faz
  sentido. **Dá para garantir** nas três opções de conexão:
  - "próxima linha vazia" = a linha logo abaixo da **última célula preenchida numa coluna de referência**
    (configurável, padrão a coluna do primeiro item do mapeamento, ex.: `A`). Isso funciona mesmo se a planilha tiver
    fórmulas ou formatação já puxadas para baixo em outras colunas (o que enganaria um "última linha usada" genérico);
  - Apps Script: lê a coluna de referência, acha a última linha com valor e grava em `linha + 1`, tudo dentro de um
    `LockService` (dois envios ao mesmo tempo não caem na mesma linha);
  - API (opções B/C): `values.get` da coluna de referência → última linha com valor → `values.update` em `linha + 1`.
    Antes de gravar, confere que a linha de destino continua vazia (se alguém escreveu nela no meio-tempo, recalcula).
  - O app mostra na notificação **qual linha** foi preenchida ("Registrada na linha 154").
- **Método de conexão: Google Apps Script (opção A)**, confirmado pelo diagnóstico em 15/10/2026 (a conta da
  empresa oferece "Qualquer pessoa" no App da Web). Detalhes na seção "Conexão" abaixo. O envio fica atrás de
  `IPlanilhaService`, para dar para trocar de método no futuro sem mexer em mapeamento, configurações e botão.

### Diagnóstico usado para escolher o método (resultado: opção A)
1. **Teste da opção A (Apps Script):** na planilha → Extensões → Apps Script → Implantar → Nova implantação → tipo
   "App da Web". No campo **"Quem pode acessar"**, existe a opção **"Qualquer pessoa"**?
   - Sim → **opção A** (a mais simples). O app manda um token secreto junto, então ter o link não basta para escrever.
   - Só aparece "Qualquer pessoa em <empresa>" / "Somente eu" → o app desktop não consegue chamar sem login; A fica fora.
2. **Teste da opção B (conta de serviço):** tente **compartilhar a planilha com um e-mail pessoal** (@gmail.com).
   - O Google deixa → compartilhar com a conta de serviço (também é externa) deve funcionar → **opção B**.
   - Bloqueia ("não é possível compartilhar fora da organização") → B fica fora.
3. Nenhuma das duas → **opção C (login com a conta da empresa)**. Se o usuário puder criar um projeto no Google Cloud
   **dentro da organização** (tipo de app "Interno"), não tem a renovação a cada 7 dias nem verificação do Google. Se o
   administrador bloquear apps de terceiros no Workspace, nenhuma opção funciona sem pedir liberação à TI.

## Como funciona o envio
1. Clique no botão da linha (ícone de planilha, ao lado do ▶ do cronômetro ou perto do Registrado; tooltip "Registrar
   na planilha"). O botão vira um "carregando" e não pode ser clicado de novo durante o envio.
2. O app monta a linha a partir do mapeamento e envia (em segundo plano, a tela não trava).
3. **Sucesso:** notificação "Registrada na planilha (linha 154)", o app grava data/hora do envio e, se a opção estiver
   ligada, marca **Registrado**.
4. **Falha** (sem internet, sem permissão, aba inexistente…): notificação de erro com o motivo em português, e nada
   é marcado.

Proteções sugeridas:
- **Reenvio:** se a atividade já foi enviada, o ícone fica diferente (✓) e clicar pergunta "Já enviada em 15/10 às
  14:32. Enviar de novo?", para não duplicar linhas na planilha.
- **Cronômetro ligado nessa atividade:** pergunta "Pausar o cronômetro e registrar?" (senão iria o tempo errado).
- **Tempo zerado:** pede confirmação antes de enviar.

## Mapeamento das colunas
Editor de texto nas Configurações, com validação ao vivo, botão "Restaurar exemplo" e uma **prévia** da linha gerada a
partir da atividade selecionada (ou de um exemplo):

```json
{
  "aba": "Lançamentos",
  "colunaReferencia": "A",
  "fixos": {
    "Responsavel": "Caique",
    "Area": "Desenvolvimento"
  },
  "colunas": [
    { "valor": "{Data:dd/MM/yyyy}" },
    { "valor": "{Responsavel}" },
    { "valor": "{ProjetoSigla}" },
    { "valor": "{CodigoCard} – {DescricaoSemCodigo}" },
    { "valor": "{Minutos}", "tipo": "numero" },
    { "valor": "Sprint {Ciclo}" },
    { "valor": "" },
    { "valor": "{Observacoes}" }
  ]
}
```

- Cada item de `colunas` é uma coluna, **na ordem** (A, B, C…). `{ "valor": "" }` deixa uma coluna vazia.
  Opcional: `"coluna": "F"` para mandar para uma letra específica.
- `valor` é um **modelo**: texto fixo misturado com `{Campo}` (ex.: `"Sprint {Ciclo}"`). `{Campo:formato}` aceita o
  formato .NET para datas e números (`{Data:dd/MM/yyyy}`).
- `fixos`: valores definidos pelo usuário, usados como `{NomeDoFixo}`. Texto solto direto no `valor` também funciona.
- `tipo`: `texto` (padrão), `numero` ou `data`, para a planilha tratar como número/data e não como texto.
- Campo desconhecido no modelo = erro de validação na hora de salvar (com o nome do campo).

Campos da atividade disponíveis (lista mostrada como ajuda ao lado do editor):

| Campo | Exemplo |
|---|---|
| `Data` | 15/10/2026 (aceita formato) |
| `DiaSemana` | qui |
| `Tipo` | Implementação |
| `Projeto` / `ProjetoSigla` | FalconSL / FSL (vazio ou "Geral" quando não houver) |
| `Descricao` | FSL-123 – Ajuste login |
| `CodigoCard` / `DescricaoSemCodigo` | FSL-123 / Ajuste login |
| `Tempo` | 04:32:00 |
| `Minutos` | 272 |
| `Horas` | 4,53 (decimal) |
| `TempoPrevisto` | 02:00:00 (vazio se não houver) |
| `Ciclo` | Sprint 43 |
| `Status` | Concluída |
| `Observacoes` | … |

## Planilhas por tipo
Em vez de uma planilha só, o app guarda uma lista de **destinos de registro**, e cada **tipo de atividade** aponta para
um destino (ou nenhum):

| Destino | Planilha / aba | Tipos |
|---|---|---|
| Lançamento de horas | "Horas 2026" / Lançamentos | Implementação, Melhorias, Impedimentos |
| Controle de reuniões | "Reuniões" / Out-2026 | Reuniões |
| _(nenhum)_ | — | Outros → botão desabilitado com a dica "O tipo Outros não tem planilha de registro" |

- Cada destino tem a configuração completa e independente: **URL do App da Web** e **token** daquela planilha, aba,
  coluna de referência e **mapeamento JSON próprio** (colunas diferentes por planilha).
- **Vários tipos podem usar o mesmo destino** (não precisa repetir a configuração), mas **cada tipo usa no máximo um**.
- Onde se configura: na tela Configurações, seção "Registro em planilhas", com a lista de destinos (adicionar /
  editar / duplicar / excluir) e, em cada destino, **marcar quais tipos vão para ele**. O cadastro de Tipos mostra,
  só para consulta, o destino de cada tipo. (Alternativa: escolher o destino num combo dentro do próprio cadastro de
  Tipos; dá no mesmo, só muda o lugar.)
- Excluir um destino desliga o registro dos tipos ligados a ele (com confirmação). Desativar um tipo não apaga o vínculo.
- O botão da linha usa o **tipo atual** da atividade: se o tipo mudar, o destino muda junto. O histórico de envios
  guarda para qual destino cada envio foi.

## Configurações (nova seção "Registro em planilhas")
- ☐ **"Ativar registro em planilhas"** (padrão: desligado; liga/desliga tudo). Os campos abaixo só aparecem com a chave ligada.
- ☑ "Marcar como registrada quando o envio der certo" (padrão: ligado; vale para todos os destinos).
- **Lista de destinos**; cada um com:
  - nome (ex.: "Lançamento de horas");
  - **URL do App da Web** da planilha (validação só do formato) e nome da **aba**;
  - **coluna de referência** para achar a próxima linha vazia (padrão: a primeira coluna do mapeamento);
  - **token** gerado pelo app, guardado **criptografado** com DPAPI (`ProtectedData`), nunca em texto puro no banco;
    botões "Copiar script" (já com o token) e "Gerar novo token";
  - mapeamento das colunas (editor acima) + prévia com uma atividade de um dos tipos marcados;
  - tipos de atividade atendidos (checkboxes; tipo já usado por outro destino aparece desabilitado com o nome dele);
  - (opcional) botão "Testar envio", que só roda quando o usuário clicar.
- Validação ao salvar cada destino: formato do link/ID, credencial presente, JSON válido, campos existentes.
  Destino incompleto ou inválido → o botão das atividades dos seus tipos fica desabilitado, com tooltip explicando.

## Conexão: Google Apps Script (opção A) — escolhida
O usuário conferiu em 15/10/2026 que a conta da empresa permite publicar um App da Web com acesso "Qualquer pessoa".

### Como funciona
- Em **cada planilha de destino**, o usuário cola o script abaixo (Extensões → Apps Script) e publica:
  Implantar → Nova implantação → **App da Web**, "Executar como: **Eu**", "Quem pode acessar: **Qualquer pessoa**".
  O Google gera a URL do App da Web, que vai no destino dentro do app.
- O script é **genérico**: o app faz todo o trabalho de montar as células (mapeamento, formatos, letras das colunas) e
  manda pronto; o script só confere o token, acha a próxima linha vazia e grava. Mudar colunas ou o mapeamento não
  exige mexer no script nem publicar de novo.
- **Token secreto por destino:** o app gera um token aleatório (32+ caracteres) para cada destino, guarda com DPAPI e
  o botão **"Copiar script"** copia o script **já com o token dentro**. Quem tiver só a URL não consegue gravar.
  Botão "Gerar novo token" (aí é preciso colar o script de novo).
- Formatos de URL aceitos na validação (sem testar a conexão):
  `https://script.google.com/macros/s/<ID>/exec` e, em contas Workspace,
  `https://script.google.com/a/macros/<dominio>/s/<ID>/exec`.
- **Testar envio** (opcional, só quando o usuário clicar): manda `teste: true`; o script confere token e aba e responde
  qual seria a próxima linha, **sem gravar nada** ("Conexão OK: a próxima linha livre da aba Lançamentos é a 154").
- Envio: `POST` JSON para a URL. O Google responde com um redirecionamento (302) para `script.googleusercontent.com`
  com o resultado; o `HttpClient` segue o redirecionamento normalmente (lá vira GET, é o esperado). Timeout de 30s.
- Erros traduzidos: `token_invalido` → "O token não confere. Copie o script de novo para a planilha.";
  `aba_nao_encontrada` → "A aba 'X' não existe na planilha."; resposta HTML/401/403 → "A planilha não aceitou o envio:
  confira se o App da Web está publicado com acesso 'Qualquer pessoa'."; sem rede/timeout → "Sem conexão com o Google.".
- Se o script for alterado, publicar em **Gerenciar implantações → editar → Nova versão** mantém a mesma URL.

### Contrato (app → script)
```json
{
  "token": "…",
  "aba": "Lançamentos",
  "colunaReferencia": "A",
  "teste": false,
  "celulas": [
    { "coluna": "A", "valor": "2026-10-15", "tipo": "data" },
    { "coluna": "B", "valor": "Caique", "tipo": "texto" },
    { "coluna": "D", "valor": "FSL-123 – Ajuste login", "tipo": "texto" },
    { "coluna": "E", "valor": 272, "tipo": "numero" }
  ]
}
```
Resposta: `{ "ok": true, "linha": 154 }` ou `{ "ok": false, "erro": "aba_nao_encontrada", "detalhe": "…" }`.
Colunas que o mapeamento deixa vazias simplesmente não vão em `celulas`, então o que já existe nelas (fórmulas,
validações) não é sobrescrito.

### Script (rascunho de referência; a versão final fica num recurso embutido do app)
```javascript
// Gerenciador de Atividades – recebe os registros e grava na próxima linha vazia.
// Cole em Extensões → Apps Script e publique como App da Web (Executar como: Eu · Acesso: Qualquer pessoa).
const TOKEN = '{{TOKEN}}';

function doPost(e) {
  try {
    const dados = JSON.parse(e.postData.contents);
    if (dados.token !== TOKEN) return resposta({ ok: false, erro: 'token_invalido' });

    const aba = SpreadsheetApp.getActiveSpreadsheet().getSheetByName(dados.aba);
    if (!aba) return resposta({ ok: false, erro: 'aba_nao_encontrada', detalhe: dados.aba });

    const trava = LockService.getScriptLock();
    trava.waitLock(15000); // dois envios ao mesmo tempo não caem na mesma linha
    try {
      const linha = proximaLinhaVazia(aba, dados.colunaReferencia || 'A');
      if (dados.teste) return resposta({ ok: true, linha: linha, teste: true });

      if (linha > aba.getMaxRows()) aba.insertRowsAfter(aba.getMaxRows(), linha - aba.getMaxRows());
      (dados.celulas || []).forEach(function (c) {
        aba.getRange(c.coluna + linha).setValue(converter(c));
      });
      SpreadsheetApp.flush();
      return resposta({ ok: true, linha: linha });
    } finally {
      trava.releaseLock();
    }
  } catch (erro) {
    return resposta({ ok: false, erro: 'falha', detalhe: String(erro) });
  }
}

// Linha logo abaixo da última célula com conteúdo VISÍVEL na coluna de referência
// (fórmulas que mostram vazio contam como vazias).
function proximaLinhaVazia(aba, coluna) {
  const ultima = aba.getLastRow();
  if (ultima === 0) return 1;
  const valores = aba.getRange(coluna + '1:' + coluna + ultima).getDisplayValues();
  for (var i = valores.length - 1; i >= 0; i--) {
    if (String(valores[i][0]).trim() !== '') return i + 2;
  }
  return 1;
}

function converter(c) {
  if (c.tipo === 'numero') return Number(c.valor);
  if (c.tipo === 'data') return new Date(c.valor + 'T00:00:00');
  var texto = String(c.valor == null ? '' : c.valor);
  // Texto começando com = + - @ viraria fórmula: o apóstrofo força texto (e não aparece na célula).
  return /^[=+\-@]/.test(texto) ? "'" + texto : texto;
}

function resposta(objeto) {
  return ContentService.createTextOutput(JSON.stringify(objeto)).setMimeType(ContentService.MimeType.JSON);
}
```

## Opções de conexão consideradas (histórico)
1. **Como o app se conecta à planilha:**
   - **A) Google Apps Script (Web App)** ⭐ mais simples: o usuário cola um script pronto (fornecido no app/README)
     na própria planilha (Extensões → Apps Script) e publica como "App da Web". O app só faz um POST para a URL gerada,
     com um **token secreto** combinado. Sem projeto no Google Cloud e sem biblioteca do Google no app.
     ⚠️ Em conta corporativa (Google Workspace), o administrador pode bloquear a publicação como app da web.
   - **B) Conta de serviço (Google Cloud):** cria um projeto no Google Cloud, ativa a API do Sheets, gera a chave JSON
     de uma "conta de serviço" e compartilha a planilha com o e-mail dela. No app: link da planilha + arquivo da chave.
     Usa a biblioteca oficial `Google.Apis.Sheets.v4`. Mais "oficial", mas a configuração inicial é mais trabalhosa e
     empresas às vezes bloqueiam compartilhar com contas externas.
   - **C) Login com a conta Google (OAuth):** abre o navegador para o usuário entrar. Também precisa de projeto no
     Google Cloud e, com o app "em teste", o Google pede login de novo a cada 7 dias. Não recomendado.

## Escopo
- [x] Migração: tabela `DestinoPlanilha` (`Id`, `Nome`, endereço, aba, coluna de referência, `MapeamentoJson`,
      `CredencialProtegida`, `CriadoEm`/`AlteradoEm`); coluna `TipoAtividade.DestinoPlanilhaId` (nula = sem registro);
      tabela `EnvioPlanilha` (`AtividadeId`, `DestinoPlanilhaId`, `EnviadoEm`, `Linha`), para o ícone de "já enviada"
      e o aviso de reenvio. Excluir a atividade não apaga a linha da planilha (avisar no tooltip).
- [x] Repositório/serviço de destinos (CRUD, vínculo tipo → destino, regra de no máximo um destino por tipo).
- [x] `Services/MapeamentoPlanilhaService`: interpretar/validar o JSON, resolver `{Campo}`/`{Campo:formato}`/fixos e
      montar a linha (testável sem internet).
- [x] `Services/PlanilhaAppsScriptService` (`IPlanilhaService`): POST do contrato acima com `HttpClient`, timeout,
      `CancellationToken`, leitura da resposta e erros traduzidos; modo teste.
- [x] Script do Apps Script como recurso embutido, com `{{TOKEN}}` substituído ao copiar; geração do token.
- [x] Configurações: seção "Registro em planilhas" (chave geral, opção de marcar registrada, lista de destinos com
      editor, validação, prévia, tipos atendidos e teste opcional) e credencial com DPAPI.
- [ ] Cadastro de Tipos mostra o destino de cada tipo (não feito; ver notas).
- [x] Listagem: botão por linha (estados: sem destino para o tipo / destino inválido / pronto / enviando / já enviada,
      cada um com tooltip próprio) e item no menu de contexto.
      Com a funcionalidade desligada, a coluna do botão some (mesmo cuidado das colunas Ciclo/Tempo previsto).
- [x] Próxima linha vazia pela coluna de referência, com proteção contra dois envios caírem na mesma linha.
- [x] Fluxo: pausar cronômetro, confirmar tempo zerado e reenvio, marcar Registrado no sucesso, notificar falha.
- [x] Passo a passo de configuração (colar o script, publicar, colar a URL no app, testar) num texto de ajuda na
      própria seção e no README.
- [x] Testes: mapeamento (campos, formatos, fixos, texto misto, coluna vazia/letra específica, campo inválido,
      atividade sem projeto/código), validação da configuração, escolha do destino pelo tipo (tipo sem destino, dois
      tipos no mesmo destino, tipo alterado), regra de habilitar o botão, fluxo com um `IPlanilhaService` falso
      (sucesso marca registrado e grava o destino; falha não marca; reenvio pergunta).

## Critérios de aceite
- [x] Com a funcionalidade desligada (padrão), nada muda na listagem.
- [x] Ligada mas sem configuração (ou inválida), o botão aparece desabilitado com a dica de onde configurar.
- [x] A linha é sempre gravada logo abaixo da última preenchida na coluna de referência, mesmo com fórmulas puxadas em outras colunas.
- [x] Com a configuração válida, clicar adiciona **uma** linha na planilha/aba **do destino do tipo da atividade**, com
      as colunas no formato do mapeamento daquele destino.
- [x] Atividades de tipos ligados a destinos diferentes vão para planilhas diferentes; tipo sem destino fica com o
      botão desabilitado e a dica explicando.
- [x] Envio OK marca Registrado (se a opção estiver ligada); falha não marca e mostra o motivo.
- [x] O checkbox Registrado continua funcionando sozinho, sem enviar nada.
- [x] A tela não trava durante o envio; não dá para disparar o mesmo envio duas vezes.
- [x] A credencial não fica legível no banco.

## Notas de implementação
- **Banco** (`005_RegistroPlanilha.sql`): `DestinoPlanilha` (aba e coluna de referência ficam dentro do JSON do
  mapeamento, para a configuração do destino ser um bloco só), `DestinoPlanilhaTipo` (PK no tipo = no máximo um destino
  por tipo; cascata ao excluir tipo/destino) e `EnvioPlanilha` (sem FK para a atividade, para o desfazer exclusão manter
  o histórico). Em vez de uma coluna em `TipoAtividade`, o vínculo ficou numa tabela própria: o cadastro de tipos não
  precisou mudar.
- **Serviços** (`Services/Planilha/`):
  - `MapeamentoPlanilha`: interpreta/valida o JSON (com comentários, vírgula sobrando e nomes sem diferenciar
    maiúsculas), resolve `{Campo}`, `{Campo:formato}` e fixos, letras de coluna sequenciais/explícitas, `numero`
    (vira número de verdade) e `data` (vai como `yyyy-MM-dd`). Modelo com um único marcador usa o valor "cru" (sem
    reinterpretar texto). Colunas com valor vazio não são enviadas (não sobrescrevem fórmulas da planilha).
    Campos extras além do cartão: `ProjetoRotulo` (sigla, nome ou "Geral") e `MinutosPrevistos`.
  - **A coluna de referência precisa ser uma das colunas do mapeamento e sair preenchida em todo envio**; se ficaria
    vazia (ex.: `{CodigoCard}` numa atividade sem código), o envio é bloqueado com explicação, porque o próximo registro
    cairia na mesma linha.
  - `TokenPlanilha` (gera 256 bits, DPAPI `CurrentUser` com entropia própria), `ScriptPlanilha` (script genérico com
    `{{TOKEN}}`), `PlanilhaAppsScriptService` (POST JSON, timeout 30s, erros traduzidos, validação da URL nos formatos
    `/macros/s/…/exec` e `/a/macros/<domínio>/s/…/exec`) e `RegistroPlanilhaService` (situação por tipo, envio, teste,
    marca Registrado conforme a opção, grava o envio).
  - Script: `getDisplayValues` na coluna de referência (fórmula que mostra vazio conta como vazia), `LockService`,
    insere linhas no fim da aba se precisar, texto começando com `= + - @` vai com apóstrofo (não vira fórmula), data
    convertida para `Date` no fuso da planilha.
- **Listagem**: coluna "Planilha" (some com a funcionalidade desligada; mesmo tratamento de Loaded das colunas
  Ciclo/Tempo previsto), botão ☁ / ✓ (já enviada, verde), "carregando" durante o envio, tooltip com o motivo quando
  desabilitado (`ShowOnDisabled`) e item "Registrar na planilha" no menu de contexto. Situação por tipo e últimos envios
  são lidos junto com a listagem, em segundo plano.
- **Configurações**: seção "Registro em planilhas" com chave geral, opção de marcar registrada, lista de planilhas
  (pronta / incompleta com o motivo) e editor na própria página: nome, URL, token (só o final aparece) com "Copiar
  script" e "Gerar novo token", tipos (tipo que está em outra planilha mostra "hoje em X" e passa para esta ao salvar),
  JSON com validação ao vivo, "Restaurar exemplo", lista de campos e **prévia** com a atividade mais recente dos tipos
  marcados (ou um exemplo), "Testar envio" (não grava).
- Token ilegível (banco vindo de outro computador/usuário): ao editar, um novo é gerado e o app avisa para colar o
  script de novo.
- **Não feito**: mostrar a planilha de cada tipo no cadastro de Tipos (a lista de planilhas já mostra os tipos de cada
  uma). Envio em lote ficou fora por decisão do usuário.
- **Planilha de formulário (15/10/2026):** a planilha real é a de respostas de um Google Forms (não pode ganhar
  colunas) e a única coluna confiável para achar a próxima linha é o "Carimbo de data/hora". Criado o campo `{Agora}`
  (data e hora do envio, sem milissegundos, pelo relógio do app) e o tipo `datahora` (vai como `yyyy-MM-ddTHH:mm:ss`; o
  script converte para data/hora no fuso da planilha). O exemplo padrão agora começa com
  `{ "valor": "{Agora}", "tipo": "datahora" }` na coluna A, que é a referência. `tipo: "data"` também aceita `{Agora}`
  (fica só a data) e `datahora` aceita `{Data}` (meia-noite).
- Escrever direto na planilha (e não enviar resposta pelo formulário) foi confirmado pelo usuário: os dados são lidos
  só da planilha e as respostas do Forms são descartadas. A alternativa de enviar como resposta do formulário
  (FormApp) ficou registrada mas não será feita.
- README (seção "Registro em planilhas") e CLAUDE.md (§3.6 e §4.7.1) atualizados.
- Testes: `MapeamentoPlanilhaTests`, `PlanilhaAppsScriptServiceTests` (URL, contrato, respostas, token, script),
  `DestinoPlanilhaRepositorioTests` e `RegistroPlanilhaServiceTests` (com planilha falsa: sucesso marca e grava,
  tipos diferentes → planilhas diferentes, falha não marca, opção desligada, sem destino, situações, validação,
  referência vazia, teste).
