# DataCast (thesis project)

Master's thesis (Advanced Data Science), written in Albanian: an intelligent platform for data analysis and prediction using Machine Learning and .NET. A non-technical user uploads CSV/Excel, an AI agent proposes business questions, ML.NET trains models (classification, regression, SSA forecasting) and the LLM explains results. Later to become a sellable product.

Full planning context: [docs/SESSION-CONTEXT.md](docs/SESSION-CONTEXT.md). Read it before making architectural decisions. Thesis framing, findings and future work agreed while building: [docs/thesis-notes.md](docs/thesis-notes.md); read it before working on the thesis document, and add to it when new thesis-relevant decisions come up. For writing the document, start with [docs/THESIS-WRITING-CONTEXT.md](docs/THESIS-WRITING-CONTEXT.md) (done / noted / to do, template structure) and [docs/thesis-sources.md](docs/thesis-sources.md) (Harvard sources).

## Non-negotiables
- The LLM never computes numbers; C# / ML.NET does. The LLM only plans (JSON plan, validated) and explains.
- Only schema and summary statistics go to the LLM, never raw rows.
- The user confirms the AI plan before anything runs.
- Near-zero budget: prefer MIT/free libraries; flag commercial licenses (MediatR, AutoMapper, QuestPDF, ApexCharts). QuestPDF runs under its Community licence (set in Web `DependencyInjection`), free below 1M USD annual revenue; a paid licence is needed before selling to larger companies.

## Language
- Code, identifiers and comments in English.
- UI is bilingual through `IStringLocalizer<SharedResource>`: `Resources/SharedResource.resx` is Albanian (default), `SharedResource.en.resx` is English. Every UI string goes in both files.

## Running locally
```bash
docker compose up -d
```
```bash
dotnet run --project src/DataCast.Web --launch-profile http
```
- App: http://localhost:5185 (sign up at /account/register), Hangfire dashboard: /hangfire (local requests only; it shows the jobs of every company).
- Postgres runs on port 5433 (5432 is taken by a local install). Dev connection string is in `appsettings.Development.json`.
- Migrations apply automatically on startup in Development. Add one with:
```bash
dotnet ef migrations add <Name> --project src/DataCast.Infrastructure --startup-project src/DataCast.Web --output-dir Persistence/Migrations
```
- LLMs: two roles in `Llm` settings, `Planner` (JSON plans) and `Writer` (Albanian/English text), resolved as keyed `IChatClient`s (`LlmRoles`). Both default to local Ollama `gemma3:4b`: `docker compose --profile ai up -d`, then `docker exec datacast-ollama-1 ollama pull gemma3:4b`. For Ollama Cloud set the writer in user secrets (never in appsettings):
```bash
dotnet user-secrets set "Llm:Writer:Endpoint" "https://ollama.com" --project src/DataCast.Web
```
```bash
dotnet user-secrets set "Llm:Writer:ApiKey" "<key>" --project src/DataCast.Web
```
- Email (invitations, password reset, password changed): without `Email:SmtpHost` the emails are saved as `.eml` files in `src/DataCast.Web/storage/mail/` (open them in Outlook); `/settings` shows where they go. For real sending, any SMTP provider (e.g. Brevo or Resend free tier, port 587); host, user and password in user secrets, never in appsettings:
```bash
dotnet user-secrets set "Email:SmtpHost" "smtp-relay.brevo.com" --project src/DataCast.Web
```
```bash
dotnet user-secrets set "Email:UserName" "<login>" --project src/DataCast.Web
```
```bash
dotnet user-secrets set "Email:Password" "<smtp key>" --project src/DataCast.Web
```
  Also set `Email:FromAddress` to an address the provider verified, and `Email:LinkBaseUrl` to the public site address once it runs behind a proxy.
- Albanian quality check per model: `dotnet run --project tools/DataCast.Evaluation -- albanian-llm <model> [endpoint]` (set `OLLAMA_API_KEY` for the cloud); reports in `docs/evaluation/albanian-llm/`.
- Tests (Microsoft.Testing.Platform, opted in via `global.json`):
```bash
dotnet test --project tests/DataCast.UnitTests
```
- `SampleDatasetTests` run the real files in `data/samples` (download with `data/samples/download.ps1`) and skip when they are missing.
- `Companies` tests (isolation, the `AddCompanies` migration) create a throwaway database on the local Postgres (port 5433, or `DATACAST_TEST_DATABASE`), drop it afterwards, and skip when Postgres is down.
- Uploaded files and models live in `src/DataCast.Web/storage/` (git-ignored), addressed by keys through `IFileStorage`. `StagingCleanupJob` (Hangfire recurring, hourly) deletes staging files older than 24 hours.

