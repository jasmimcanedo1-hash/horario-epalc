
using HorarioEPALC.Data;
using HorarioEPALC.Models;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllersWithViews();

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlite(builder.Configuration.GetConnectionString("DefaultConnection")));

var app = builder.Build();

// Criar a base de dados e inserir os cursos
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

    // Corrigir a tabela Aulas, removendo a antiga coluna SalaId
using (var ligacao = db.Database.GetDbConnection())
{
    ligacao.Open();

    bool temSalaId = false;

    using (var comando = ligacao.CreateCommand())
    {
        comando.CommandText = "PRAGMA table_info('Aulas');";

        using (var leitor = comando.ExecuteReader())
        {
            while (leitor.Read())
            {
                if (leitor["name"].ToString() == "SalaId")
                {
                    temSalaId = true;
                    break;
                }
            }
        }
    }

    if (temSalaId)
    {
        using (var comando = ligacao.CreateCommand())
        {
            comando.CommandText = "ALTER TABLE Aulas DROP COLUMN SalaId;";
            comando.ExecuteNonQuery();
        }

        Console.WriteLine("Coluna SalaId removida com sucesso!");
    }

    ligacao.Close();
}

db.Database.EnsureCreated();
    db.Database.EnsureCreated();

    if (!db.Cursos.Any())
    {
        db.Cursos.AddRange(
            new Curso { Nome = "Programador/a de Informática" },
            new Curso { Nome = "Técnico/a de Informática de Gestão" },
            new Curso { Nome = "Técnico de Sistemas Eólicos e Fotovoltaicos" },
            new Curso { Nome = "Técnico de Gestão de Ambiente" },
            new Curso { Nome = "Técnico/a de Termalismo" },
            new Curso { Nome = "Cabeleireiro/a" }
        );

        db.SaveChanges();
    }
}

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

// HTTPS temporariamente desativado
// app.UseHttpsRedirection();

app.UseStaticFiles();
app.UseRouting();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();
