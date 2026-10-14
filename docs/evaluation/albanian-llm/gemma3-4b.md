# Albanian output test: `gemma3:4b`

Run 2026-10-14 23:46 by `tools/DataCast.Evaluation albanian-llm`, locally on 12 logical CPUs, no GPU.
The real DataCast agent is used: the model only sees the dataset profile (names, types, summary statistics),
never rows; plans go through the app's validator with one retry; summaries are checked for invented numbers.

## 1. Suggested business questions

Time: 67.5 s.

```text
1. Cila është lidhja mes viteve të përdorimit (tenure) dhe largimit të klientëve (churn)?
   Mëson se sa kohë duhet të jetojë klienti në shërbim për të larguar, duke u ndihmuar të vendosni strategji për të rritur lojalizimin.
2. A ka ndonjë karakteristikë (feature) që ndikon më shumë në largimin e klientëve (churn)?
   Identifikon se cilat janë faktorët më të rëndësë që shkaklin largimin, duke u munduar të adresojë problemet kryesore.
3. A ka ndonjë ndryshim në largimin e klientëve (churn) sipas përmbledhjes mujore (MonthlyCharges)?
   E ndihmon të kuptosh nëse klientët me pagesa më të larta janë më të lirrë, duke mundësuar rregullimin e ofertave.
4. A ka ndryshime në largimin e klientëve (churn) sipas përmbledhjes totale (TotalCharges)?
   E ndihmon të kuptosh nëse klientët me pagesa totale më të larta janë më të lirrë, duke mundësuar rregullimin e ofertave.
```

## 2. Plan for "Cilët klientë ka gjasa të largohen?"

Time: 37.7 s.

```text
Task: BinaryClassification
Target: Churn
Features: gender, SeniorCitizen, Partner, Dependents, tenure, PhoneService, MultipleLines, InternetService, OnlineSecurity, OnlineBackup, DeviceProtection, TechSupport, StreamingTV, StreamingMovies, Contract, PaperlessBilling, PaymentMethod, MonthlyCharges, TotalCharges
Reasoning: Ne do të ndërtojmë një model që të zbulojë cilat karakteristika lidhen më së shumti me largimin e klientëve, duke shfrytëzuar informacionin e disponuar për secilin klient.
```

**Plan check:** valid after 1 attempt(s); identifier excluded: True.

## 3. Explanation of the churn results

Time: 42.3 s.

```text
Miku, ky model na ndihmon të identifikojmë klientët me rrezik të largimit, ose "churn".  Saktësia e tij është 81.3%, e cila është ndryshuar në krahasim me një bazë të thjeshtë pa përdorur inteligjencë artificiale, që kishte saktësi 74.2%.  Kjo do të thotë se modelit i shkon relativisht mirë, dhe shuron një "parashikimi" me vlerë 0.85 (nga skala 0 deri në 1).  Më të rëndësishmit janë faktorët "kontratë" (40%), "durimi i kontratës" (tenure) (19%), dhe "shërbimi internet" (InternetService) (14%).  Një hap tjetër është të shohim më detajlig klientët me rrezik të lartë, duke filluar me ata me "kontratë" më të gjatë.
```

**Number check:** every number comes from the given results.

## Native speaker review

Grammar and spelling (1-5): 

Natural for a business owner (1-5): 

Correct ML terms (1-5): 

Notes: 
