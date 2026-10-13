# Thesis Project - Session Context

Handoff from the planning session (October 2026). Planning only so far; no code written yet. Next step: start building the web app.

---

## 1. The thesis

- **Program:** Master's in Advanced Data Science
- **Title (from mentor, Albanian):** *Zhvillimi i një Platforme Inteligjente për Analizën dhe Parashikimin e të Dhënave duke përdorur Machine Learning dhe .NET*
- **Language:** thesis written in Albanian
- **Goal:** a valid thesis, finished as fast as reasonably possible (not aiming for top quality). Self-financed, so **near-zero budget**.
- **After the thesis:** turn the web app into a sellable product. Every choice should serve both the thesis and the product.

## 2. Product idea

A web platform where a **non-technical business user** uploads a CSV/Excel file. An AI agent analyzes it, suggests business questions, turns the chosen question into an ML task (prediction or forecasting), trains models and produces a plain-language report with charts. Trained models can then predict on new files.

**Core principles**
- **Goal-first, not algorithm-first.** The user picks a business question ("Which customers are likely to leave?", "Forecast sales for the next 3 months"). Manual algorithm choice exists only behind an "Advanced" toggle.
- **The LLM never computes numbers.** Stats and ML are done by deterministic C# / ML.NET code; the LLM only plans and explains.
- **Privacy:** only the schema and summary statistics go to the LLM, never raw rows. This is a selling point and a thesis section.
- **Human in the loop:** the user confirms the AI's plan before anything runs.

**Working product name:** "Parashiko" (placeholder).

## 3. Thesis scope

**In scope (MVP)**
- CSV + Excel upload, with auto-detection of separator and decimal format. Kosovo/Albania Excel exports often use `;` and decimal comma `1.234,56`, so this must be handled.
- Automatic data profiling: types, missing values, outliers, correlations, a quality score.
- Agent: suggests questions, maps a question to a task, writes the report.
- ML.NET **classification and regression** (AutoML for model comparison).
- ML.NET **forecasting** with SSA (`ForecastBySsa`).
- Feature importance (Permutation Feature Importance), shown as "Çfarë ndikon më shumë".
- Report page + PDF export.
- Predict on a new file with a saved model.

**Nice to have:** bilingual UI (SQ/EN) and dark mode. Dark mode is nearly free with MudBlazor. Set up `IStringLocalizer` with `.resx` from day one even if only Albanian ships.

**Cut / future work (also the product roadmap):** clustering, anomaly detection, "chat with your data", auth, billing, multi-tenancy, deep learning, very large files.

**Forecasting notes (SSA limits, state them in the thesis)**
- Forecasts one variable at a time (no extra inputs like price or promotions).
- Needs regular time steps, so gaps get filled.
- Needs at least 2 seasonal cycles of history (24+ months for monthly data with a yearly pattern).
- The agent detects the date column and frequency, totals rows per period (e.g. transactions into monthly revenue), and picks the horizon.

## 4. Research question and evaluation

> *Can an AI agent correctly turn business questions into ML tasks, and how do the resulting models compare to (a) ML.NET AutoML for prediction and (b) a seasonal naive baseline for forecasting?*

- About 10 public datasets (UCI, OpenML, Kaggle), with 2-3 business questions each. Measure whether the agent's plan is correct (task type, target column) and the model metrics (accuracy/F1/RMSE).
- Forecasting: about 5 time-series datasets. Compare SSA against seasonal naive ("same as last year's same month") using MAE and MAPE.
- Optional: compare a local vs. a cloud LLM (quality, cost, Albanian output).
- Optional case study: a real dataset from the Kosovo Agency of Statistics (ASK) or Kosovo open data.

## 5. Tech stack

