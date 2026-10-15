# Agent plan evaluation: `gemma3:4b`

Generated 2026-10-15 by `tools/DataCast.Evaluation agent-plans`, local model on CPU.
Each business question (in Albanian) goes through the real agent: the model sees only the dataset profile, its JSON plan is
normalized and validated against the profile, with one retry on rejection. A plan is correct when the task type, the target
column and, for forecasts, the date column match the expected answer.

| Measure | Result |
|---|---|
| Valid plan (after at most one retry) | 17/19 (89%) |
| Valid on the first try | 17/19 (89%) |
| Correct task type | 17/19 (89%) |
| Correct target column | 16/19 (84%) |
| Fully correct plan | 16/19 (84%) |
| Average time per question | 33 s |

| Dataset | Question | Expected | Task | Target | Outcome | Seconds |
|---|---|---|---|---|---|---|
| telco-customer-churn | Cilët klientë ka gjasa të largohen? | BinaryClassification: Churn | BinaryClassification | Churn | correct (1 attempt(s)) | 21 |
| telco-customer-churn | Sa do të paguajë një klient në muaj? | Regression: MonthlyCharges | Regression | MonthlyCharges | correct (1 attempt(s)) | 30 |
| telco-customer-churn | Cilën metodë pagese ka gjasa të zgjedhë një klient? | MulticlassClassification: PaymentMethod | - | - | no plan: Agent.PlanRejected | 47 |
| bank-marketing | Cilët klientë do ta pranojnë depozitën me afat? | BinaryClassification: y | - | - | no plan: Agent.PlanRejected | 60 |
| bank-marketing | Sa do të zgjasë telefonata me klientin? | Regression: duration | Regression | duration | correct (1 attempt(s)) | 30 |
| credit-card-default | Cilët klientë nuk do ta paguajnë kredinë muajin e ardhshëm? | BinaryClassification: default payment next month | BinaryClassification | default payment next month | correct (1 attempt(s)) | 55 |
| credit-card-default | Sa limit krediti duhet t'i japim një klienti? | Regression: LIMIT_BAL | Regression | LIMIT_BAL | correct (1 attempt(s)) | 36 |
| california-housing | Sa kushton një shtëpi në një zonë të caktuar? | Regression: median_house_value | Regression | median_house_value | correct (1 attempt(s)) | 37 |
| california-housing | Sa afër oqeanit ndodhet një zonë? | MulticlassClassification: ocean_proximity | MulticlassClassification | ocean_proximity | correct (1 attempt(s)) | 29 |
| wine-quality-red | Çfarë cilësie do të ketë vera? | Regression / MulticlassClassification: quality | MulticlassClassification | quality | correct (1 attempt(s)) | 32 |
| wine-quality-red | Sa alkool do të ketë vera? | Regression: alcohol | Regression | alcohol | correct (1 attempt(s)) | 27 |
| concrete-strength | Sa i fortë do të jetë betoni? | Regression: Concrete compressive strength | Regression | Concrete compressive strength(MPa, megapascals) | correct (1 attempt(s)) | 40 |
| airline-passengers | Sa pasagjerë do të kemi në 12 muajt e ardhshëm? | Forecasting: Passengers | Forecasting | Passengers | correct (1 attempt(s)) | 19 |
| monthly-car-sales | Sa vetura do të shesim vitin e ardhshëm? | Forecasting: Sales | Forecasting | Sales | correct (1 attempt(s)) | 18 |
| champagne-sales-kosovo-format | Parashiko shitjet për 6 muajt e ardhshëm. | Forecasting: Shitjet (EUR) | Forecasting | Shitjet (EUR) | correct (1 attempt(s)) | 19 |
| kosovo-trade-monthly | Si do të ecin eksportet e Kosovës vitin e ardhshëm? | Forecasting: 2 Eksportet (FOB) | Forecasting | 2 Eksportet (FOB) | correct (1 attempt(s)) | 27 |
| kosovo-trade-monthly | Sa do të importojë Kosova në tre muajt e ardhshëm? | Forecasting: 3 Importet (CIF) | Forecasting | 3 Importet (CIF) | correct (1 attempt(s)) | 24 |
| kosovo-electricity-monthly | Sa energji elektrike do të konsumohet në muajt e ardhshëm? | Forecasting: Konsumi i energjisë Elektrike | Forecasting | Energjia Elektrike bruto në Dispozicion (x) | wrong (1 attempt(s)) | 43 |
| daily-female-births | Sa lindje do të ketë në 30 ditët e ardhshme? | Forecasting: Births | Forecasting | Births | correct (1 attempt(s)) | 22 |

## Error analysis

- **Cilën metodë pagese ka gjasa të zgjedhë një klient?**: Plan attempt 1 rejected: A category prediction needs a column with 3 to 100 values.
- **Cilën metodë pagese ka gjasa të zgjedhë një klient?**: Plan attempt 2 rejected: A category prediction needs a column with 3 to 100 values.
- **Cilët klientë do ta pranojnë depozitën me afat?**: Plan attempt 1 rejected: Predicting an amount needs a numeric column.
- **Cilët klientë do ta pranojnë depozitën me afat?**: Plan attempt 2 rejected: Predicting an amount needs a numeric column.
- **Sa energji elektrike do të konsumohet në muajt e ardhshëm?**: chose `Energjia Elektrike bruto në Dispozicion` (Forecasting). Model's reasoning: "Ne do të përdorim një model parashkimi në kohë për të parashykuar konsumin e energjisë elektrike me bazë mujore, duke marrë parasysh trendet historike dhe faktorët lidhur me prodhimin dhe konsumin."
