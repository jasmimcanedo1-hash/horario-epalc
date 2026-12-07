using HorarioEPALC.Data;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace HorarioEPALC.Servicos
{
    /// <summary>
    /// Atualiza uma base de dados SQLite já existente (criada antes do login e do gerador) sem perder dados.
    /// Numa base de dados nova, o EnsureCreated já cria tudo e este atualizador não faz nada.
    /// </summary>
    public static class AtualizadorBaseDados
    {
        public const string SqlUtilizadores = @"
CREATE TABLE IF NOT EXISTS ""Utilizadores"" (
    ""Id"" INTEGER NOT NULL CONSTRAINT ""PK_Utilizadores"" PRIMARY KEY AUTOINCREMENT,
    ""Email"" TEXT NOT NULL,
    ""PasswordHash"" TEXT NOT NULL,
    ""Perfil"" TEXT NOT NULL,
    ""ProfessorId"" INTEGER NULL,
    CONSTRAINT ""FK_Utilizadores_Professores_ProfessorId"" FOREIGN KEY (""ProfessorId"") REFERENCES ""Professores"" (""Id"")
);";

        public const string SqlIndiceUtilizadores = @"CREATE INDEX IF NOT EXISTS ""IX_Utilizadores_ProfessorId"" ON ""Utilizadores"" (""ProfessorId"");";

        public const string SqlInteresses = @"
CREATE TABLE IF NOT EXISTS ""Interesses"" (
    ""Id"" INTEGER NOT NULL CONSTRAINT ""PK_Interesses"" PRIMARY KEY AUTOINCREMENT,
    ""ProfessorId"" INTEGER NOT NULL,
    ""DisciplinaId"" INTEGER NOT NULL,
    CONSTRAINT ""FK_Interesses_Disciplinas_DisciplinaId"" FOREIGN KEY (""DisciplinaId"") REFERENCES ""Disciplinas"" (""Id"") ON DELETE CASCADE,
    CONSTRAINT ""FK_Interesses_Professores_ProfessorId"" FOREIGN KEY (""ProfessorId"") REFERENCES ""Professores"" (""Id"") ON DELETE CASCADE
);";

        public const string SqlIndicesInteresses = @"
CREATE INDEX IF NOT EXISTS ""IX_Interesses_DisciplinaId"" ON ""Interesses"" (""DisciplinaId"");
CREATE INDEX IF NOT EXISTS ""IX_Interesses_ProfessorId"" ON ""Interesses"" (""ProfessorId"");";

        public const string SqlModulos = @"
CREATE TABLE IF NOT EXISTS ""Modulos"" (
    ""Id"" INTEGER NOT NULL CONSTRAINT ""PK_Modulos"" PRIMARY KEY AUTOINCREMENT,
    ""Codigo"" TEXT NOT NULL,
    ""Nome"" TEXT NOT NULL,
    ""Horas"" INTEGER NOT NULL,
    ""Obrigatorio"" INTEGER NOT NULL,
    ""CursoId"" INTEGER NOT NULL,
    CONSTRAINT ""FK_Modulos_Cursos_CursoId"" FOREIGN KEY (""CursoId"") REFERENCES ""Cursos"" (""Id"") ON DELETE CASCADE
);";

        public const string SqlIndiceModulos = @"CREATE INDEX IF NOT EXISTS ""IX_Modulos_CursoId"" ON ""Modulos"" (""CursoId"");";

        // A tabela Disciplinas antiga tinha ProfessorId obrigatório; o SQLite não altera isso, por isso reconstrói-se a tabela.
        public const string SqlReconstruirDisciplinas = @"
CREATE TABLE ""Disciplinas_novo"" (
    ""Id"" INTEGER NOT NULL CONSTRAINT ""PK_Disciplinas"" PRIMARY KEY AUTOINCREMENT,
    ""Nome"" TEXT NOT NULL,
    ""AulasSemanais"" INTEGER NOT NULL,
    ""ProfessorId"" INTEGER NULL,
    ""EmBlocos"" INTEGER NOT NULL DEFAULT 0,
    ""TurmaId"" INTEGER NOT NULL,
    CONSTRAINT ""FK_Disciplinas_Professores_ProfessorId"" FOREIGN KEY (""ProfessorId"") REFERENCES ""Professores"" (""Id""),
    CONSTRAINT ""FK_Disciplinas_Turmas_TurmaId"" FOREIGN KEY (""TurmaId"") REFERENCES ""Turmas"" (""Id"") ON DELETE CASCADE
);
INSERT INTO ""Disciplinas_novo"" (""Id"", ""Nome"", ""AulasSemanais"", ""ProfessorId"", ""EmBlocos"", ""TurmaId"")
    SELECT ""Id"", ""Nome"", ""AulasSemanais"", ""ProfessorId"", 0, ""TurmaId"" FROM ""Disciplinas"";
DROP TABLE ""Disciplinas"";
ALTER TABLE ""Disciplinas_novo"" RENAME TO ""Disciplinas"";
CREATE INDEX ""IX_Disciplinas_ProfessorId"" ON ""Disciplinas"" (""ProfessorId"");
CREATE INDEX ""IX_Disciplinas_TurmaId"" ON ""Disciplinas"" (""TurmaId"");";

        public const string SqlAcrescentarEmBlocos = @"ALTER TABLE ""Disciplinas"" ADD COLUMN ""EmBlocos"" INTEGER NOT NULL DEFAULT 0;";

        public static void Executar(AppDbContext db)
        {
            var texto = db.Database.GetConnectionString();
            if (string.IsNullOrWhiteSpace(texto))
            {
                return;
            }

            using var ligacao = new SqliteConnection(texto);
            ligacao.Open();

            try
            {
                // Desligar as chaves estrangeiras enquanto se reconstrói a tabela (tem de ser fora de transação).
                Executar(ligacao, "PRAGMA foreign_keys = OFF;", null);

                using (var transacao = ligacao.BeginTransaction())
                {
                    Executar(ligacao, SqlUtilizadores, transacao);
                    Executar(ligacao, SqlIndiceUtilizadores, transacao);
                    Executar(ligacao, SqlInteresses, transacao);
                    Executar(ligacao, SqlIndicesInteresses, transacao);
                    Executar(ligacao, SqlModulos, transacao);
                    Executar(ligacao, SqlIndiceModulos, transacao);

                    if (ColunaObrigatoria(ligacao, transacao, "Disciplinas", "ProfessorId"))
                    {
                        Executar(ligacao, SqlReconstruirDisciplinas, transacao);
                    }
                    else if (!ExisteColuna(ligacao, transacao, "Disciplinas", "EmBlocos"))
                    {
                        Executar(ligacao, SqlAcrescentarEmBlocos, transacao);
                    }

                    transacao.Commit();
                }
            }
            finally
            {
                Executar(ligacao, "PRAGMA foreign_keys = ON;", null);
            }
        }

        private static void Executar(SqliteConnection ligacao, string sql, SqliteTransaction? transacao)
        {
            using var comando = ligacao.CreateCommand();
            comando.Transaction = transacao;
            comando.CommandText = sql;
            comando.ExecuteNonQuery();
        }

        private static bool ExisteColuna(SqliteConnection ligacao, SqliteTransaction transacao, string tabela, string coluna)
        {
            return LerColuna(ligacao, transacao, tabela, coluna, out _);
        }

        private static bool ColunaObrigatoria(SqliteConnection ligacao, SqliteTransaction transacao, string tabela, string coluna)
        {
            return LerColuna(ligacao, transacao, tabela, coluna, out var obrigatoria) && obrigatoria;
        }

        private static bool LerColuna(SqliteConnection ligacao, SqliteTransaction transacao, string tabela, string coluna, out bool obrigatoria)
        {
            obrigatoria = false;

            using var comando = ligacao.CreateCommand();
            comando.Transaction = transacao;
            comando.CommandText = "PRAGMA table_info('" + tabela + "');";

            using var leitor = comando.ExecuteReader();
            while (leitor.Read())
            {
                if (string.Equals(leitor["name"].ToString(), coluna, StringComparison.OrdinalIgnoreCase))
                {
                    obrigatoria = Convert.ToInt32(leitor["notnull"]) == 1;
                    return true;
                }
            }

            return false;
        }
    }
}
