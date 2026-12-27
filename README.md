# eLearning

ASP.NET Core MVC on .NET 10 with Identity, EF Core and PostgreSQL. See [DESIGN.md](DESIGN.md) for the shared visual language and artwork sources.

## Get started

Install Docker with Compose. In a new checkout, generate a random database password and keep it outside version control. Preserve the password when restarting an existing data volume.

```sh
export DB_PASSWORD="$(openssl rand -hex 32)"
docker compose up --build -d
docker compose logs web
```

Open http://localhost:3000 after the migrations complete. The web container uses a non-root account. The data and Data Protection keys live in separate named volumes. PostgreSQL has no host port. To add three introductory courses to an empty catalog, run the following once.

```sh
docker compose exec web dotnet eLearning.dll --seed-courses
```

For native development install the .NET 10 SDK and PostgreSQL. Set `ConnectionStrings__DefaultConnection` to a PostgreSQL connection string. Development also accepts `appsettings.Local.json` at the repository root. Run these commands from that root.

```sh
dotnet restore
dotnet build
dotnet run --project eLearning -- --migrate
dotnet run --project eLearning
```

## Access and content

Registration grants student access. Sign up, open Profile and verify your numeric account ID. The first admin is assigned through a server-side command. Replace ACCOUNT_ID with that verified number, then sign in again. There are no default passwords.

```sh
docker compose exec web dotnet eLearning.dll --grant-admin ACCOUNT_ID
```

- **Admin** manages categories, suspends or restores member accounts and grants or removes teaching access. Verify identity before granting access since passwords alone do not prove ownership of an email address. Access changes invalidate existing sessions.
- **Teaching** lets teachers and admins create drafts. Add a category first. A course needs a chapter and each chapter needs a lesson before submission. Lesson text is plain text. Use direct HTTPS media files for video and HTTPS links for resources. Quizzes have up to 30 single-choice questions with two to four options each.
- **Moderation** lets admins inspect lessons and answer keys, publish or return submissions, and archive or restore courses. Drafts and returned courses are editable by their owner. Published curricula are frozen to protect existing progress. Archive a course and create a new edition for revisions. Existing learners retain archived courses.
- **Courses** is a public, searchable library. **My learning** resumes the first incomplete activity. Video time is saved on pause or page exit. All lessons require manual completion. Quizzes accept retries until passed. A passing attempt counts once. Finishing all lessons and quizzes issues an owner-only printable certificate. Graduates can post or update their review. The stand-alone mini lessons on the home page are separate from tracked courses.

## Architecture

Controllers handle route authorization, validation, and MVC responses. Razor views consume typed models under ViewModels. The database mapping and constraints are in data/ApplicationDbContext.cs. Curriculum loads ordered activities, tracks progress and issues certificates. Assessment builds quizzes and validates every submitted option against its question on the server. CourseWriteAttribute holds a transaction-scoped PostgreSQL advisory lock for writes to a single course, including concurrent completion requests. No new database migrations are required beyond the existing two.

## Integration tests

Use a disposable environment only. The Playwright suite registers accounts, promotes an admin via the container CLI, submits courses and exercises access control. It expects Chromium, Node.js, Docker and Playwright. The test Compose file uses an isolated database in memory. Wait for the web endpoint before testing.

```sh
export TEST_DB_PASSWORD="$(openssl rand -hex 32)"
docker compose -f tests/compose.yaml up -d --build
curl --retry-all-errors --retry 30 --retry-delay 2 -fsS http://127.0.0.1:5281/Courses -o /dev/null
npm install --no-save --package-lock=false playwright
CHROMIUM=/usr/bin/chromium node tests/platform.cjs
docker compose -f tests/compose.yaml down
```

## Deployment

The Compose configuration is a single-host starting point. For an internet-facing deployment, configure HTTPS, a trusted proxy if needed, a restricted database user, private secrets, encrypted storage for keys and backups, and a durable host. Check provider callbacks externally. Do not expose the database or run the test stack publicly.

- Configure Google with `Authentication__Google__ClientId` and `Authentication__Google__ClientSecret`. Register the site's HTTPS origin plus `/signin-google` with Google.
- Password reset requires `PublicUrl` set to the HTTPS origin and `Smtp__Host`, `Smtp__From`, `Smtp__Port`, `Smtp__Username` and `Smtp__Password`. The client uses STARTTLS. External integrations stay unavailable until configured.
- Run a backup before upgrades. Store backups outside the host and schedule recurring backups with the host provider. Test recovery using a new empty database. The following example assumes the Compose defaults.

```sh
umask 077
docker compose exec -T db pg_dump -U postgres -Fc elearning > "elearning-$(date +%Y%m%d-%H%M%S).dump"
docker compose exec -T db createdb -U postgres restore_check
docker compose exec -T db pg_restore --exit-on-error -U postgres -d restore_check < BACKUP_FILE
```
