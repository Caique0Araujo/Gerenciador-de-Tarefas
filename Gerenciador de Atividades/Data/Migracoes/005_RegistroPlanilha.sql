-- Tarefa 37: registro de atividades em planilhas do Google Sheets (via Apps Script), uma planilha por tipo.

-- Destino de registro: uma planilha (App da Web do Apps Script) com o seu mapeamento de colunas.
CREATE TABLE DestinoPlanilha (
    Id              INTEGER PRIMARY KEY AUTOINCREMENT,
    Nome            TEXT    NOT NULL COLLATE NOCASE,
    UrlWebApp       TEXT    NOT NULL DEFAULT '',
    -- Token secreto protegido com DPAPI (base64); nunca em texto puro.
    TokenProtegido  TEXT    NULL,
    -- JSON: aba, coluna de referência, fixos e colunas (ver Services/Planilha/MapeamentoPlanilha.cs).
    Mapeamento      TEXT    NOT NULL DEFAULT '',
    CriadoEm        TEXT    NOT NULL,
    AlteradoEm      TEXT    NOT NULL
);
CREATE UNIQUE INDEX UX_DestinoPlanilha_Nome ON DestinoPlanilha (Nome);

-- Tipo de atividade → destino (cada tipo vai para no máximo um destino; vários tipos podem dividir o mesmo).
CREATE TABLE DestinoPlanilhaTipo (
    TipoId     INTEGER PRIMARY KEY REFERENCES TipoAtividade (Id) ON DELETE CASCADE,
    DestinoId  INTEGER NOT NULL    REFERENCES DestinoPlanilha (Id) ON DELETE CASCADE
);
CREATE INDEX IX_DestinoPlanilhaTipo_DestinoId ON DestinoPlanilhaTipo (DestinoId);

-- Histórico de envios. Sem chave estrangeira para a atividade de propósito: desfazer uma exclusão
-- restaura a atividade com o mesmo Id e o histórico continua valendo.
CREATE TABLE EnvioPlanilha (
    Id           INTEGER PRIMARY KEY AUTOINCREMENT,
    AtividadeId  INTEGER NOT NULL,
    DestinoNome  TEXT    NOT NULL,
    Linha        INTEGER NULL,
    EnviadoEm    TEXT    NOT NULL
);
CREATE INDEX IX_EnvioPlanilha_AtividadeId ON EnvioPlanilha (AtividadeId);
