
using HorarioEPALC.Data;
using HorarioEPALC.Models;
using HorarioEPALC.Servicos;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllersWithViews();

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlite(builder.Configuration.GetConnectionString("DefaultConnection")));

// Login por cookie: alunos não precisam de conta; professores e direção entram com email e palavra-passe
builder.Services
    .AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(opcoes =>
    {
        opcoes.LoginPath = "/Conta/Entrar";
        opcoes.AccessDeniedPath = "/Conta/SemPermissao";
        opcoes.Cookie.Name = "horario_epalc";
        opcoes.Cookie.HttpOnly = true;
        opcoes.Cookie.SameSite = SameSiteMode.Lax;
        opcoes.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
        opcoes.ExpireTimeSpan = TimeSpan.FromHours(8);
        opcoes.SlidingExpiration = true;
    });
builder.Services.AddAuthorization();

// Atrás de um proxy (hospedagem com HTTPS) o pedido original vem nos cabeçalhos X-Forwarded-*
builder.Services.Configure<ForwardedHeadersOptions>(opcoes =>
{
    opcoes.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
    opcoes.KnownNetworks.Clear();
    opcoes.KnownProxies.Clear();
});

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

    // Acrescenta as tabelas/colunas novas (contas, interesses dos professores, blocos) sem perder dados existentes
    AtualizadorBaseDados.Executar(db);

    // Primeira conta da direção (se ainda não existir nenhuma)
    if (!db.Utilizadores.Any(u => u.Perfil == Utilizador.PerfilDirecao))
    {
        var emailAdmin = (builder.Configuration["Admin:Email"] ?? "direcao@epalc.local").Trim().ToLowerInvariant();
        var passwordAdmin = builder.Configuration["Admin:Password"];
        var gerada = string.IsNullOrWhiteSpace(passwordAdmin);
        if (gerada)
        {
            passwordAdmin = Seguranca.GerarPassword(12);
        }

        var admin = new Utilizador { Email = emailAdmin, Perfil = Utilizador.PerfilDirecao };
        admin.PasswordHash = Seguranca.CriarHash(admin, passwordAdmin!);
        db.Utilizadores.Add(admin);
        db.SaveChanges();

        Console.WriteLine("=================================================");
        Console.WriteLine("Conta da direção criada: " + emailAdmin);
        if (gerada)
        {
            Console.WriteLine("Palavra-passe (aparece só desta vez): " + passwordAdmin);
        }
        Console.WriteLine("=================================================");
    }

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

app.UseForwardedHeaders();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

// HTTPS temporariamente desativado
// app.UseHttpsRedirection();

app.UseStaticFiles();
app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();
