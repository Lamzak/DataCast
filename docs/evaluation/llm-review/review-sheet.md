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

1. A mund të bëjmë një parashikimi për 'Churn' bazuar në 'Contract' dhe 'MonthlyCharges'? (Kjo ndihmon biznesin të identifikojë klientët që rrezikojnë largimi i klientëve për të ndërmarrë masa parandaluese.)
2. Cila është rëndësia e veçorive si 'InternetService' dhe 'TechSupport' në parashikimin e 'Churn'? (Kjo ndihmon në kuptimin se cilat shërbime ndikojnë më shumë në vendimmarrjen e klientit për të qëndruar.)
3. A mund të parashikojmë 'Churn' duke analizuar 'tenure' dhe 'PaymentMethod'? (Kjo ndihmon në identifikimin e modeleve të largimit të klientëve bazuar në kohëzgjatjen e kontratës dhe mënyrën e pagesës.)
4. Si ndikon 'SeniorCitizen' dhe 'Dependents' në parashikimin e 'Churn'? (Kjo ndihmon biznesin të krijojë oferta të personalizuara për grupe të ndryshme të klientëve.)

Summary of the results:

> Ky modeli mund të bëjë një parashikim nëse një klienti do të ketë largimi i klientëve. Saktësia e modelit është 81.3%, gjë që është më e lartë se baseline-i i thjeshtë prej 74.2%. Rëndësia e veçorive tregon se faktorët që ndikojnë më shumë janë "Contract" 40%, "tenure" 19%, "InternetService" 14% dhe "TechSupport" 6%. Ky model është testuar në një grupi i të dhënave me 1409 rreshta që modeli nuk i kishte parë më parë. Si hap praktik, ju sugjerojmë të rishikoni ofertat për "Contract" për të mbajtur klientët.

## Run 1, model B

Suggested business questions (question, then the reason):

1. Cila është numri i klientëve që priten të largohen (churn) në të ardhmen? (Kjo parashikimi do të ndihmojë biznesin të identifikohet se sa klientë mund të humbasin dhe të ndërtohet një strategji për të reduktuar largimet.)
2. Cilat karakteristika (features) janë më të rëndësia për të parashitur largimin e klientëve? (Duke kuptuar se cilat karakteristika janë më të rëndësia, biznesi mund të vendosë prioritete në investimet e tyre për të adresuar problemet kryesore që shkaklin largim.)
3. A ka ndonjë lidhje mes pagesës mujore dhe largimit të klientëve? (Kjo analizë do të ndihmojë të kuptojmë nëse klientët me pagesa më të larta janë më të prirë të largohen, duke mundësuar shkeljet e pagesave.)
4. A ka ndonjë ndryshim në largimin e klientëve sipas përdorshmeve të internetit (Fiber optic, DSL, No)? (Kjo parashikimi do të ndihmojë të kuptojmë nëse klientët që përdorën internetin me fibra optike janë më të prirë të largohen dhe të ndërtohet një strategji për të rritur përdorimin e fibrave optike.)

Summary of the results:

> Miku, ky model mbetet një përmasë e mirë për të identifikuar klientët me rrezik largimi. Ai ka arritur një saktësi prej 81.3% në përfshirjen e të gjithë grupit të të dhënave, ndërsa një përmasë e thjeshtë pa model ka arritur vetëm 74.2%. Kjo do të thotë se ky model është më i saktë se baza e thjeshtë. Rëndësia e veçorive tregojnë se “Kontrata” dhe “Mëngjesi” janë faktorët më të rëndësishëm që ndikojnë në largimin e klientëve, me peshë 40% dhe 19% respektivisht. Një hap tjetër është të shihqeni më detajuar klientët me këto veçore për të kuptuar më mirë arsyeja përse largohen.

## Run 2, model A

Suggested business questions (question, then the reason):

