# Thesis writing – context for new sessions

Start here when a session works on the thesis document (not the code). Last updated 2026-10-20.

Related files:
- [SESSION-CONTEXT.md](SESSION-CONTEXT.md) – original plan: scope, research question, tech stack, chapter list.
  Its "Next step: first build session" section is outdated; the app is built.
- [thesis-notes.md](thesis-notes.md) – decisions, findings and framing per chapter (the main input for drafting).
- [thesis-sources.md](thesis-sources.md) – sources in Harvard style, grouped by chapter, with verification status.
- [evaluation/](evaluation/) – measured results (prediction, forecasting, agent plans, LLM comparison).

## 1. What has been done

**The platform (DataCast)** is built and working: upload CSV/Excel, profiling, an LLM agent that plans (validated
JSON plan, user confirmation, refusal of unanswerable questions), ML.NET AutoML prediction, SSA / seasonal naive
forecasting chosen on validation, descriptions (totals, rankings) computed in C#, Albanian summaries checked by the
number guard, charts that mark the answer, PDF export, scoring new files. Two app sections: Analizat (descriptive) and
Parashikimet (predictive). About 85 commits; see `git log`.

**Evaluation results** (in `evaluation/`, summarised in thesis-notes "Chapter 5"):
- Prediction: AutoML beats the naive baseline in 10/10 cases.
- Forecasting: 10.6% average MAPE with the validation choice vs 13.0% SSA alone and 11.1% seasonal naive.
- Agent planning: gemma4:31b 19/19 (23/23 with description questions), 4/4 refusals, 0 false refusals;
  gemma3:4b 15–18/19.
- Local vs cloud LLM comparison measured, but deferred from the thesis on 2026-10-20 (blind review not filled).

**Writing preparation (2026-10-20):**
- Template received: `ArtaAjvazi.docx` (Downloads), a Bachelor thesis from the same department. Structure and
  citation style taken from it (see section 3).
- Skills searched for academic writing (section 5).
- First source list compiled: `thesis-sources.md`, about 35 sources, most checked online.

## 2. What has been noted (decisions to keep)

- The thesis is written in Albanian; Claude drafts from real results and notes, the user reviews, edits and learns
  it for the defense. AI use is disclosed in the methodology or preface; no AI-detector evasion.
- Contributions (thesis-notes): (1) safe LLM pattern – the LLM plans and explains, code computes, including ranking;
  (2) Albanian as a low-resource language (not a measured quality claim, the blind review is deferred); (3) honest ML
  with baselines and warnings; (4) Kosovo case study, deferred unless the mentor requires it.
- Related work must treat Power BI fairly: layers, not rivals.
- The local vs cloud comparison is deferred; only a short justification of the cloud model goes in.
- Citation style: Harvard (Cite Them Right) as in the template: `(Microsoft, 2026a)`, reference entries ending with
  `Available at: URL (Accessed: date).`
- Only cite a source after reading at least its abstract and the part cited.

## 3. Thesis structure (template mapped to this thesis)

Front matter as in the template: title page (Departamenti i Shkencave Kompjuterike, level: Master), Abstrakt (and
Abstract in English if required), Deklarata e origjinalitetit, Mirënjohje, Përmbajtja, Lista e figurave, Lista e
tabelave, Fjalori i termave.

| Template chapter | This thesis |
|---|---|
| 1. Hyrje | Problem, goal, research question, contributions (*Kontributi i punimit*), structure of the thesis |
| 2. Shqyrtimi i literaturës | 2.1 Analitika e biznesit (nivelet) · 2.2 ML dhe AutoML · 2.3 Parashikimi i serive kohore (SSA, baseline) · 2.4 ML.NET dhe .NET · 2.5 LLM dhe agjentët për analizë të të dhënave · 2.6 Shqipja si gjuhë me burime të pakta · 2.7 Privatësia · 2.8 Sistemet ekzistuese (Power BI, LIDA, Data Interpreter) · 2.9 Përmbledhje |
| 3. Definimi i problemit | Non-technical users, no data scientist, LLM errors with numbers, Albanian |
| 4. Metodologjia | Design science approach, architecture choice, evaluation protocol (datasets, baselines, expected plans per question), AI-use disclosure |
| 5. Analiza dhe zhvillimi | Requirements, architecture, data model, agent (plan, validator, guard), ML pipeline, forecasting, UI screens, testing |
| 6. Rezultatet dhe diskutimi | Prediction, forecasting, agent, answering the research question, limitations (local vs cloud, Kosovo case study, usability only if revisited or required) |
| 7. Konkluzione dhe rekomandime | Contributions met, future work (thesis-notes Chapter 7) |
| 8. Referencat | From thesis-sources.md |
| Shtojca | User manual, evaluation questions |

## 4. What has to be done

Before writing (settled 2026-10-20, nothing blocks drafting):
1. Done: `agent-plans` rerun with the current prompt; gemma4:31b still 23/23, 4/4 refusals, 0 false refusals.
2. Deferred: the local vs cloud section and its blind review. Chapter 4 keeps one paragraph justifying the cloud
   model (see thesis-notes "Side finding"). Revisit only to add content once drafted.
3. Skipped unless the mentor requires it: Kosovo case study (`evaluation/kosovo-case-study.md`).
4. Skipped unless the mentor requires it: usability study (5–8 users, SUS); see thesis-notes "Planned before the
   defense".

Writing:
5. Check the faculty's rules: Master template, word/page limit, required Abstract in English, AI policy, whether
   the reference list must name all authors.
6. Read and verify every "K" source in thesis-sources.md; fill "Still to find" (ASK tables, SME digitalisation,
   citizen data scientist).
7. Draft in this order: Chapter 2 (sources ready) → 4 → 5 → 6 → 3 → 1 → 7 → Abstrakt.
8. Figures: architecture diagram, agent flow, Albanian UI screenshots, result tables and charts.
9. Reference list, table of contents, list of figures; final Albanian language check.
10. Defense: slides, demo video backup, mock defense.

## 5. Skills that can help (searched 2026-10-20, not installed)

From `npx skills find`. Third-party; read a skill before installing. None targets Harvard referencing well.

| Skill | Installs | Use |
|---|---|---|
| `imbad0202/academic-research-skills@academic-paper` | 10.6K | Structuring and drafting academic papers |
| `affaan-m/ecc@literature-review` | 6.4K | Literature review workflow |
| `yuan1z0825/nature-skills@nature-academic-search` | 14.8K | Finding academic sources |
| `yuan1z0825/nature-skills@nature-citation` | 15.2K | Citation handling (Nature style; adapt to Harvard) |
| `yuan1z0825/nature-skills@nature-polishing` | 17K | Polishing academic English (the abstract) |
| `affaan-m/ecc@scholar-evaluation` | 5.8K | Judging source quality |

Install one with `npx skills add <owner/repo@skill> -g -y`. Built-in alternatives already available: `docx` (write
the thesis as Word using the template), `deep-research` (wider literature search).
