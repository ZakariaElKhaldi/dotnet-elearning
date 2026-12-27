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
- **Teaching** supports drafts, preview, reordering, duplication, formatting and quizzes. Set up a category before authoring. Each chapter needs a lesson. A quiz can have up to 30 questions with two to four options each. The editor saves form fields in tab storage and offers recovery after a reload. Submit to persist the draft on the server. Files need reattaching after a reload.
- **Media** accepts JPEG or PNG covers, PDF resources up to 4 MB and MP4 video up to 20 MB. Direct HTTPS links also work. Local files are stored in PostgreSQL and copies share immutable media. Access checks apply to downloads. Size and signature checks do not scan for malware. Plan storage quotas, orphan cleanup and scanning before opening uploads to untrusted authors.
- **Moderation** supports review feedback, publishing, archive and restore. Use New version on a published course for a replacement. Approval archives the previous version and preserves access and progress for existing learners. Duplicate course creates an independent draft. Neither operation copies students, grades or discussion history.
- **My learning** shows recent, saved and completed courses. The next activity follows the last unfinished visit or the first incomplete activity. Video time is saved every 15 seconds and on pause or exit. A completed lesson or passing quiz counts toward the weekly goal in UTC. Import the calendar download once to set a daily local reminder.
- **Certificates** require every lesson and quiz. Only the learner can view the private certificate and download its PDF. Anyone with its verification URL can see the learner's name, course and issue date. Reviews are public. Class posts are visible to enrolled learners and staff. The bell opens in-app updates.
- **Navigation** supports keyboard operation, a device theme preference, and session-scoped library filters. The standalone home page exercises reset on reopening.

## Architecture

Controllers handle route authorization, validation and MVC responses. Razor views consume typed models under ViewModels. Database mapping and constraints live in data/ApplicationDbContext.cs. StudentHome loads account activity. Curriculum orders activities and issues certificates. Assessment validates submitted options. CourseCopies clones content. CourseWriteAttribute holds a transaction-scoped PostgreSQL advisory lock during course writes. Deploy the LearningExperience and CourseFiles migrations with the application. GET /health checks database connectivity.

## Integration tests

Use a disposable environment only. On a clean Docker host, install Playwright and run `bash tests/run.sh` for the same suite as CI. The Playwright suite registers accounts, promotes an admin via the container CLI, submits courses and exercises access control. It expects Chromium, Node.js, Docker and Playwright. The test Compose file uses an isolated database in memory. Wait for the web endpoint before testing.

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
- Run `bash tools/backup.sh /private/backup-directory` from the repository root with Compose environment variables set before upgrades. The script verifies the archive table of contents. Store backups outside the host and schedule recurring backups with the host provider. Test recovery using a new empty database. The following example assumes the Compose defaults.

```sh
umask 077
docker compose exec -T db pg_dump -U postgres -Fc elearning > "elearning-$(date +%Y%m%d-%H%M%S).dump"
docker compose exec -T db createdb -U postgres restore_check
docker compose exec -T db pg_restore --exit-on-error -U postgres -d restore_check < BACKUP_FILE
```
