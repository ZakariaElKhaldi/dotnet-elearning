# Repository Guidelines

## Project Structure

The solution `projectElKhaldiZakaria.slnx` contains one ASP.NET Core MVC project, `eLearning/`, targeting .NET 10.

- Configure services, middleware, and routes in `Program.cs`.
- Place controllers in `Controllers/` and models in `Models/`. The database context lives in `data/ApplicationDbContext.cs`.
- Match Razor view paths to controller and action names. For example, `HomeController.Index` renders `Views/Home/Index.cshtml`. Put reusable layouts and partials in `Views/Shared/`.
- Edit application styles and scripts in `wwwroot/css/` and `wwwroot/js/`. Keep third-party assets in `wwwroot/lib/`.

## Build and Run

Use the .NET 10 SDK from the repository root.

- `dotnet restore` restores project dependencies.
- `dotnet build` compiles the solution.
- `dotnet run --project eLearning` starts the web app. Open the URL printed in the terminal.
- `dotnet watch --project eLearning` runs the app with automatic reloads during development.

The project includes EF Core and the Course model. Use the .NET 10 SDK as described in README.md.

## C# Style and Naming

Follow `HomeController.cs` for four-space indentation, file-scoped namespaces, and braces on separate lines. Use PascalCase for types, methods, and properties, and camelCase for parameters and local variables. Keep nullable reference checks enabled. Match controller filenames to class names, such as `CoursesController.cs`.

## Testing

The solution has no test project, selected framework, or coverage threshold. Once the app builds, check `/`, `/Home/Privacy`, and any changed routes. Verify navigation and static assets. Record the steps and results in your pull request.

When adding automated tests, include the test project in the solution and run `dotnet test` from the root. Prefer descriptive names such as `Index_ReturnsView`.

## Commits and Pull Requests

Git history was unavailable in this checkout. Use short, imperative commit subjects such as `Add course details view`. Describe the change, link any related issue, and include screenshots for visible UI changes. Flag any checks you could not run.
