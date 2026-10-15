# Albanian output test: `gemma3:4b`

Run 2026-10-15 02:05 by `tools/DataCast.Evaluation albanian-llm`, locally on 12 logical CPUs, no GPU.
The real DataCast agent is used: the model only sees the dataset profile (names, types, summary statistics),
never rows; plans go through the app's validator with one retry; summaries are checked for invented numbers.

## 1. Suggested business questions

Time: 81.3 s.

```text
1. Cila është lidhja mes viteve të përdorimit (tenure) dhe largimit të klientëve (churn)?
   Mëson se sa kohë duhet të jetojë klienti për të larguar, duke u ndihmuar të vendosni strategji për të rritur lojalizimin.
2. A ka ndonjë karakteristikë (feature) që rëndësohet më shumë nga largimi i klientëve (churn)?
   Identifikon faktoret kryesorë që shkakësojnë largimin, duke u munduar të adresojë problemet kryesore.
3. A ka ndonjë ndryshim në largimin e klientëve (churn) sipas përmbledhjes mujore (MonthlyCharges)?
   Shuron informacion rreth kostos mesatare të klientëve që largohen, duke mundësuar rregullimin e ofertave.
4. A ka ndryshime në largimin e klientëve (churn) sipas përmbledhjes totale (TotalCharges)?
   Shuron informacion rreth shpenzimeve mesatare të klientëve që largohen, duke mundësuar rregullimin e ofertave.
```

## 2. Plan for "Cilët klientë ka gjasa të largohen?"

Time: 35.5 s.

```text
Task: BinaryClassification
Target: Churn
Features: gender, SeniorCitizen, Partner, Dependents, tenure, PhoneService, MultipleLines, InternetService, OnlineSecurity, OnlineBackup, DeviceProtection, TechSupport, StreamingTV, StreamingMovies, Contract, PaperlessBilling, PaymentMethod, MonthlyCharges, TotalCharges
Reasoning: Ne do të ndërtojmë një model që të zbulojë cilat karakteristika lidhen më së shumti me largimin e klientëve, duke shfrytëzuar informacionin e disponuar për secilin klient.
```

**Plan check:** valid after 1 attempt(s); identifier excluded: True.

## 3. Explanation of the churn results

Time: 34.9 s.

```text
Mësoni se modeli që kemi trajnuar mund të na ndihmojë të identifikojmë klientët me rrezik largimi, ose "churn". Saktësia e tij, duke u bërë teste me 1409 kliente të reja, është 81.3%, që është e mirë dhe më e mirë se baza e thjeshtë pa përdorur inteligjencë artificiale, e cila ishte 74.2%. Modelit i pëlqejnë veçanërisht faktorët "Kontratë" (40%), "Mëngjesi" (19%), "Shërbimi i internetit" (14%) dhe "Teknologjia e Mbështjes" (6%).  Një hap tjetër është të shohim më shumë se cilët klientë kanë rrezik të lartë bazuar në këto faktorë.
```

**Number check:** every number comes from the given results.

## Native speaker review

Grammar and spelling (1-5): 

Natural for a business owner (1-5): 

Correct ML terms (1-5): 

Notes: 
