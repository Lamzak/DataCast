# Thesis notes

Decisions, findings and agreed framing gathered while building DataCast, for writing the thesis document. The
planning context (scope, research question, chapter list) is in [SESSION-CONTEXT.md](SESSION-CONTEXT.md); measured
results are in [evaluation/](evaluation/). This file records what those do not: why things were decided and how
to present them.

## Contribution (Chapter 1 introduction, revisited in the conclusion)

Standard for a master's thesis: list the contributions in the introduction ("Kontributi i punimit"), then show in
the conclusion how each was met. Keep the thesis claims (proven by the evaluation) apart from the social value
(potential, not yet measured).

Thesis contributions:
1. **A pattern for using an LLM safely in data analysis:** the LLM plans and explains but never computes. Evidence:
   validated JSON plans confirmed by the user, refusal of unanswerable questions (4/4, 0/19 false refusals), the
   number guard catching an invented figure ("81.8% correct"), and the LLM mis-ranking months even with complete
   facts, which moved ranking into C#. Key finding: checking numbers is not enough; the LLM must not sort them either.
2. **Albanian, a low-resource language:** an analytics agent that plans from Albanian questions and explains in
   Albanian, with an ML glossary in the prompt for consistent terms. Little published work exists on LLM analytics
   in Albanian. (The measured local vs cloud blind review is deferred, see "Side finding" below; without it, do not
   claim measured language quality.)
3. **Honest ML for non-experts:** every model is compared with a naive baseline (AutoML above it in 10/10 prediction
   cases; forecasting 10.6% average MAPE vs 13.0% for SSA alone), warnings on in-sample scoring, and meaningless
   setups refused (dates as inputs, target leakage).
4. **A case study on Kosovo data** (ASK electricity, trade and other public datasets). Deferred on 2026-10-20
   unless the mentor requires it (see "Planned before the defense"); until then drop it from the list or keep it as
   examples only (the ASK electricity and Kosovo trade forecasts already exist in the evaluation).

Social value (potential; the usability sessions are what would back it):
- Data analysis for those without a data scientist: small businesses, municipalities, schools, NGOs in Kosovo and
  Albania, asking in Albanian.
- Better decisions in public areas: electricity planning (import costs, winter peaks), municipal budgets, enrolment.
- Privacy by design: only summaries reach the LLM, never raw rows; a local model is an option for health, banking
  and public institutions.
- Low cost: free libraries only, no expensive licences.
- Protection from wrong conclusions: the app says when data cannot answer a question or a result looks better than
  it will be on new data.

