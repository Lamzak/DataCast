# Agent plan evaluation: `gemma3:4b`

Generated 2026-10-15 by `tools/DataCast.Evaluation agent-plans`, local model on CPU.
Each business question (in Albanian) goes through the real agent: the model sees only the dataset profile, its JSON plan is
normalized and validated against the profile, with one retry on rejection. A plan is correct when the task type, the target
column and, for forecasts, the date column match the expected answer.

| Measure | Result |
|---|---|
| Valid plan (after at most one retry) | 18/19 (95%) |
| Valid on the first try | 18/19 (95%) |
| Correct task type | 18/19 (95%) |
| Correct target column | 17/19 (89%) |
| Fully correct plan | 17/19 (89%) |
| Average time per question | 67 s |

| Dataset | Question | Expected | Task | Target | Outcome | Seconds |
|---|---|---|---|---|---|---|
| telco-customer-churn | Cilët klientë ka gjasa të largohen? | BinaryClassification: Churn | BinaryClassification | Churn | correct (1 attempt(s)) | 85 |
| telco-customer-churn | Sa do të paguajë një klient në muaj? | Regression: MonthlyCharges | Regression | MonthlyCharges | correct (1 attempt(s)) | 40 |
| telco-customer-churn | Cilën metodë pagese ka gjasa të zgjedhë një klient? | MulticlassClassification: PaymentMethod | MulticlassClassification | PaymentMethod | correct (1 attempt(s)) | 50 |
| bank-marketing | Cilët klientë do ta pranojnë depozitën me afat? | BinaryClassification: y | - | - | no plan: Agent.PlanRejected | 86 |
| bank-marketing | Sa do të zgjasë telefonata me klientin? | Regression: duration | Regression | duration | correct (1 attempt(s)) | 39 |
| credit-card-default | Cilët klientë nuk do ta paguajnë kredinë muajin e ardhshëm? | BinaryClassification: default payment next month | BinaryClassification | default payment next month | correct (1 attempt(s)) | 70 |
| credit-card-default | Sa limit krediti duhet t'i japim një klienti? | Regression: LIMIT_BAL | Regression | LIMIT_BAL | correct (1 attempt(s)) | 67 |
| california-housing | Sa kushton një shtëpi në një zonë të caktuar? | Regression: median_house_value | Regression | median_house_value | correct (1 attempt(s)) | 49 |
| california-housing | Sa afër oqeanit ndodhet një zonë? | MulticlassClassification: ocean_proximity | MulticlassClassification | ocean_proximity | correct (1 attempt(s)) | 39 |
| wine-quality-red | Çfarë cilësie do të ketë vera? | Regression / MulticlassClassification: quality | MulticlassClassification | quality | correct (1 attempt(s)) | 44 |
| wine-quality-red | Sa alkool do të ketë vera? | Regression: alcohol | Regression | alcohol | correct (1 attempt(s)) | 33 |
| concrete-strength | Sa i fortë do të jetë betoni? | Regression: Concrete compressive strength | Regression | Concrete compressive strength(MPa, megapascals) | correct (1 attempt(s)) | 468 |
| airline-passengers | Sa pasagjerë do të kemi në 12 muajt e ardhshëm? | Forecasting: Passengers | Forecasting | Passengers | correct (1 attempt(s)) | 60 |
| monthly-car-sales | Sa vetura do të shesim vitin e ardhshëm? | Forecasting: Sales | Forecasting | Sales | correct (1 attempt(s)) | 17 |
| champagne-sales-kosovo-format | Parashiko shitjet për 6 muajt e ardhshëm. | Forecasting: Shitjet (EUR) | Forecasting | Shitjet (EUR) | correct (1 attempt(s)) | 18 |
| kosovo-trade-monthly | Si do të ecin eksportet e Kosovës vitin e ardhshëm? | Forecasting: 2 Eksportet (FOB) | Forecasting | 2 Eksportet (FOB) | correct (1 attempt(s)) | 26 |
| kosovo-trade-monthly | Sa do të importojë Kosova në tre muajt e ardhshëm? | Forecasting: 3 Importet (CIF) | Forecasting | 3 Importet (CIF) | correct (1 attempt(s)) | 25 |
| kosovo-electricity-monthly | Sa energji elektrike do të konsumohet në muajt e ardhshëm? | Forecasting: Konsumi i energjisë Elektrike | Forecasting | Energjia Elektrike bruto në Dispozicion (x) | wrong (1 attempt(s)) | 43 |
| daily-female-births | Sa lindje do të ketë në 30 ditët e ardhshme? | Forecasting: Births | Forecasting | Births | correct (1 attempt(s)) | 23 |