| Area | Choice |
|---|---|
| Runtime | **.NET 10** (LTS; .NET 9 support ends around November 2026) |
| UI | **Blazor Server** (Interactive Server) + **MudBlazor** |
| Charts | **ApexCharts.Blazor** (check its license for commercial use; Plotly.Blazor as an MIT fallback) |
| Database | **PostgreSQL**, EF Core **code-first** |
| Mediator | **Mediator** (martinothamar/Mediator, MIT, source-generated). MediatR is now commercial. |
| Mapping | Any library; AutoMapper is now commercial, Mapperly (MIT) is an option |
| Validation | **FluentValidation** |
| Background jobs | **Hangfire** + `Hangfire.PostgreSql` (user's usual; core is free for commercial use) |
| ML | **ML.NET** (+ AutoML, SSA forecasting) |
| LLM | `Microsoft.Extensions.AI` (`IChatClient`) so providers can be swapped |
| PDF | QuestPDF (check its community license terms) |
| Logging | Serilog |
| Local env | Docker Compose: app + Postgres (+ Ollama) |

**Licensing note:** MediatR, AutoMapper and QuestPDF have commercial terms with free tiers for small companies. Check them before selling.

## 6. Backend architecture (the user's standard setup)

- Clean Architecture + CQRS
- Command/Query **and its Handler in one file**; **FluentValidation validator in a separate file**
- `IBaseRepository<T>` pattern, with **AsNoTracking on read methods**
- DTOs, **Result pattern** for all responses
- Services for logic shared between handlers
- A **separate `DependencyInjection.cs` per layer**
- `ValidationBehavior` pipeline returns a `Result` failure (no exceptions)

**Agreed adjustments**
- **Blazor Server DbContext problem:** scoped services live for the whole user session (the circuit), so repositories must use **`IDbContextFactory<AppDbContext>`** and a short-lived context per operation.
- For queries, project straight to DTOs (`Select` / mapper projection) instead of loading entities and mapping afterwards.
- Training runs as a **Hangfire job**. `Analysis.Status`: Queued -> Profiling -> Training -> Explaining -> Completed / Failed. The job updates the database and raises an event on a singleton notifier, and Blazor re-renders for live progress.
- Raise Blazor's `InputFile` 512 KB default limit and stream uploads to disk.
- Add a `UserId` column to Dataset/Analysis now, so ASP.NET Core Identity can be added later without rework.

**Solution structure**
```
src/
  App.Domain/                  entities, enums; no dependencies
  App.Application/
    Common/
      Results/                 Result, Result<T>, Error
      Interfaces/              IBaseRepository<T>, IFileStorage, IDatasetProfiler,
                               IMlEngine, IForecastEngine, IAnalysisAgent, IReportGenerator
      Behaviors/               ValidationBehavior, LoggingBehavior
      Services/
    Features/
      Datasets/
        Commands/UploadDataset/
          UploadDatasetCommand.cs            command + handler
          UploadDatasetCommandValidator.cs
        Queries/GetDatasetProfile/
          GetDatasetProfileQuery.cs          query + handler
        Dtos/
      Analyses/
      Forecasts/
      Predictions/
    DependencyInjection.cs
  App.Infrastructure/
    Persistence/               AppDbContext, Configurations/, Migrations/, Repositories/
    Storage/                   local disk storage for CSVs and models
    BackgroundJobs/            Hangfire jobs
    DependencyInjection.cs
  App.Infrastructure.ML/       ML.NET profiling, training, AutoML, SSA
    DependencyInjection.cs
  App.Infrastructure.AI/       agent, prompts (sq/en), LLM client setup
    DependencyInjection.cs
  App.Web/                     Blazor Server
```

**Storage**
- CSVs and trained ML.NET models (`.zip`) go on **local disk** behind `IFileStorage`, with only the path saved in Postgres. Swappable to Azure Blob or S3 later.
- Profiling results and the agent plan are stored as **`jsonb`** in Postgres.
- **No cloud needed for the thesis.**

## 7. AI agent design

A structured plan, not free-form tool loops; small/local models are unreliable at tool calling.

1. The LLM receives the data profile + the user's question and returns a **JSON plan**: task type, target column, features, horizon, reasoning.
2. A **FluentValidation validator checks the plan** (column exists, task type matches the column type, ...). On failure, the LLM gets one retry with the error messages.
3. The user **confirms the plan** in the UI.
4. A **deterministic ML.NET pipeline** runs (no LLM).
5. The LLM **writes the report** from the real numbers.

Plan correctness can be measured directly, which feeds the evaluation.

**Albanian output**
- Small local models are often weak in Albanian. **Test Albanian output quality in week 1.** If it's poor, use a cheap cloud model for reports and the local model for development.
- Put an Albanian ML glossary in the system prompt for consistent terminology: saktësia (accuracy), parashikimi (prediction), rëndësia e veçorive (feature importance), variabla e synuar (target variable).

## 8. Budget and hosting

- **Development:** Ollama local model (free).
- **Demos and evaluation runs:** a cheap, small cloud model (check current pricing). Requests are small because only stats are sent.
- **Thesis defense:** running locally is fine. Record a backup demo video.
- **Later public hosting:** Blazor Server holds a live connection per user, so serverless and free tiers fit badly. Use a cheap small virtual server (e.g. Hetzner) with the same Docker Compose setup.
- Check **Azure for Students** (free credit, no card) and the **GitHub Student Developer Pack**.
- **Check the university's IP rules** to make sure the user owns the code before selling it.

## 9. UI

- MudBlazor, Material look, one accent color, cards, whitespace, empty/loading/error states everywhere.
- Web project mirrors the backend feature folders:
```
App.Web/
  Components/
    Layout/      MainLayout, NavMenu
    Pages/       Datasets/, Analyses/, Forecasts/, Predictions/  (.razor + .razor.cs)
    Shared/      FileDropZone, KpiCard, ChartCard, StatusStepper, EmptyState,
                 AiSummaryCard, ConfirmPlanDialog, QualityBadge
  Common/        ResultHandler (Result failure -> snackbar), formatters
  Resources/     .resx sq / en
```
- Pages are thin: inject `ISender`, send the command/query, pass the `Result` to `ResultHandler`. Logic goes in `.razor.cs` code-behind. Shared components take parameters in and send `EventCallback` out.
- **Screens:**
  - Dashboard
  - Upload wizard (Ngarko -> Kontrollo -> Profili)
  - Ask (suggested question cards + free text + Advanced)
  - Plan confirmation dialog
  - Live progress
  - Report (forecast and prediction variants; KPI cards, AI summary, charts, collapsed "Detajet e avancuara")
  - Predict on new data
  - Lists
  - Settings
- **Full UI brief for the design model:** `C:\Users\iliridong\Documents\Thesis\UI-DESIGN-BRIEF.md`. The user still needs to check the Albanian glossary and sample text in it.

## 10. Timeline (about 14-16 weeks part-time)

| Weeks | Work |
|---|---|
| 1-2 | Setup, architecture, test Albanian LLM output, short literature review |
| 3-5 | Upload (CSV/Excel, format detection), profiling, ML.NET classification/regression |
| 6-7 | Forecasting with SSA |
| 8-10 | Agent: questions, task mapping, SQ/EN reports |
| 11 | Predict on new data, PDF export, UI polish |
| 12-13 | Run the evaluation |
| 14-16 | Write the thesis (start chapters 1-3 in parallel from about week 4) |

## 11. Thesis chapters (Albanian)

1. Hyrje - problemi, qëllimi, pyetja kërkimore
2. Shqyrtimi i literaturës - AutoML, agjentët inteligjentë (LLM), parashikimi i serive kohore, ML.NET
3. Metodologjia dhe arkitektura e sistemit
4. Implementimi i platformës
5. Eksperimentet dhe vlerësimi
6. Diskutimi dhe kufizimet
7. Përfundimi dhe puna në të ardhmen

## 12. Writing the thesis (agreed approach)

- Claude can draft from the user's notes, architecture and real results. The user reviews, edits and learns it for the defense.
- No "humanize" or AI-detector evasion. Instead, check the university's AI policy and **disclose AI use** (a short note in the methodology or preface).
- Claude can also do outlines, explain concepts, correct Albanian grammar, find sources, build tables and charts from results, and run a mock defense.

## 13. Next step: first build session

1. Create the solution and projects (Domain, Application, Infrastructure, Infrastructure.ML, Infrastructure.AI, Web) - **ask the user where the repository should live**.
2. Wire up `DependencyInjection.cs` per layer, Mediator, FluentValidation, the Result pattern, `IBaseRepository` with `IDbContextFactory`, and Hangfire with Postgres storage.
3. Docker Compose: PostgreSQL (+ Ollama).
4. First migration with the core entities: Dataset, DatasetColumn, Analysis.
5. Blazor + MudBlazor shell: layout, navigation, theme toggle, localization setup.

## 14. User coding preferences

- No emojis in code (including logs) or UI copy
- Short code comments (one or two lines max)
- No "new/old/redesigned" style names
- Reuse existing helpers before writing new ones
