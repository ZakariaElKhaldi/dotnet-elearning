# dotnet-elearning

ASP.NET Core MVC learning platform targeting .NET 10 with PostgreSQL and EF Core.

## Current functionality

The landing page and account views support registration, sign-in, sign-out,
optional Google authentication, and password recovery by SMTP. Two migrations
define accounts, roles, courses, chapters, lessons, enrollment, progress,
quizzes, reviews, and certificates. Course workflows and dashboards remain
to be implemented.

## Development

Install the .NET 10 SDK and PostgreSQL. Run commands from the solution root.
The SDK resolver also checks the ignored local SDK directory in global.json.
If using that local installation, first run the following in Bash.

```bash
export DOTNET_ROOT="$PWD/.local-sdk/usr/share/dotnet"
export PATH="$DOTNET_ROOT:$PATH"
```

Set `ConnectionStrings__DefaultConnection` to your PostgreSQL connection string.
For development you can instead create an ignored `appsettings.Local.json`
beside the solution with the following structure.

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Host=localhost;Database=elearning;Username=YOUR_USER;Password=YOUR_PASSWORD"
  }
}
```

```bash
dotnet restore
dotnet build
dotnet run --project eLearning -- --migrate
dotnet run --project eLearning
```

The migration command applies pending schema changes to the configured database.
Use the URL printed by the server. Configure Google with
`Authentication__Google__ClientId` and `Authentication__Google__ClientSecret`.
Password recovery requires the SMTP host, port, sender, username and password
under `Smtp__Host`, `Smtp__Port`, `Smtp__From`, `Smtp__Username` and `Smtp__Password`.