Honest limits for the defense: it covers everyday questions, not complex work that needs an analyst, and the social
impact is a potential until the usability sessions measure it (e.g. "people without training answered X of Y
questions correctly").

Related work (Chapter 2) must name Power BI fairly: it shows data through reports someone has to build (data
model, DAX), with a simple forecast line, a Key Influencers visual and Copilot on a higher paid tier. DataCast
starts from a question, needs no report building, evaluates its models against baselines and explains them in
Albanian with checked numbers. They are layers, not rivals: DataCast computes, a BI tool can display (future work 3).

## Chapter 3: methodology and architecture

- **Core design claim:** the LLM only plans and explains; C# and ML.NET compute every number. The deterministic
  layer around the LLM is part of the method, not an implementation detail:
  - `PlanNormalizer`: exact column names (case, and quotes the model copies from the profile), the task type the
    target column allows, profile defaults, identifiers removed.
  - `AnalysisPlanValidator`: checks the plan against the profile; one retry with the reasons.
  - Confirmation dialog: nothing runs without the user's approval, which also catches valid-but-wrong plans.
  - `NumberGuard`: flags any number in a summary that is not in the results given to the model (compared by value,
    so "81,3" matches 81.3 but "81.8" does not match 8.18).
- **Privacy by design:** only the dataset profile (column names, types, summary statistics) reaches the LLM, never
  rows. This is what makes a cloud model acceptable at all.
- **Hybrid LLM architecture:** the planner and the writer are separate roles, each configurable as local Ollama or
  Ollama Cloud. Same code path for both; the cloud only adds an API key. Final configuration: both roles on Ollama
  Cloud (gemma4:31b), after the local planner failed real user questions (see Chapter 6).
- **Algorithm comparison is shown, not chosen by the user:** every analysis lists all algorithms AutoML tried (best
  validation score, runs, time; forecasts: SSA against seasonal naive), best first, the chosen one marked. Target users
  are non-technical, so measured automatic selection stays; the table gives transparency and per-dataset evidence for
  the research question. Methodological point: these are validation scores within the training rows; only the chosen
  algorithm is scored on the test rows, and the page says so.
- **Evaluation protocol for the agent:** 19 Albanian business questions on 9 public datasets with expected task,
  target and date column; same tool and prompts for every model; 3 runs per model because LLM output varies;
  blind native-speaker review (models shown as A/B in random order, key kept separately).

## Analysis types (Chapter 3/4)

DataCast answers three kinds of business question, which also fills the "Analizën" half of the thesis title:
- **Description (what happened):** totals, averages, extremes and rankings computed in C# from the data, per period,
  per group or for the whole column; the LLM only explains. Added after a real user asked "which month had the lowest
  sales?" and the app, having only prediction types, trained a meaningless regression on the date.
- **Forecast (what will happen over time):** SSA or seasonal naive.
- **Prediction model (what a new case will be):** AutoML classification or regression, then applied to new rows.
- Rule that came out of it: a date is never a model input (a model on the raw date only memorizes past periods).
- **Two sections in the app (2026-10-17):** "Analizat" holds only descriptions, "Parashikimet" holds forecasts and
  prediction models together with the files each model scored. The user found one mixed list confusing ("what does
  my app actually do?"). The split follows the standard analytics levels (descriptive vs predictive; diagnostic and
  prescriptive are future work, e.g. what-if scenarios), so it can frame Chapter 3. A question asked in the wrong
  section is still planned and saved where it belongs, with a note; the planner itself is unchanged, so the
  agent-plans results stay comparable.
- **Marking the answer on the chart (2026-10-17):** for "which month had the highest consumption?" the summary named
  the month, but the user had to find it on the chart themselves. The planner now only says what the question
  singles out (highest or lowest, one to three); C# picks those periods, the facts state them as the answer and the
  chart marks them with red dots. Another instance of the core split: the LLM reads the question, the code finds the
  answer. Side fix from the same screenshot: the writer copied a raw date ("2026-01-01"), so facts now give periods
  in words ("janar 2026"). Changing the plan prompt means `agent-plans` should be rerun before quoting final numbers.
- Planner evaluation with description questions: gemma4:31b 23/23, after making the prompt name the difference
  (past or present tense, totals, rankings: description; "will" / one specific case: prediction). One question,
  "Sa afër oqeanit ndodhet një zonë?", is genuinely ambiguous in present tense and accepts both readings.

## Chapter 5: evaluation (main results)

- Prediction: AutoML beats the naive baseline in 10/10 cases (`evaluation/prediction.md`). Algorithm comparison in
  the same report: the winning family per case is LightGbm 5, FastTree 4, FastForest 1, and the gap between the best
  and worst algorithm is large (e.g. R² 0.94 vs 0.53 on concrete strength). No algorithm wins everywhere, which
  justifies AutoML choosing per dataset rather than fixing one. Results vary somewhat between runs with the same
  60 s budget on a CPU (concrete strength R² 0.71 in one run, 0.92 in another).
- Forecasting (`evaluation/forecasting.md`): SSA alone beats seasonal naive on only 4/9 series. DataCast now
  chooses between them on a validation split: at least as accurate as seasonal naive on 8/9, average MAPE 10.6%
  vs 13.0% for SSA alone and 11.1% for seasonal naive. State the SSA limits from SESSION-CONTEXT section 3.
- Thesis angle for the forecast selection: the evaluation exposed a weakness and the platform responds to it, the
  same principle as AutoML keeping its best model. Methodological point: the choice uses the last periods of the
  training part, never the test periods, otherwise the reported errors would be optimistic. Honest caveat: the
  validation choice matched the better method on the test periods in 6/9 series; for Quebec car sales it picked
  seasonal naive (10.8%) when SSA would have done better (6.9%), because a short validation window is noisy.
- Agent: plan accuracy per model (`evaluation/agent-plans/`, `evaluation/llm-comparison.md`). Rerun on 2026-10-20
  with the current plan prompt (after the 2026-10-17 change): gemma4:31b still 23/23 fully correct, 4/4 refusals,
  0/23 false refusals. These are the final planner numbers to quote.

## Side finding: local vs cloud LLM (a subsection of Chapter 5, not the main topic)

**Status 2026-10-20: deferred, not in the thesis for now.** The user's view: the cloud model winning is expected
(a typical business has no hardware for a large model), so the section adds little. Revisit only if the document
needs more content once drafted. Consequences:
- The blind review (`evaluation/llm-review/review-sheet.md`) is not needed and stays unfilled.
- Chapter 3 still needs one paragraph justifying the model choice: gemma3:4b was tried locally, was slow on a CPU
  and failed real questions (forecast exports for an electricity question, target leakage); only the profile is
  sent, so the cloud costs no privacy; a local model stays a configurable option. Running large models locally
  depends on a GPU, not the CPU.
- If revisited, the non-obvious part is not "cloud wins" but that the small model with the safeguards planned almost
  as well (18/19 vs 19/19) and lost accuracy (15/19) once the refusal rule was added.

Agreed framing (if revisited): a design decision taken during development and backed by measurement, not an LLM benchmark. Keep it
to 2-4 pages and two models.

- Models: `gemma3:4b` locally (Ollama in Docker, CPU only, 12 logical CPUs) vs `gemma4:31b` on Ollama Cloud. Same
  family, so the comparison isolates size and hosting rather than vendor.
- Results (3 runs each, `evaluation/llm-comparison.md`): before the refusal check, planning 18/19 vs 19/19 fully
  correct, both stable across runs; about 28 s vs 1 s per question; no invented numbers in either model's summaries.
- With the refusal check and 4 unanswerable questions (latest run): gemma3:4b refused 1/4 (only the obvious weather
  question; it "answered" the electricity-from-trade-data question in every run) and its planning dropped to 15/19;
  gemma4:31b refused 4/4, planned 19/19 and wrongly refused nothing. Finding: one more instruction in the prompt cost
  the 4B model accuracy on its normal task, while the 31B model handles both. The local timings of that run (76 s per
  question) are inflated by other work on the same machine; use the earlier 28 s.
- Main finding: with the safeguards, the small local model plans almost as well as the large cloud model (the task
  correction recovers the bank question in every run). What no rule can fix is meaning: the local model picks
  "available" instead of "consumption" for electricity in every run. The cloud model's clear wins are speed and,
  pending the blind review, Albanian quality.
- Before the safeguards were extended, single local runs scored 16-17/19; kept as
  `agent-plans/gemma3-4b-without-task-correction.md` to show the rules' effect.
- Honest caveat on the task correction: it once turned a rejected plan into a valid but wrong one (Churn instead
  of PaymentMethod); the confirmation dialog is the remaining safety net.
- Real example for the number guard: gemma3:4b wrote "81.8% of predictions are correct" when the mean error was
  8.18; the original digit-only comparison missed it, which led to comparing by value.
- Why choose local anyway (trade-offs section):
  - data never leaves the machine (banks, healthcare, public sector; Kosovo's data protection law follows GDPR and
    restricts transfers abroad; even column names can be sensitive);
  - works offline;
  - reproducibility: fixed weights, while cloud models get updated or retired;
  - predictable cost, no rate or usage limits;
  - no account barriers: Ollama's sign-up rejected a Kosovo +383 phone number (a real regional access issue);
  - no vendor lock-in;
  - with a high-end GPU workstation, open-weight models like gemma4:31b can run locally too, removing most of the
    quality and speed gap at an upfront hardware cost.
- Limitations to state: the comparison mixes model size (4B vs 31B) and hardware (CPU laptop vs cloud servers);
  quality differences come mainly from size and speed differences mainly from hardware. 19 questions, 3 runs and one
  reviewer support claims about this platform, not about LLMs in general. Cloud timings depend on network and load.

## Chapter 6: discussion and limitations

- **A real user question exposed two gaps (2026-10-15).** "Which period will have the highest electricity
  consumption next year?" was asked of the Kosovo trade dataset, which has no electricity column:
  - The planner silently substituted the closest numeric column (exports) and the app forecast that. Fix: the plan
    JSON has an `answerable` field; when the data lacks what the question asks about, the model explains what is
    missing (in the user's language) and nothing runs. Evaluated with 4 such questions (`agent-plans`, last rows):
    gemma4:31b refused 4/4 with clear reasons and wrongly refused 0/19 answerable questions.
  - The summary named the wrong peak month (the last forecast month instead of the real maximum), because the writer
    only received the first forecast periods and the last one. The number guard could not catch it: the number was
    real, just not the maximum. Fix: the facts list every period up to a year ahead and state the highest and lowest
    explicitly. Lesson for the thesis: verifying numbers is not enough; the facts given to the LLM must be complete
    for the question asked.
  - The forecast chart did not name the forecast column or its unit; it now shows the column, the unit when the file
    states one (the ASK electricity file's title says MWH) and the file title as the data source.
  - With the local planner (gemma3:4b) the same day, "which 3 months of 2027 have the highest consumption" became a
    regression predicting total consumption from its own parts (households, commerce, industry): target leakage, 95%
    "importance" for households and nothing about 2027. In the comparison runs gemma3:4b refused almost none of the
    unanswerable questions. Decision: both roles moved to Ollama Cloud (gemma4:31b), which planned a forecast.
  - **Even with complete facts the LLM mis-ranked:** asked for the top 3 months, gemma4:31b named January, December
    and November, but March and February were higher than November. The number guard cannot catch this (all numbers
    were real). Fix: the facts carry the periods already ranked by value, after which the answer was correct. Strong
    evidence for the core rule that the LLM never computes, and ranking is computation.

- **Scoring the training file (2026-10-16).** Users wanted churn probabilities for their own customers without a
  second upload, so the prediction page can now score the analysis' own file. These rows were seen in training, so
  their results look better than on new data; the page says so and recommends a fresh file for a fair list. Point
  for the thesis: in-sample vs out-of-sample results, and why the reported metrics come only from the held-out split.
- AutoML on a CPU laptop: one multiclass trial took 6-28 s, so short time budgets can end before any model
  finishes; the app reports this as a clear "training time ran out" error.
- LLM output varies between runs; single-run results are not reliable (16 vs 17/19 on identical questions).
- Small models need defensive parsing: code fences around JSON, quotes around column names.

## Chapter 7: future work (Puna në të ardhmen)

1. **Login and per-organization data (tenancy).** Hybrid model:
   - Default: one shared database, every row tagged with a `TenantId`. The tenant is an organization, not a single
     user, so employees share datasets; users belong to an organization with roles. Filtering through EF Core
     global query filters (not by hand), PostgreSQL row-level security as a second layer, storage keys prefixed per
     tenant, and the tenant id carried into background jobs. The `UserId` columns already exist.
   - Paid option: a dedicated database per customer, chosen through a tenant catalog (tenant to connection string).
     Feasible without a rewrite because all data access goes through `IDbContextFactory`. Can be paired with a
     local or dedicated LLM so nothing leaves the customer's environment, which turns the local vs cloud finding
     into a product feature.
2. **API keys per organization** (needs step 1 first; an API without login would expose every dataset).
3. **Read-only results API for BI tools:** forecasts, metrics, factors and predictions as JSON or CSV, readable by
   the Power BI "Web" connector with an API key header (also Excel, Tableau, Looker Studio). Makes DataCast a
   forecasting engine behind the dashboards a company already uses. Do not connect BI tools straight to the
   database: it ties reports to internal tables and bypasses tenant separation. Optional defense demo: a
   localhost-only `GET /api/analyses/{id}/forecast`, about half a day of work.
4. **Data connectors instead of CSV upload:** scheduled pulls from databases, accounting software or Google Sheets,
   so forecasts refresh automatically.
5. **Scheduled refresh and alerts:** retrain and re-forecast when new data arrives (e.g. monthly), and alert when a
   forecast drops sharply.
6. **What-if scenarios:** change one input (e.g. contract type) and see how the prediction moves.
7. **Explaining single predictions:** why this particular customer is likely to leave, not only which factors matter
   overall.
8. **Shareable read-only report links** for an accountant or manager without an account.
9. **Expert mode:** rerun an analysis with a chosen algorithm to compare outputs side by side (the leaderboard
   already shows the validation scores of all algorithms tried).
10. **AI model switch per organization:** local AI (private, offline, slower) or cloud AI (faster, better Albanian),
   the local vs cloud trade-off as a setting; local only on capable hardware or in the isolated paid tier.
11. **Model monitoring:** detect when new data no longer looks like the training data and suggest retraining.
12. Also: billing and usage limits, audit logs, multivariate forecasting (SSA forecasts one variable), and the cuts
   from SESSION-CONTEXT section 3: clustering, anomaly detection, "chat with your data", deep learning, very large
   files.
13. QuestPDF's Community licence is free below 1M USD annual revenue; a paid licence is needed before selling to
   larger companies.

Draft paragraph for the tenancy item, to edit:

> **Ndarja e të dhënave sipas klientëve (multi-tenancy).** Versioni aktual i platformës është menduar për një
> përdorues. Për përdorim në prodhim, hapi i parë është shtimi i autentikimit (ASP.NET Core Identity) dhe ndarja e
> të dhënave sipas organizatës, në të njëjtën bazë të dhënash. Themeli për këtë ekziston tashmë, sepse tabelat
> kryesore ruajnë identifikuesin e pronarit. Filtrimi do të zbatohet automatikisht përmes filtrave globalë të EF
> Core dhe do të përforcohet me *Row-Level Security* në PostgreSQL, ndërsa skedarët dhe modelet e trajnuara do të
> ruhen në dosje të veçanta për çdo organizatë. Për klientët me kërkesa më të larta për privatësi, si bankat apo
> institucionet shëndetësore, platforma mund të ofrojë një bazë të dhënash të izoluar dhe një model gjuhësor lokal,
> si shërbim me pagesë shtesë. Kjo është e mundur pa ndryshime të mëdha në arkitekturë, sepse qasja në të dhëna
> kalon gjithmonë përmes `IDbContextFactory`.

## Planned before the defense

**Status 2026-10-20:** the Kosovo case study and the usability study are skipped unless the mentor asks for them as
mandatory. Without the usability study, keep the social value framed as potential (as above).

- **Kosovo case study** (Chapter 5 subsection, not UI): how DataCast handles real ASK statistics files (title rows,
  wide period tables, footnotes) and the Kosovo trade and electricity forecasts, in `evaluation/kosovo-case-study.md`.
- **Alpha testing / usability study** (real users, Chapter 5): 5-8 non-technical participants, three tasks (upload a
  file, ask a question, explain the result in their own words), then the SUS questionnaire (System Usability Scale,
  score out of 100; Albanian versions exist). Needs public hosting:
  - Not Vercel (serverless, no persistent connections). A small virtual server with the same Docker Compose setup,
    e.g. Hetzner at about 4-8 EUR a month, or free student credits (GitHub Student Developer Pack, Azure for
    Students). Avoid free ARM servers: some ML.NET trainers do not support ARM.
  - Both LLM roles on Ollama Cloud there; a small server is too slow for local models.
  - Separate testers by an anonymous per-browser id in a cookie, written into the existing `UserId` columns and
    filtered automatically. This is tenancy step 1 with a cookie instead of a login; login later only changes where
    the id comes from.
  - Protect with a shared access code sent with the link, upload size limits, automatic deletion of test data after
    a few weeks, and a note not to upload personal data.
- **Figures and diagrams** for Chapter 4 (architecture, agent flow, UI screenshots in Albanian), made while writing.
- **User manual** as an appendix (*Shtojca: Udhëzuesi i përdorimit*), a few pages of annotated screenshots; check the
  faculty's guidelines. Doubles as the onboarding guide for alpha testers.

## Writing the document

- Agreed approach (SESSION-CONTEXT section 12): Claude drafts from real results and notes; the user reviews, edits
  and learns it for the defense. Disclose AI use in the methodology or preface; no detector-evasion.
- Nothing blocks drafting (2026-10-20): agent-plans is rerun, the blind review is not needed while the local vs
  cloud section is deferred, and the Kosovo case study and usability study are skipped unless the mentor requires
  them.
