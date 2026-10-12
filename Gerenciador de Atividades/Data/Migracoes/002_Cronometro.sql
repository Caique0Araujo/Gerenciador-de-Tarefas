-- =============================================================================
-- 002 - Cronômetro
-- Guarda o cronômetro em andamento (no máximo um). Se a atividade for excluída,
-- o cronômetro dela some junto (ON DELETE CASCADE).
-- =============================================================================

CREATE TABLE Cronometro (
    Id           INTEGER PRIMARY KEY CHECK (Id = 1),
    AtividadeId  INTEGER NOT NULL REFERENCES Atividade (Id) ON DELETE CASCADE,
    IniciadoEm   TEXT    NOT NULL
);
