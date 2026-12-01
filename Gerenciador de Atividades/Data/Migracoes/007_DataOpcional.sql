-- =============================================================================
-- 007 - Data opcional (issue #10): atividades "Sem data", planejadas para um dia escolhido depois.
-- O SQLite não altera uma coluna existente, então a tabela é recriada com Data NULL.
-- Cuidado: apagar a tabela antiga dispara o ON DELETE CASCADE do Cronometro, então o cronômetro em
-- andamento é guardado antes e devolvido depois. Os Ids são mantidos (EnvioPlanilha continua valendo).
-- =============================================================================

CREATE TEMP TABLE CronometroGuardado AS SELECT * FROM Cronometro;
-- Contador do AUTOINCREMENT: sem ele, Ids de atividades apagadas poderiam voltar e herdar o histórico de envios.
CREATE TEMP TABLE SequenciaGuardada AS SELECT seq FROM sqlite_sequence WHERE name = 'Atividade';

CREATE TABLE AtividadeNova (
    Id                     INTEGER PRIMARY KEY AUTOINCREMENT,
    Data                   TEXT    NULL,
    TipoId                 INTEGER NOT NULL REFERENCES TipoAtividade (Id),
    ProjetoId              INTEGER NULL     REFERENCES Projeto (Id),
    Descricao              TEXT    NOT NULL,
    DuracaoSegundos        INTEGER NOT NULL DEFAULT 0 CHECK (DuracaoSegundos >= 0),
    CicloId                INTEGER NOT NULL REFERENCES Ciclo (Id),
    Registrado             INTEGER NOT NULL DEFAULT 0 CHECK (Registrado IN (0, 1)),
    DataRegistro           TEXT    NULL,
    Observacoes            TEXT    NULL,
    CriadoEm               TEXT    NOT NULL,
    AlteradoEm             TEXT    NOT NULL,
    TempoPrevistoSegundos  INTEGER NULL CHECK (TempoPrevistoSegundos IS NULL OR TempoPrevistoSegundos >= 0),
    Status                 INTEGER NOT NULL DEFAULT 2 CHECK (Status IN (0, 1, 2)),
    Ordem                  INTEGER NOT NULL DEFAULT 0,
    Subtarefas             TEXT    NULL
);

INSERT INTO AtividadeNova (Id, Data, TipoId, ProjetoId, Descricao, DuracaoSegundos, CicloId, Registrado, DataRegistro,
                           Observacoes, CriadoEm, AlteradoEm, TempoPrevistoSegundos, Status, Ordem, Subtarefas)
SELECT Id, Data, TipoId, ProjetoId, Descricao, DuracaoSegundos, CicloId, Registrado, DataRegistro,
       Observacoes, CriadoEm, AlteradoEm, TempoPrevistoSegundos, Status, Ordem, Subtarefas
  FROM Atividade;

DROP TABLE Atividade;
ALTER TABLE AtividadeNova RENAME TO Atividade;

INSERT INTO Cronometro SELECT * FROM CronometroGuardado;
DROP TABLE CronometroGuardado;

UPDATE sqlite_sequence SET seq = MAX(seq, IFNULL((SELECT seq FROM SequenciaGuardada), 0)) WHERE name = 'Atividade';
INSERT INTO sqlite_sequence (name, seq)
SELECT 'Atividade', seq FROM SequenciaGuardada
 WHERE NOT EXISTS (SELECT 1 FROM sqlite_sequence WHERE name = 'Atividade');
DROP TABLE SequenciaGuardada;

CREATE INDEX IX_Atividade_CicloId    ON Atividade (CicloId);
CREATE INDEX IX_Atividade_Data       ON Atividade (Data);
CREATE INDEX IX_Atividade_TipoId     ON Atividade (TipoId);
CREATE INDEX IX_Atividade_ProjetoId  ON Atividade (ProjetoId);
CREATE INDEX IX_Atividade_Data_Ordem ON Atividade (Data, Ordem);
