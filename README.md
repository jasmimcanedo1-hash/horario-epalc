# horario-epalc


Aplicação ASP.NET Core MVC (.NET 10, SQLite + Entity Framework Core) para gestão de horários.

## Executar
```
cd HorarioEPALC
dotnet run
```
Abre em http://localhost:5103. A base de dados SQLite (`horario_epalc.db`) é criada e preenchida com os cursos automaticamente no primeiro arranque; cada pessoa tem a sua base de dados local (não vai para o Git).

## Trabalho a dois
```
git pull      # antes de começar a trabalhar
git add -A && git commit -m "descrição"
git push
```


## Versão com login, formulário dos professores e gerador de horários

**Perfis**
- **Alunos**: sem conta. Veem só os horários (`/Horarios`).
- **Professores**: entram em `/Conta/Entrar`; veem os horários e o **Formulário** (escolher disciplinas + disponibilidade semanal).
- **Direção**: vê tudo; carrega o plano dos cursos, cria contas, **gera os horários** e gere turmas/disciplinas/professores.

**Primeiros passos**
1. `dotnet run` (ou F5 no Visual Studio). Na primeira execução é criada a conta da direção e a palavra-passe aparece **uma vez** na consola. Para escolher a sua: `Admin__Email` e `Admin__Password` (variáveis de ambiente) ou `Admin:Email` / `Admin:Password` no `appsettings`.
2. Direção → *Turmas* → **Carregar plano dos cursos** (cria 15 turmas e as disciplinas; as marcadas "(est.)" são estimativas a confirmar com a escola).
3. Direção → *Professores* (criar fichas) → *Contas* (criar conta de cada professor; a palavra-passe é mostrada uma vez).
4. Professores preenchem o *Formulário* para a semana.
5. Direção → **Gerar horários** → os alunos veem em `/Horarios`.

Bases de dados existentes são atualizadas automaticamente (sem perder dados).

**Publicar online (domínio próprio, Google, app)**
- Hospedar com HTTPS (o proxy deve enviar `X-Forwarded-Proto`). Guardar o ficheiro `horario_epalc.db` num disco persistente.
- Ligar o domínio, abrir o **Google Search Console**, verificar o domínio e pedir a indexação; acrescentar a linha `Sitemap:` ao `wwwroot/robots.txt`.
- **App instalável (PWA)**: já incluída (`manifest.webmanifest` + `service-worker.js`). Em HTTPS, o telemóvel oferece "Instalar app / Adicionar ao ecrã principal".
