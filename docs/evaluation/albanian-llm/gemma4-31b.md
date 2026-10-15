# Albanian output test: `gemma4:31b`

Run 2026-10-15 11:17 by `tools/DataCast.Evaluation albanian-llm`, on https://ollama.com.
The real DataCast agent is used: the model only sees the dataset profile (names, types, summary statistics),
never rows; plans go through the app's validator with one retry; summaries are checked for invented numbers.

## 1. Suggested business questions

Time: 3.0 s.

```text
1. A mund të bëjmë një parashikimi për 'Churn' bazuar në 'Contract' dhe 'MonthlyCharges'?
   Kjo ndihmon biznesin të identifikojë klientët që kanë gjasa të largohen dhe të krijojë oferta për t'i mbajtur ata.
2. Cila është rëndësia e veçorive si 'InternetService' dhe 'TechSupport' në parashikimin e 'Churn'?
   Kjo ndihmon në kuptimin se cilat shërbime teknike ndikojnë më shumë në largimin e klientëve.
3. A mund të parashikojmë 'Churn' duke analizuar 'tenure' dhe 'PaymentMethod'?
   Kjo ndihmon në përcaktimin nëse kohëzgjatja e kontratës dhe mënyra e pagesës ndikojnë në besnikërinë e klientit.
4. Si ndikon 'SeniorCitizen' dhe 'Dependents' në parashikimin e 'Churn'?
   Kjo ndihmon biznesin të kuptojë nëse grupet demografike të ndryshme kanë sjellje të ndryshme në lidhje me largimin e klientëve.
```

## 2. Plan for "Cilët klientë ka gjasa të largohen?"

Time: 1.4 s.

```text
Task: BinaryClassification
Target: Churn
Features: gender, SeniorCitizen, Partner, Dependents, tenure, PhoneService, MultipleLines, InternetService, OnlineSecurity, OnlineBackup, DeviceProtection, TechSupport, StreamingTV, StreamingMovies, Contract, PaperlessBilling, PaymentMethod, MonthlyCharges, TotalCharges
Reasoning: Ky është një problem i klasifikimit binar sepse variabla e synuar "Churn" ka vetëm dy vlera: po ose jo.
```

**Plan check:** valid after 1 attempt(s); identifier excluded: True.

## 3. Explanation of the churn results

Time: 1.9 s.

```text
Ky modeli mund të bëjë parashikimin nëse një klienti do të largohet ("Churn"). Saktësia e modelit është 81.3%, gjë që është më e lartë se baseline-i i thjeshtë prej 74.2%. Rëndësia e veçorive tregon se faktorët që ndikojnë më shumë janë "Contract" 40%, "tenure" 19%, "InternetService" 14% dhe "TechSupport" 6%. Ky model është testuar në një grup i të dhënave me 1409 rreshta që modeli nuk i kishte parë më parë. Si hap praktik, ju sugjerojmë të rishikoni ofertat e "Contract" për të reduktuar largimi i klientëve.
```

**Number check:** every number comes from the given results.

## Native speaker review

Grammar and spelling (1-5): 

Natural for a business owner (1-5): 

Correct ML terms (1-5): 

Notes: 
