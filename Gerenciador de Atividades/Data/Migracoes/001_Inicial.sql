-- =============================================================================
-- 001 - Esquema inicial e dados padrão
-- Convenções: datas TEXT 'yyyy-MM-dd'; data/hora TEXT 'yyyy-MM-dd HH:mm:ss';
--             booleanos INTEGER 0/1; tempo em segundos (INTEGER).
-- =============================================================================

CREATE TABLE TipoAtividade (
    Id            INTEGER PRIMARY KEY AUTOINCREMENT,
    Nome          TEXT    NOT NULL COLLATE NOCASE,
    Cor           TEXT    NOT NULL DEFAULT '#6B7280',
    ExigeProjeto  INTEGER NOT NULL DEFAULT 0 CHECK (ExigeProjeto IN (0, 1)),
    Ativo         INTEGER NOT NULL DEFAULT 1 CHECK (Ativo IN (0, 1)),
    Ordem         INTEGER NOT NULL DEFAULT 0,
    CriadoEm      TEXT    NOT NULL,
    AlteradoEm    TEXT    NOT NULL
);
CREATE UNIQUE INDEX UX_TipoAtividade_Nome ON TipoAtividade (Nome);

CREATE TABLE Projeto (
    Id            INTEGER PRIMARY KEY AUTOINCREMENT,
    Nome          TEXT    NOT NULL COLLATE NOCASE,
    Sigla         TEXT    NULL     COLLATE NOCASE,
    Cor           TEXT    NOT NULL DEFAULT '#2563EB',
    Ativo         INTEGER NOT NULL DEFAULT 1 CHECK (Ativo IN (0, 1)),
    CriadoEm      TEXT    NOT NULL,
    AlteradoEm    TEXT    NOT NULL
);
CREATE UNIQUE INDEX UX_Projeto_Nome  ON Projeto (Nome);
-- Sigla é opcional, mas única quando preenchida.
CREATE UNIQUE INDEX UX_Projeto_Sigla ON Projeto (Sigla) WHERE Sigla IS NOT NULL;

CREATE TABLE Ciclo (
    Id            INTEGER PRIMARY KEY AUTOINCREMENT,
    Nome          TEXT    NOT NULL COLLATE NOCASE,
    Atual         INTEGER NOT NULL DEFAULT 0 CHECK (Atual IN (0, 1)),
    CriadoEm      TEXT    NOT NULL
);
CREATE UNIQUE INDEX UX_Ciclo_Nome  ON Ciclo (Nome);
-- No máximo um ciclo atual.
CREATE UNIQUE INDEX UX_Ciclo_Atual ON Ciclo (Atual) WHERE Atual = 1;

CREATE TABLE Atividade (
    Id               INTEGER PRIMARY KEY AUTOINCREMENT,
    Data             TEXT    NOT NULL,
    TipoId           INTEGER NOT NULL REFERENCES TipoAtividade (Id),
    ProjetoId        INTEGER NULL     REFERENCES Projeto (Id),
    Descricao        TEXT    NOT NULL,
    DuracaoSegundos  INTEGER NOT NULL DEFAULT 0 CHECK (DuracaoSegundos >= 0),
    CicloId          INTEGER NOT NULL REFERENCES Ciclo (Id),
    Registrado       INTEGER NOT NULL DEFAULT 0 CHECK (Registrado IN (0, 1)),
    DataRegistro     TEXT    NULL,
    Observacoes      TEXT    NULL,
    CriadoEm         TEXT    NOT NULL,
    AlteradoEm       TEXT    NOT NULL
);
CREATE INDEX IX_Atividade_CicloId   ON Atividade (CicloId);
CREATE INDEX IX_Atividade_Data      ON Atividade (Data);
CREATE INDEX IX_Atividade_TipoId    ON Atividade (TipoId);
CREATE INDEX IX_Atividade_ProjetoId ON Atividade (ProjetoId);

CREATE TABLE Configuracao (
    Chave  TEXT PRIMARY KEY,
    Valor  TEXT NOT NULL
);

-- ----------------------------------------------------------------------------
-- Dados padrão
-- ----------------------------------------------------------------------------
INSERT INTO TipoAtividade (Nome, Cor, ExigeProjeto, Ativo, Ordem, CriadoEm, AlteradoEm) VALUES
    ('Melhorias',     '#0EA5E9', 0, 1, 1, datetime('now', 'localtime'), datetime('now', 'localtime')),
    ('Impedimentos',  '#EF4444', 0, 1, 2, datetime('now', 'localtime'), datetime('now', 'localtime')),
    ('Implementação', '#8B5CF6', 1, 1, 3, datetime('now', 'localtime'), datetime('now', 'localtime')),
    ('Reuniões',      '#F59E0B', 0, 1, 4, datetime('now', 'localtime'), datetime('now', 'localtime')),
    ('Outros',        '#6B7280', 0, 1, 5, datetime('now', 'localtime'), datetime('now', 'localtime'));

INSERT INTO Projeto (Nome, Sigla, Cor, Ativo, CriadoEm, AlteradoEm) VALUES
    ('Eagle Gestão',     'EG',  '#2563EB', 1, datetime('now', 'localtime'), datetime('now', 'localtime')),
    ('FalconSL',         'FSL', '#059669', 1, datetime('now', 'localtime'), datetime('now', 'localtime')),
    ('Eagle Gestão WEB', 'EGW', '#0891B2', 1, datetime('now', 'localtime'), datetime('now', 'localtime')),
    ('Supper Gestor IA', 'SGI', '#DB2777', 1, datetime('now', 'localtime'), datetime('now', 'localtime'));

INSERT INTO Configuracao (Chave, Valor) VALUES
    ('Tema',              'Sistema'),
    ('DiasUteis',         '1,2,3,4,5'),
    ('PadraoCodigoCard',  '^([A-Za-z]+)-(\d+)');