## Stack
.NET 10, Blazor Server + MudBlazor, PostgreSQL + EF Core code-first (snake_case naming), Mediator 3 (martinothamar), FluentValidation, Hangfire + Hangfire.PostgreSql, ML.NET (+ AutoML, SSA), Microsoft.Extensions.AI (`IChatClient`, Ollama via OllamaSharp), QuestPDF, Serilog. Package versions live in `Directory.Packages.props`.

## Architecture conventions
- Clean Architecture + CQRS. Projects: DataCast.Domain, .Application, .Infrastructure, .Infrastructure.ML, .Infrastructure.AI, .Web.
- Command/Query and its Handler in one file; FluentValidation validator in a separate file.
- `IBaseRepository<T>` with AsNoTracking on reads; repositories use `IDbContextFactory<AppDbContext>` (Blazor Server circuits). Each repository call is its own short-lived context.
- Queries project straight to DTOs (`ListAsync`/`FirstOrDefaultAsync` with a selector).
- Grids: every list page uses `ServerGrid` (search box, filter dropdowns, `GridSortLabel` headers, pager). Its query takes a `PageRequest` and calls `IBaseRepository.PageAsync` with a `ListDefinition` (e.g. `AnalysisColumns.List`) that whitelists the searchable (ILIKE), sortable and filterable columns; filter options are the distinct values in the searched data. Row buttons (download, delete) use `GridAction`, deletes confirm through `DialogService.ConfirmDeleteAsync`, and `AnalysisFiles` removes the models and scored files behind deleted analyses (refusing while one runs).
- Result pattern for all responses; `ValidationBehavior` returns a Result failure, no exceptions. Pipeline: Logging -> Validation, registered in `AddMediator` options.
- One `DependencyInjection.cs` per layer (Web included).
- Training runs as a Hangfire job; status updates go through `IAnalysisProgressNotifier` (singleton) so Blazor re-renders.
- Companies (tenants): a `Company` owns datasets, columns, analyses, predictions and invitations (`ICompanyOwned`); users belong to one company as `Owner` or `Member` (`AppUser`, ASP.NET Core Identity on `IdentityUserContext`, tables `users`, `user_*`). Isolation lives in `AppDbContext`: a global query filter on `CompanyId` for every `ICompanyOwned` entity, inserts stamped with the company and user (`IUserOwned`), rows of another company refused on save, `company_id` never updated. Repositories get contexts from `CompanyContextFactory` (scoped), which sets the company from `ICurrentUser`; a context without a company sees nothing. Handlers never filter by company themselves. Files live under `companies/{id}/` through `CompanyFileStorage` (keys of another company are refused); `StagingCleanupJob` uses the plain `LocalFileStorage` for all companies. Jobs carry the company (`AnalysisJob.RunAsync(analysisId, companyId)` -> `CurrentUser.UseCompany`).
- Login: cookie auth with `company_id`, `company_name` and `company_role` claims (`CompanyClaimsFactory`). Account pages (`Components/Account/Pages`: login, register, join) are static server-rendered forms (`ExcludeFromInteractiveRouting`, `AccountLayout`); every page under `Components/Pages` needs a signed-in user (`[Authorize]` in its `_Imports.razor`). In circuits `UserCircuitHandler` hands the user to `CurrentUser`; `RevalidatingIdentityStateProvider` and the security stamp check sign out removed members within 5 minutes. Sign-up creates a company with its owner (the very first sign-up takes over the company that holds rows from before accounts); owners invite colleagues on `/members` with a single-use link valid 7 days, emailed and also shown once (only the token's hash is stored). Passwords: `/account/forgot-password` emails a reset link valid 2 hours (same answer whether or not the email exists, at most one email per account every 2 minutes), `/account/reset-password/{userId}/{token}` sets the new password and unlocks the account, `/account/password` changes it for a signed-in user; both send a "password changed" email and sign out other sessions. Emails: `IAccountEmails` (Web, `Emails/`, written in the recipient's language: `AppUser.Language`, set at sign-up or joining from the page language and updated by the language switch while signed in, and applied as the culture cookie at sign-in; invitations use the owner's language; links from `Email:LinkBaseUrl` or the current address) over `IEmailSender` (`SmtpEmailSender`, .NET's own SMTP client, no package). The members page uses plain tables, not `ServerGrid`: users are not `BaseEntity` and a company has few of them.
- Web pages are thin: `.razor` + `.razor.cs`, send via `ISender`, pass Result to `ResultHandler`.
- Layout: on desktop a sidebar that collapses to a floating icon rail; at 720px and below the rail is hidden and a menu button in the top bar slides the same `NavMenu` in as a drawer (`MainLayout`), closed by a tap outside, a link or a page change. Below 600px, `wide-only` cells hide and `compact-table` tables wrap long values (`wrap-anywhere`).
- Shared UI components live in `Components/Shared` (`PageHeader`, `BrandMark`, `EmptyState`, `KpiCard`, `QualityBadge`, `FileDropZone`, `StatusChip`, `AiSummaryCard`). Display helpers in `Web/Common`: `Formatters` (numbers, dates, periods), `MetricFormatter` (metric display and headline metrics per task).
- Error codes (e.g. `Dataset.FileEmpty`) map to `Error_Dataset_FileEmpty` resource keys; `ResultHandler` translates them, falling back to `Error_InvalidInput` / `Error_Unexpected`. Define errors in `*Errors` classes and use `.WithError(...)` in validators; `ResourceTests` fails if a code or UI key is missing in either language.
- Upload flow: `StageDatasetFileCommand` (save to `staging/`, detect format, preview) -> `PreviewDatasetFileQuery` (user corrections) -> `CreateDatasetCommand` (full read, profile, move to `datasets/`).
- Format detection: `Infrastructure/Files/TableFormatDetector` (delimiter, number format, encoding, title rows, stacked headers, footnotes, wide period tables -> `Transpose`). The title rows are kept as `FileFormat.Title` / `TabularData.Title`; `UnitRules` reads a unit only from explicit words in the column name or that title. Profiling and value parsing: `Infrastructure.ML/Profiling` (`ValueParser` is reused for training). Profiles store only summary statistics.
- Analysis flow: `AnalysisPlan` (task, target, features; later produced by the agent) -> `AnalysisPlanValidator` against the profile -> `CreateAnalysisCommand` saves it and enqueues `AnalysisJob` (Hangfire, 2 workers) -> `IMlEngine` (AutoML, `Training:MaxTrainingSeconds`) -> metrics, baseline and permutation importance in `Analysis.Metrics` (jsonb), model `.zip` under `storage/models/`.
- Description (`MlTaskType.Description`, "what happened"): `IDescriptionEngine` (`Infrastructure.ML/Description`) computes totals, averages, extremes and rankings straight from the data, per period (`DateColumn`), per group (`AnalysisPlan.GroupBy`) or for the whole column; no model is trained. Results live in `TrainingResult.Description`; the page uses `DescriptionView`, the writer `AgentPrompts.Describe` with ranked facts. Dates are never model inputs (`AnalysisPlanRules.IsUsableFeature`).
- Highlights: when a question singles out the highest or lowest one to three periods or groups, the plan carries `Highlight` and `HighlightCount` (planner JSON or Advanced; larger counts are ranges and mark nothing). A question limited to a period ("the 3 highest months of 2027") also sets `HighlightFrom`/`HighlightTo` (planner `highlightFrom`/`highlightTo`; `PlanNormalizer` reads "2027", "2027-03" or full dates and extends a forecast's horizon to reach the window); only periods inside it are picked, and the facts name the window. Marker labels move a line out when they would overlap (`ForecastChartSvg.LabelY`). `AnalysisHighlights.Of(plan, result)` picks them in C# for descriptions by period or group and for forecasts; `ResultFacts` names them as the answer, the chart draws red dots (`ChartMarker`), group bars and PDF rows turn red. Facts write periods in words in the plan's language ("janar 2026"), never as dates.
- Forecasting: `IForecastEngine` (`SsaForecastEngine`, ML.NET `ForecastBySsa`). Plan adds `DateColumn`, `Frequency`, `Aggregation` (Sum/Mean per period), `Horizon`; calendar rules in `TimeSeriesRules` (min two seasonal cycles). Last periods are held out and compared with a seasonal naive baseline (MAE, RMSE, MAPE); results live in `TrainingResult.Forecast`. SSA and seasonal naive are compared on an inner validation split (never the test periods) and the forecast uses the winner (`TrainingResult.BestTrainer`: `TimeSeriesRules.SsaMethod` or `SeasonalNaiveMethod`; seasonal naive saves no model file). The chart is plain SVG built by `ForecastChartSvg` (CSS classes on the page, fixed colours in the PDF), no chart library.
- AI agent (`IAnalysisAgent`, `Infrastructure.AI/Agent`): the writer suggests questions (JSON); the planner turns a question into a JSON plan -> `PlanNormalizer` (exact column names, the task type the target column allows, profile defaults, no identifiers) -> `AnalysisPlanValidator`, one retry with the reasons -> `ConfirmPlanDialog`. When the data lacks what the question asks about, the planner answers `answerable: false` with a reason (`AgentErrors.NotAnswerable`), shown in the Ask tab; nothing runs (user confirms, or edits in Advanced). After training the job runs `Explaining`: `ResultFacts` formats the only numbers the writer may use (including ranked forecast periods, the unit and the file title: the LLM never sorts or picks extremes itself) and `NumberGuard` flags any other number in the summary (`Analysis.Report`, jsonb). AI failures never fail an analysis. Prompts live in `AgentPrompts` (instructions in English, answers in the plan's `Language`).
- Sections: Analizat (`analyses/`, Description only: what happened) and Parashikimet (`predictions/`, forecasts and row models: what will happen), split by task type through `AnalysisSections` (`Common/Models`); URLs come from `Web/Common/SectionRoutes`. `AnalysisForm` serves both new pages (task types, suggestions and wording per section). A question planned in the other section is still saved where it belongs: `ConfirmPlanDialog.MovesTo` says so, and an edit carries the plan over through `PlanHandoff`.
- Predictions: a row model's page lists its scored files (`ScoredFiles`) and scores through `predictions/{id}/apply`, either the analysis' own dataset (`ScoreDatasetCommand`, with a note that the model saw these rows) or an upload (`PredictCommand`); both go through `PredictionScorer`. Uploads use the same detection, the plan's feature columns are matched by name, and `IPredictionEngine` scores with the saved model (`TrainingTable.ForPrediction` builds rows exactly like training). The scored file is an Excel workbook (`IPredictionWorkbook`, ClosedXML: numbers as numbers, highlighted prediction columns) stored under `storage/predictions/` and listed as a `Prediction`; downloads go through `FileDownloader` + `wwwroot/js/files.js`.
- PDF report: `Web/Reports/AnalysisPdfReport` (QuestPDF) renders a completed analysis in the current UI language (summary, metrics vs baseline, chart or factors, model details); `AnalysisDetails` downloads it through `FileDownloader`.
- Settings page (`/settings`): language choice and AI status per role from `IAiStatusChecker` (`GET {endpoint}/api/tags`: reachable, model available, key set; the key itself is never shown).
- Live progress: `AnalysisJob` -> `IAnalysisProgressNotifier` (singleton) -> pages subscribe and call `InvokeAsync`.
- Thesis evaluation (`tools/DataCast.Evaluation`, reports in `docs/evaluation/`): `forecasting` (SSA vs seasonal naive), `prediction [seconds]` (AutoML vs naive baseline on 10 cases), `albanian-llm <model> [endpoint]` (agent output quality), `agent-plans <model> [endpoint]` (19 Albanian questions with expected plans, with an error analysis of wrong or rejected plans), `llm-comparison [runs] [model@endpoint ...]` (local vs cloud model in the same agent, repeated runs; a side finding, not the main thesis topic). It also writes a blind review sheet (`docs/evaluation/llm-review/`, models as A/B, key in `key.json`); after scoring, `llm-comparison report` rebuilds the report from the saved JSON without calling any model.
- `MlEngineTests` run real AutoML (20 s each; the multiclass case gets 60 s because one multiclass trial takes 6-28 s on a laptop CPU). When no model finishes in time the engine returns `Analysis.TrainingTimedOut`. Skip them for quick runs with `-- --filter-not-class "DataCast.UnitTests.Training.MlEngineTests"`.

## Coding preferences
- No emojis in code, logs or UI copy.
- Short comments (one or two lines max).
- No "new/old/redesigned" style names.
- Reuse existing helpers before writing new ones.