1. A mund të bëjmë një parashikimi për 'Churn' bazuar në 'Contract' dhe 'MonthlyCharges'? (Kjo ndihmon biznesin të identifikojë klientët që kanë gjasa të largohen dhe të krijojë oferta për t'i mbajtur ata.)
2. Cila është rëndësia e veçorive si 'InternetService' dhe 'TechSupport' në parashikimin e 'Churn'? (Kjo ndihmon në kuptimin se cilat shërbime ndikojnë më shumë në largimi i klientëve.)
3. A mund të parashikojmë 'Churn' duke analizuar 'tenure' dhe 'PaymentMethod'? (Kjo ndihmon në kuptimin nëse kohëzgjatja e kontratës dhe mënyra e pagesës ndikojnë në besnikërinë e klientit.)
4. Si ndikon 'SeniorCitizen' dhe 'Dependents' në parashikimin e 'Churn'? (Kjo ndihmon biznesin të kuptojë nëse grupe të caktuara demografike kanë tendencë më të lartë për largimi i klientëve.)

Summary of the results:

> Ky modeli mund të bëjë një parashikim nëse një klienti do të largohet, duke përdorur "Churn" si variabla e synuar. Saktësia e modelit është 81.3%, gjë që është më e lartë se saktësia e bazës së thjeshtë prej 74.2%. Faktorët me rëndësia e veçorive më të madhe janë "Contract" 40%, "tenure" 19%, "InternetService" 14% dhe "TechSupport" 6%. Ky model është testuar në një grupi i të dhënave me 1409 rreshta që modeli nuk i kishte parë më parë. Si hap praktik, ju sugjerojmë të rishikoni kushtet e "Contract" për të reduktuar largimi i klientëve.

## Run 2, model B

Suggested business questions (question, then the reason):

1. Cila është lidhja mes viteve të përdorimit (tenure) dhe largimit të klientëve (churn)? (Mëson se sa kohë duhet të jetojë klienti për të larguar, duke mundësuar strategji për të rritur lojalizimin.)
2. A ka ndonjë karakteristikë (feature) që rëndësohet më shumë nga largimi i klientëve (churn)? (Identifikon faktoret kryesorë që shkakësojnë largimin, duke u lejuar biznesit të adresojë problemet më të rëndësishme.)
3. Parashikimi i largimit të klientëve (churn) sipas pagesës mujore (MonthlyCharges) dhe shiftojes totale (TotalCharges)? (Mundëson përcjelljen e klientëve me rrezik të lartë të largimit bazuar në shpenzimet e tyre.)
4. A ndryshon largimi i klientëve (churn) sipas përcjelljes (Contract) që ata kanë? (Mëson se cili tip i përcjelljes ka më shumë rrezik të largimit, duke mundësuar përditësimet e ofertave.)

Summary of the results:

> Miku, ky model na ndihmon të identifikojmë klientët me rrezik largimi, ose "churn".  Saktësisht, ai ka arritur një saktësi prej 81.3% në parashikimin e "largimit të klientëve", që është më e mirë se baza e thjeshtë pa model, e cila ishte 74.2%.  Më e rëndësia e veçorive janë "Kontrata" (40%), "Mërgimtarja" (19%), dhe "Shërbimi Internet" (14%).  Nëse ne jepim vëmendje rreth 55.5% të klientëve me "largim të klientëve" që modelit i nevojitet, atëherë mund të bëjmë përmirsim.  Një hap tjetër do të ishte të analizojmë më detajuar rininë e "Kontratës" dhe "Shërbimit Internet" sepse ata janë faktorët më të rëndës.

## Run 3, model A

Suggested business questions (question, then the reason):

1. A mund të bëjmë një parashikimi për 'Churn' bazuar në 'Contract' dhe 'MonthlyCharges'? (Kjo ndihmon biznesin të identifikojë klientët që kanë gjasa të largohen dhe të krijojë oferta për t'i mbajtur ata.)
2. Cila është rëndësia e veçorive si 'InternetService' dhe 'TechSupport' në parashikimin e 'Churn'? (Kjo ndihmon në kuptimin se cilat shërbime teknike ndikojnë më shumë në largimin e klientëve.)
3. A mund të parashikojmë 'Churn' duke analizuar 'tenure' dhe 'PaymentMethod'? (Kjo ndihmon në kuptimin nëse kohëzgjatja e kontratës dhe mënyra e pagesës ndikojnë në besnikërinë e klientit.)
4. Si ndikon 'SeniorCitizen' në parashikimin e 'Churn'? (Kjo ndihmon biznesin të krijojë strategji të specializuara për grupet të moshës së moshuar.)

Summary of the results:

> Ky modeli mund të bëjë parashikimin nëse një klienti do të largohet, duke përdorur "Churn" si variabla e synuar. Saktësia e modelit është 81.3%, gjë që është më e lartë se baseline-i i thjeshtë që ishte 74.2%. Faktorët me rëndësia e veçorive më të madhe janë "Contract" 40%, "tenure" 19%, "InternetService" 14% dhe "TechSupport" 6%. Ky model është testuar në një grupi i të dhënave me 1409 rreshta që modeli nuk i kishte parë më parë. Si hap praktik, ju sugjerojmë të rishikoni ofertat e "Contract" për të reduktuar largimi i klientëve.

## Run 3, model B

Suggested business questions (question, then the reason):

1. Cila është numri i klientëve që priten të largohen (churn) në të ardhmen? (Kjo parashikimi do të ndihmojë biznesin të identifikohet se sa klientë mund të humbasin dhe të ndërtohet një strategji për të reduktuar largimet.)
2. Cilat karakteristika (features) janë më të rëndësia për të parashikuar largimin e klientëve? (Duke ditur karakteristikat më të rëndësia, biznesi mund të fokusojë resurset e tij në klientët me rrezik më të lartë për të largim.)
3. A ka ndonjë lidhje mes pagesës mujore dhe largimit të klientëve? (Kjo parashikimi do të ndihmojë biznesin të kuptojë nëse klientët me pagesa më të larta janë më të predispoqur për të larguar.)
4. A ndërton parashikimi një lidhje mes kohës së përdorimit (tenure) dhe largimit të klientëve? (Kjo parashikimi do të ndihmojë biznesin të kuptojë nëse klientët me kohë më të gjatë përdorimi janë më të predispoqur për të larguar.)

Summary of the results:

> Miku, ky model na ndihmon të identifikojmë klientët me rrezik largimi, ose "churn".  Saktësia e tij, kur testojmë me të dhëna të reja, është 81.3%, e cila është më e mirë se baza e thjeshtë pa model, që ishte 74.2%.  Më e rëndësia ka "Contract" (40%), pastaj "tenure" (19%) dhe "InternetService" (14%).  Thuajse 55.5% nga klientët që largimisht do largoheshin janë identifikuar saktë nga modeli.  Një hap tjetër është të shohim më detajlig këto faktorë për të kuptuar më mirë se pse klientët largohen.

## Scores

Model A - Grammar and spelling (1-5): 

Model A - Natural for a business owner (1-5): 

Model A - Correct ML terms (1-5): 

Model B - Grammar and spelling (1-5): 

Model B - Natural for a business owner (1-5): 

Model B - Correct ML terms (1-5): 

Notes: 
