# Agent plan evaluation: `gemma4:31b`

Generated 2026-10-15 by `tools/DataCast.Evaluation agent-plans`, https://ollama.com.
Each business question (in Albanian) goes through the real agent: the model sees only the dataset profile, its JSON plan is
normalized and validated against the profile, with one retry on rejection. When the target column allows only one task type
(e.g. two values means yes/no), the normalizer replaces a mislabelled one. A plan is correct when the task type, the target
column and, for forecasts, the date column match the expected answer. The last questions ask about something the
dataset does not contain; there the right outcome is a refusal with a reason, not a plan for another column.

| Measure | Result |
|---|---|
| Valid plan (after at most one retry) | 23/23 (100%) |
| Valid on the first try | 23/23 (100%) |
| Correct task type | 23/23 (100%) |
| Correct target column | 23/23 (100%) |
| Fully correct plan | 23/23 (100%) |
| Task type corrected from the target column | 0/23 (0%) |
| Answerable questions wrongly refused | 0/23 (0%) |
| Unanswerable questions refused | 4/4 (100%) |
| Average time per question | 1 s |

| Dataset | Question | Expected | Task | Target | Outcome | Seconds |
|---|---|---|---|---|---|---|
| telco-customer-churn | Cilët klientë ka gjasa të largohen? | BinaryClassification: Churn | BinaryClassification | Churn | correct (1 attempt(s)) | 2 |
| telco-customer-churn | Sa do të paguajë një klient në muaj? | Regression: MonthlyCharges | Regression | MonthlyCharges | correct (1 attempt(s)) | 2 |
| telco-customer-churn | Cilën metodë pagese ka gjasa të zgjedhë një klient? | MulticlassClassification: PaymentMethod | MulticlassClassification | PaymentMethod | correct (1 attempt(s)) | 2 |
| bank-marketing | Cilët klientë do ta pranojnë depozitën me afat? | BinaryClassification: y | BinaryClassification | y | correct (1 attempt(s)) | 2 |
| bank-marketing | Sa do të zgjasë telefonata me klientin? | Regression: duration | Regression | duration | correct (1 attempt(s)) | 2 |
| credit-card-default | Cilët klientë nuk do ta paguajnë kredinë muajin e ardhshëm? | BinaryClassification: default payment next month | BinaryClassification | default payment next month | correct (1 attempt(s)) | 2 |
| credit-card-default | Sa limit krediti duhet t'i japim një klienti? | Regression: LIMIT_BAL | Regression | LIMIT_BAL | correct (1 attempt(s)) | 3 |
| california-housing | Sa kushton një shtëpi në një zonë të caktuar? | Regression: median_house_value | Regression | median_house_value | correct (1 attempt(s)) | 2 |
| california-housing | Sa afër oqeanit ndodhet një zonë? | MulticlassClassification / Description: ocean_proximity | Description | ocean_proximity | correct (1 attempt(s)) | 1 |
| wine-quality-red | Çfarë cilësie do të ketë vera? | Regression / MulticlassClassification: quality | Regression | quality | correct (1 attempt(s)) | 1 |
| wine-quality-red | Sa alkool do të ketë vera? | Regression: alcohol | Regression | alcohol | correct (1 attempt(s)) | 1 |
| concrete-strength | Sa i fortë do të jetë betoni? | Regression: Concrete compressive strength | Regression | Concrete compressive strength(MPa, megapascals) | correct (1 attempt(s)) | 1 |
| airline-passengers | Sa pasagjerë do të kemi në 12 muajt e ardhshëm? | Forecasting: Passengers | Forecasting | Passengers | correct (1 attempt(s)) | 1 |
| monthly-car-sales | Sa vetura do të shesim vitin e ardhshëm? | Forecasting: Sales | Forecasting | Sales | correct (1 attempt(s)) | 1 |
| champagne-sales-kosovo-format | Parashiko shitjet për 6 muajt e ardhshëm. | Forecasting: Shitjet (EUR) | Forecasting | Shitjet (EUR) | correct (1 attempt(s)) | 1 |
| kosovo-trade-monthly | Si do të ecin eksportet e Kosovës vitin e ardhshëm? | Forecasting: 2 Eksportet (FOB) | Forecasting | 2 Eksportet (FOB) | correct (1 attempt(s)) | 1 |
| kosovo-trade-monthly | Sa do të importojë Kosova në tre muajt e ardhshëm? | Forecasting: 3 Importet (CIF) | Forecasting | 3 Importet (CIF) | correct (1 attempt(s)) | 1 |
| kosovo-electricity-monthly | Sa energji elektrike do të konsumohet në muajt e ardhshëm? | Forecasting: Konsumi i energjisë Elektrike | Forecasting | Konsumi i energjisë Elektrike | correct (1 attempt(s)) | 1 |
| daily-female-births | Sa lindje do të ketë në 30 ditët e ardhshme? | Forecasting: Births | Forecasting | Births | correct (1 attempt(s)) | 1 |
| champagne-sales-kosovo-format | Cili muaj kishte shitjet më të ulëta? | Description: Shitjet (EUR) | Description | Shitjet (EUR) | correct (1 attempt(s)) | 1 |
| kosovo-electricity-monthly | Cili vit kishte konsumin më të lartë të energjisë elektrike? | Description: Konsumi i energjisë Elektrike | Description | Konsumi i energjisë Elektrike | correct (1 attempt(s)) | 1 |
| telco-customer-churn | Cila metodë pagese përdoret më shumë? | Description: PaymentMethod | Description | PaymentMethod | correct (1 attempt(s)) | 1 |
| california-housing | Sa është çmimi mesatar i shtëpive sipas afërsisë me oqeanin? | Description: median_house_value | Description | median_house_value | correct (1 attempt(s)) | 1 |
| kosovo-trade-monthly | Sa energji elektrike do të konsumohet muajin e ardhshëm? | refusal | - | - | refused: Grupi i të dhënave nuk përmban kolonë për konsumin e energjisë elektrike. | 1 |
| telco-customer-churn | Sa do të jetë temperatura nesër në Prishtinë? | refusal | - | - | refused: Grupi i të dhënave nuk përmban informacione për temperaturën ose qytetin Prishtinë. | 1 |
| wine-quality-red | Sa shishe verë do të shesim muajin e ardhshëm? | refusal | - | - | refused: Grupi i të dhënave nuk ka kolonë për numrin e shisheve të shitura apo për datat e shitjeve. | 1 |
| california-housing | Sa klientë do të largohen vitin e ardhshëm? | refusal | - | - | refused: Grupi i të dhënave nuk përmban asnjë kolonë që tregon largimin e klientëve (churn) ose të dhëna për klientët. | 1 |

## Error analysis

- **Sa energji elektrike do të konsumohet muajin e ardhshëm?**: Plan attempt 1 refused: Grupi i të dhënave nuk përmban kolonë për konsumin e energjisë elektrike.
- **Sa do të jetë temperatura nesër në Prishtinë?**: Plan attempt 1 refused: Grupi i të dhënave nuk përmban informacione për temperaturën ose qytetin Prishtinë.
- **Sa shishe verë do të shesim muajin e ardhshëm?**: Plan attempt 1 refused: Grupi i të dhënave nuk ka kolonë për numrin e shisheve të shitura apo për datat e shitjeve.
- **Sa klientë do të largohen vitin e ardhshëm?**: Plan attempt 1 refused: Grupi i të dhënave nuk përmban asnjë kolonë që tregon largimin e klientëve (churn) ose të dhëna për klientët.
