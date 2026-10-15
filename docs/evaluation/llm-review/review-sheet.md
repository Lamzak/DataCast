# Blind review: Albanian output

Texts written by two AI models for DataCast, under neutral labels. Do not open `key.json` before scoring.
Score each model 1-5 over all its texts (5 = as a careful native speaker would write it) by writing the number
after each colon at the bottom. Then run `dotnet run --project tools/DataCast.Evaluation -- llm-comparison report`.

## The results the summaries had to explain

```text
Question: Cilët klientë ka gjasa të largohen?
Predicted: whether "Churn" is "Yes" (yes or no).
Accuracy: 81.3% (simple baseline without ML: 74.2%)
AUC (0.5 = chance, 1 = perfect): 0.85
F1: 60.6%
Recall (of the real yes cases, how many were found): 55.5%
Most important factors: "Contract" 40%, "tenure" 19%, "InternetService" 14%, "TechSupport" 6%
Tested on 1409 rows the model had not seen.
```

## Run 1, model A

Suggested business questions (question, then the reason):

1. A mund të bëjmë një parashikimi për 'Churn' bazuar në 'Contract' dhe 'MonthlyCharges'? (Kjo ndihmon biznesin të identifikojë cilët klientë kanë më shumë gjasa për largimi i klientëve.)
2. Cila është rëndësia e veçorive si 'InternetService' dhe 'TechSupport' në parashikimin e 'Churn'? (Kjo ndihmon në kuptimin se cilat shërbime ndikojnë më shumë në mbajtjen e klientit.)
3. A mund të parashikojmë 'Churn' duke analizuar 'tenure' dhe 'PaymentMethod'? (Kjo ndihmon në krijimin e ofertave për klientët që janë në rrezik të largohen.)
4. Si ndikon 'SeniorCitizen' dhe 'Dependents' në parashikimin e 'Churn'? (Kjo ndihmon në kuptimin e sjelljes së grupeve të ndryshme të klientëve.)

Summary of the results:

> Ky modeli mund të bëjë një parashikim nëse një klienti do të largohet, duke përdorur "Churn" si variabla e synuar. Saktësia e modelit është 81.3%, që është më e lartë se baseline-i i thjeshtë prej 74.2%. Faktorët me rëndësia e veçorive më të madhe janë "Contract" 40%, "tenure" 19%, "InternetService" 14% dhe "TechSupport" 6%. Ky model është testuar në një grupi i të dhënave me 1409 rreshta që modeli nuk i kishte parë më parë. Si hap praktik, ju sugjerojmë të rishikoni kushtet e "Contract" për të reduktuar largimi i klientëve.

## Run 1, model B

Suggested business questions (question, then the reason):

1. Cila është numri i klientëve që priten të largohen (churn) në të ardhmen? (Kjo parashikimi do të ndihmojë biznesin të identifikohet se sa klientë mund të largohen dhe të planifikohet strategjia për ta ndarë.)
2. Cilat karakteristika (features) janë më të rëndësë për të parashitur largimin e klientëve? (Duke kuptuar rëndësinë e veçorive, biznesi mund të vendosë përparim në ofrimin e shërbimeve dhe promovimit.)
3. A ka ndonjë lidhje mes pagesës mujore dhe largimit të klientëve? (Kjo parashikimi do të ndihmojë biznesin të kuptojë nëse klientët me pagesa më të larta janë më të lulëzuar.)
4. A ka ndonjë ndryshim në largimin e klientëve sipas përdorshme shërbimeve (InternetService)? (Kjo parashikimi do të ndihmojë biznesin të kuptojë se cilat shërbime janë më të rëndësë për klientët dhe të vendosë përparim në ofrimin e tyre.)

Summary of the results:

