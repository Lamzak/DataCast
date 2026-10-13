# Parashiko (thesis project)

Master's thesis (Advanced Data Science), written in Albanian: an intelligent platform for data analysis and prediction using Machine Learning and .NET. A non-technical user uploads CSV/Excel, an AI agent proposes business questions, ML.NET trains models (classification, regression, SSA forecasting) and the LLM explains results. Later to become a sellable product.

Full planning context: [docs/SESSION-CONTEXT.md](docs/SESSION-CONTEXT.md). Read it before making architectural decisions.

## Non-negotiables
- The LLM never computes numbers; C# / ML.NET does. The LLM only plans (JSON plan, validated) and explains.
- Only schema and summary statistics go to the LLM, never raw rows.
- The user confirms the AI plan before anything runs.
- Near-zero budget: prefer MIT/free libraries; flag commercial licenses (MediatR, AutoMapper, QuestPDF, ApexCharts).

## Stack
.NET 10, Blazor Server + MudBlazor, PostgreSQL + EF Core code-first, Mediator (martinothamar), FluentValidation, Hangfire + Hangfire.PostgreSql, ML.NET (+ AutoML, SSA), Microsoft.Extensions.AI (`IChatClient`), QuestPDF, Serilog, Docker Compose (Postgres + Ollama).

## Architecture conventions
- Clean Architecture + CQRS. Layers: Domain, Application, Infrastructure, Infrastructure.ML, Infrastructure.AI, Web.
- Command/Query and its Handler in one file; FluentValidation validator in a separate file.
- `IBaseRepository<T>` with AsNoTracking on reads; repositories use `IDbContextFactory<AppDbContext>` (Blazor Server circuits).
- Queries project straight to DTOs.
- Result pattern for all responses; `ValidationBehavior` returns a Result failure, no exceptions.
- One `DependencyInjection.cs` per layer.
- Training runs as a Hangfire job; status updates go through a singleton notifier so Blazor re-renders.
- `UserId` column on Dataset/Analysis from the start (Identity comes later).
- Web pages are thin: `.razor` + `.razor.cs`, send via `ISender`, pass Result to `ResultHandler`.
- Localization via `IStringLocalizer` + `.resx` (sq default, en later).

## Coding preferences
- No emojis in code, logs or UI copy.
- Short comments (one or two lines max).
- No "new/old/redesigned" style names.
- Reuse existing helpers before writing new ones.
