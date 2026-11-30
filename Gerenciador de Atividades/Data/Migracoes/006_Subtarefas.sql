-- Tarefa 44: subtarefas (passo a passo) opcionais por atividade, gravadas como JSON: [{"Texto":"...","Concluida":false}].
-- Ficam na própria linha da atividade: desfazer exclusão e cópias levam junto sem tabela extra.
ALTER TABLE Atividade ADD COLUMN Subtarefas TEXT NULL;