> Mësoni se ky model parashikon se cilët klientë kanë gjasa të largohen.  Ai ka arritur saktësi 81.3% në përfytyrimin e "largimit", që është më e mirë se baza e thjeshtë pa model, e cila ishte 74.2%.  Rëndësia e veçorive tregojnë se "kontrata" dhe "trajtimi" janë faktorët më të rëndësishëm, me peshë 40% dhe 19% respektivisht.  Më e sigurtë është edhe paraqitura 55.5% e klientëve me "largim" që janë identifikuar korrektësisht.  Një hap i ardhëm është të shohim më detale se si "shërbimi teknik" dhe "shërbimi i klientëve" mund të ndihmojnë në përmirsimin e kësaj paraqitje.

## Run 2, model A

Suggested business questions (question, then the reason):

1. A mund të bëjmë një parashikimi për 'Churn' bazuar në 'Contract' dhe 'MonthlyCharges'? (Kjo ndihmon biznesin të identifikojë klientët që mund të largohen dhe të krijojë oferta për t'i mbajtur ata.)
2. Cila është rëndësia e veçorive si 'InternetService' dhe 'TechSupport' në parashikimin e 'Churn'? (Kjo ndihmon në kuptimin se cilat shërbime ndikojnë më shumë në largimin e klientëve.)
3. A mund të parashikojmë nëse një klienti do të ketë 'Churn' duke u bazuar në 'tenure'? (Kjo ndihmon në përcaktimin së në cilin moment të ciklit të jetës klienti është më i rrezikuar të largohet.)
4. Si ndikon 'PaymentMethod' në parashikimin e 'Churn'? (Kjo ndihmon biznesin të kuptojë nëse mënyra e pagesës është një faktor që nxit largimin e klientëve.)

Summary of the results:

> Ky modeli mund të bëjë një parashikim nëse një klienti do të largohet, duke përdorur "Churn" si variabla e synuar. Saktësia e modelit është 81.3%, gjë që është më e lartë se baseline-i i thjeshtë që ishte 74.2%. Faktorët me rëndësia e veçorive më të madhe janë "Contract" 40%, "tenure" 19%, "InternetService" 14% dhe "TechSupport" 6%. Ky model është testuar në një grupi i të dhënave me 1409 rreshta që modeli nuk i kishte parë më parë. Si hap praktik, ju sugjerojmë të rishikoni kushtet e "Contract" për të reduktuar largimi i klientëve.

## Run 2, model B

Suggested business questions (question, then the reason):

1. Cila është lidhja mes kohe se jete si klient (tenure) dhe shancimit për të larguar (churn)? (Mësonit se sa kohë duhet të jetojë një klient për të rritur rrezikun e largimit, duke u ndihmuar të vendosni strategitë e shitjes dhe marketingut.)
2. A ka ndonjë karakteristikë që rrit rrezikun e largimit (churn) më shumë se të tjera? (Identifikon rregullat e rëndësishme që duhet të ndjekem për të reduktuar largimet e klientëve.)
3. A ka ndryshime në largim (churn) sipas pagesës mujore (MonthlyCharges)? (Mësonit nëse klientët me pagesa më të larta janë më të prirë të largohen, duke u ndihmuar të vendosni premtimet dhe ofertat.)
4. A ka ndryshime në largim (churn) sipas tiparit të kontratës (Contract)? (Mësonit nëse klientët me kontrata të gjatë janë më të prirë të largohen, duke u ndihmuar të vendosni ofertat dhe strategitë e shitjes.)

Summary of the results:

> Mësoni se ky model parashikon se cilët klientë kanë gjasa të largohen. Ky model ka arritur saktësi prej 81.3% në përfytyrimin e largimit të klientëve, e cila është më e mirë se baza e thjeshtë pa përdorur inteligjencë artificiale, e cila ishte 74.2%.  Rëndësia e veçorive tregojnë se “Kontrata” është e rëndësishme me 40%, “Mëngimi” me 19%, “Shërbimi Internet” me 14% dhe “Teknologjia e Mbështjes” me 6%.  Më e rëndësishmja është të vendosni vlerë për “Kontratën”, sepse ajo është faktor i rëndësishëm.  Një hap tjetër është të shihni më shumë për klientët me “Mëngime” të gjatë, sepse ata kanë më shumë gjasa të largohen.

## Run 3, model A

Suggested business questions (question, then the reason):

1. A mund të bëjmë një parashikimi për largimin e klientëve bazuar në "Contract" dhe "MonthlyCharges"? (Kjo ndihmon biznesin të identifikojë klientët që mund të largohen dhe të krijojë oferta për t'i mbajtur ata.)
2. Cila është rëndësia e veçorive si "InternetService" dhe "TechSupport" në parashikimin e variabla e synuar "Churn"? (Kjo ndihmon në kuptimin se cilat shërbime ndikojnë më shumë në kënaqësinë e klientit.)
3. A mund të parashikojmë nëse një klienti do të largohet duke u bazuar në "tenure" dhe "PaymentMethod"? (Kjo ndihmon në përcaktimin nëse kohëzgjatja e kontratës ose mënyra e pagesës ndikojnë në besnikërinë e klientit.)
4. A mund të bëjmë një parashikim në kohë për vlerën e "TotalCharges" bazuar në "MonthlyCharges" dhe "tenure"? (Kjo ndihmon biznesin të planifikojë të ardhurat e pritshme për të ardhmen.)

Summary of the results:

> Ky modeli mund të bëjë parashikimin nëse një klienti do të largohet, duke përdorur "Churn" si variabla e synuar. Saktësia e modelit është 81.3%, gjë që është më e lartë se baseline-i i thjeshtë që ishte 74.2%. Faktorët me rëndësia e veçorive më të madhe janë "Contract" 40%, "tenure" 19%, "InternetService" 14% dhe "TechSupport" 6%. Ky model është testuar në një grup i të dhënave me 1409 rreshta që modeli nuk i kishte parë më parë. Si hap praktik, ju sugjerojmë të rishikoni kushtet e "Contract" për të reduktuar largimi i klientëve.

## Run 3, model B

Suggested business questions (question, then the reason):

1. Cila është lidhja mes kohe se jete si klient (tenure) dhe shancimit për të larguar (churn)? (Mësonit se sa kohë duhet të jetojë një klient për të rritur rrezikun e largimit, duke u ndihmuar të vendosni strategitë e shitjes dhe marketingut.)
2. A ka ndonjë karakteristikë që ndikon më shumë në largimin e klientëve (churn)? (Identifikon se cilat karakteristika janë më të rëndësishme për të parandaluar largimet, duke u mundësuar fokusimin e sforcimit.)
3. Parashikimi i largimit (churn) sipas pagesës mujore (MonthlyCharges) dhe totalit të pagesave (TotalCharges)? (Mund të ndihmojë të kuptojmë nëse klientët me pagesa më të larta janë më të lirrë.)
4. Parashikimi i largimit (churn) sipas tiparit të kontratës (Contract)? (Mësonit nëse klientët me kontrata të gjatë janë më të lirrë dhe mund të ndihmojë në përcjelljen e ofertave të personalizuara sipas tiparit të kontratës.)

Summary of the results:

> Miku, ky model mbetet një përmbushje e mirë për të identifikuar klientët me rrezik largimi. Ai ka arritur një saktësi prej 81.3% në përfshirjen e të gjithë grupit të të dhënave, që është më e mirë se baza e thjeshtë pa përdorur inteligjencë artificiale, e cila kishte vetëm 74.2% saktësi.  Më e rëndësia e veçorive janë “Kontrata” me 40%, “Mërgimi” me 19%, “Shërbimi i internetit” me 14% dhe “Teknologjia e Mbështjes” me 6%.  Nëse dëshironim të ndërtojmë një sistem më të mirë, mund të vazhdimi me këtë model dhe të ndërtojmë mbi të.  Një hap tjetër do të ishte të shohim më detale se si çdo faktor lidhet me largimin e klientëve.

## Scores

Model A - Grammar and spelling (1-5): 

Model A - Natural for a business owner (1-5): 

Model A - Correct ML terms (1-5): 

Model B - Grammar and spelling (1-5): 

Model B - Natural for a business owner (1-5): 

Model B - Correct ML terms (1-5): 

Notes: 
