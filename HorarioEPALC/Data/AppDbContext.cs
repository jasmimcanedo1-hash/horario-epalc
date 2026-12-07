using HorarioEPALC.Models;
using Microsoft.EntityFrameworkCore;

namespace HorarioEPALC.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options)
        : base(options)
    {
    }

    public DbSet<Professor> Professores => Set<Professor>();
    public DbSet<Turma> Turmas => Set<Turma>();
    public DbSet<Disciplina> Disciplinas => Set<Disciplina>();
    public DbSet<Disponibilidade> Disponibilidades => Set<Disponibilidade>();
    public DbSet<Aula> Aulas => Set<Aula>();
    public DbSet<Curso> Cursos => Set<Curso>();
    public DbSet<Utilizador> Utilizadores => Set<Utilizador>();
    public DbSet<InteresseDisciplina> Interesses => Set<InteresseDisciplina>();
    public DbSet<Modulo> Modulos => Set<Modulo>();
}