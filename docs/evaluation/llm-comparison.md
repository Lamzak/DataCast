# Local vs cloud LLM in the DataCast agent

Generated 2026-10-15 by `tools/DataCast.Evaluation llm-comparison 3`. Every model runs inside the real agent
with the same prompts, plan normalizer, validator (one retry) and number guard. It sees only the dataset profile, never rows.
Each model answered the 19 Albanian business questions of the agent-plan evaluation, suggested questions for the
Telco dataset and explained the Telco churn results, 3 times, because LLM output varies between runs. Values are the
mean over the runs, with the range in brackets. The raw results are in `llm-comparison.json`. Language scores come from a
blind review of the texts from these same runs (`llm-review/review-sheet.md`).

| Model | Where it runs |
|---|---|
| `gemma3:4b` | Local Ollama in Docker, 12 logical CPUs, no GPU |
| `gemma4:31b` | Ollama Cloud (https://ollama.com) |

## Planning: business question to ML task

| Measure | `gemma3:4b` | `gemma4:31b` |
|---|---|---|
| Fully correct plan | 18/19, 95% | 19/19, 100% |
| Correct task type | 19/19, 100% | 19/19, 100% |
| Correct target column | 18/19, 95% | 19/19, 100% |
| Valid plan (at most one retry) | 19/19, 100% | 19/19, 100% |
| Valid on the first try | 19/19, 100% | 19/19, 100% |
| Questions right in every run | 18/19 | 19/19 |
| Time per question | 29.9 s (max 61.1 s) | 1.3 s (max 7.0 s) |

## Writing: suggestions and summaries

| Measure | `gemma3:4b` | `gemma4:31b` |
|---|---|---|
| Suggested questions readable | 3/3 | 3/3 |
| Time for suggestions | 52.8 s (max 54.3 s) | 2.2 s (max 2.8 s) |
| Summary written | 3/3 | 3/3 |
| Summaries with an invented number | 0/3 | 0/3 |
| Time for a summary | 37.7 s (max 40.4 s) | 1.4 s (max 1.5 s) |
| Grammar and spelling (blind native speaker review, 1-5) | pending | pending |
| Natural for a business owner (blind native speaker review, 1-5) | pending | pending |
| Correct ML terms (blind native speaker review, 1-5) | pending | pending |

## Safeguards: how often the deterministic layer stepped in

| Measure | `gemma3:4b` | `gemma4:31b` |
|---|---|---|
| Plans rejected by the validator | 0 per run | 0 per run |
| Task types corrected from the target column | 1 per run | 0 per run |
| Invented numbers flagged in summaries | 0 per run | 0 per run |

## Per question

Runs in which the plan was fully correct.

| Dataset | Question | `gemma3:4b` | `gemma4:31b` |
|---|---|---|---|
| telco-customer-churn | Cilët klientë ka gjasa të largohen? | 3/3 | 3/3 |
| telco-customer-churn | Sa do të paguajë një klient në muaj? | 3/3 | 3/3 |
| telco-customer-churn | Cilën metodë pagese ka gjasa të zgjedhë një klient? | 3/3 | 3/3 |
| bank-marketing | Cilët klientë do ta pranojnë depozitën me afat? | 3/3 | 3/3 |
| bank-marketing | Sa do të zgjasë telefonata me klientin? | 3/3 | 3/3 |
| credit-card-default | Cilët klientë nuk do ta paguajnë kredinë muajin e ardhshëm? | 3/3 | 3/3 |
| credit-card-default | Sa limit krediti duhet t'i japim një klienti? | 3/3 | 3/3 |
| california-housing | Sa kushton një shtëpi në një zonë të caktuar? | 3/3 | 3/3 |
| california-housing | Sa afër oqeanit ndodhet një zonë? | 3/3 | 3/3 |
| wine-quality-red | Çfarë cilësie do të ketë vera? | 3/3 | 3/3 |
| wine-quality-red | Sa alkool do të ketë vera? | 3/3 | 3/3 |
| concrete-strength | Sa i fortë do të jetë betoni? | 3/3 | 3/3 |
| airline-passengers | Sa pasagjerë do të kemi në 12 muajt e ardhshëm? | 3/3 | 3/3 |
| monthly-car-sales | Sa vetura do të shesim vitin e ardhshëm? | 3/3 | 3/3 |
| champagne-sales-kosovo-format | Parashiko shitjet për 6 muajt e ardhshëm. | 3/3 | 3/3 |
| kosovo-trade-monthly | Si do të ecin eksportet e Kosovës vitin e ardhshëm? | 3/3 | 3/3 |
| kosovo-trade-monthly | Sa do të importojë Kosova në tre muajt e ardhshëm? | 3/3 | 3/3 |
| kosovo-electricity-monthly | Sa energji elektrike do të konsumohet në muajt e ardhshëm? | 0/3 | 3/3 |
| daily-female-births | Sa lindje do të ketë në 30 ditët e ardhshme? | 3/3 | 3/3 |

## Trade-offs beyond the numbers

| | Local model | Cloud model |
|---|---|---|
| Data leaving the machine | None | Dataset profile: column names and summary statistics (never rows) |
| Internet | Not needed | Needed for every call |
| Hardware | Needs memory and ideally a GPU; slow on a CPU-only laptop | None beyond a browser |
| Cost | Hardware and electricity, then free | Free tier with usage limits; paid beyond it |
| Reproducibility | Fixed model weights | Provider can update or retire a model |
| Access | Download once | Account sign-up (phone verification rejected a Kosovo +383 number) |
| Vendor | Independent | Tied to the provider's terms and catalogue |

## Limitations

- The comparison mixes two factors: model size (4B vs 31B parameters) and hardware (CPU laptop vs cloud servers).
  Quality differences come mainly from size, speed differences mainly from hardware; a local GPU workstation can run
  open-weight models such as gemma4:31b too.
- 19 questions on 9 public datasets and 3 runs per model: enough to compare these models in this platform,
  not to rank LLMs in general.
- Language quality is judged by one native speaker on one dataset.
- Cloud timings include the network and depend on the provider's load at the time of the run.
