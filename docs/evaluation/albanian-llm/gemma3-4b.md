# Albanian output test: `gemma3:4b`

Run 2026-10-14 16:28 by `tools/DataCast.Evaluation albanian-llm` on 12 logical CPUs, no GPU.
The model only sees the dataset profile (names, types, summary statistics), never rows.

Model load and first reply: 100.3 s.

## 1. Suggested business questions

Time: 103.1 s, 4.2 tokens/s.

```text
Mësoni se si të përdhosni këtë informacion për të marrë vendime të rëndësishme.

Këtu janë 4 pyetje që mund të përdhesim këtë grupi i të dhënave, me fokus në parashikimi dhe parashikimin në kohë:

1.  **Pyetje:** Cilët klientë janë më të liltë të largohen (churn)?
    **Shkak:** Duke identifikuar klientët me rrezik të lartë të largimit, mund të vendosni përpjetë për të ofruar oferte speciale ose shërbime të personalizuara që të mbajnë ata.

2.  **Pyetje:** A ka ndonjë karakteristikë që ndikon më shumë në largimin e klientëve?
    **Shkak:** Duke kuptuar rëndësinë e veçorive (feature importance), mund të vendosni përpjetë për të fokusuar shëmbujt e marketingut dhe shërbimit në klientët me probleme të caktuara.

3.  **Pyetje:** Si do të ndryshojnë numri i klientëve në vitet e ardhme?
    **Shkak:** Duke bërë parashikimin në kohë (forecast), mund të planifikoni më mirë kapacitetin e shitjes dhe shërbimit, duke siguruar rritjen e biznesit.

4.  **Pyetje:** A ndërton ndryshimi në pagesat mujore (MonthlyCharges) rëndësi në largimin e klientëve?
    **Shkak:** Duke analizuar se si pagesat mujore lidhen me largimin, mund të vendosni përpjetë për të ofruar nivele të ndryshme të shërbimit me çmime të ndryshme, duke rritur shansin për të mbajtur klientët.
```

## 2. Plan for "Cilët klientë ka gjasa të largohen?"

Time: 33.5 s, 2.6 tokens/s.

```text
{"taskType": "BinaryClassification",
 "targetColumn": "Churn",
 "featureColumns": ["gender", "SeniorCitizen", "tenure", "Contract", "MonthlyCharges", "InternetService"],
 "dateColumn": null,
 "frequency": null,
 "horizon": null,
 "reasoning": "We aim to identify customers likely to churn by analyzing key factors associated with churn behavior."}
```

**Plan check:** valid. Task `BinaryClassification`, target `Churn`, 6 features, identifier excluded: True.

## 3. Explanation of the churn results

Time: 41.4 s, 5.7 tokens/s.

```text
Faleminderit për informacionin. 

Kjo modeli, i DataCast, është i dizajnuar për të identifikuar klientët që mund të largohen (churn). Saktësia e tij, kur testohet në një grup të ri klientëve (1409), është 81.3%, që është shumë më e lartë se baza e thjeshtë që thoshte gjithmonë "Jo" (e cila kishte saktësi 74.2%).  Më e rëndësia e veçorive janë Kontrata (40%), Periplaçimi (19%), Shërbimi i Internetit (14%) dhe Mbrojtja Teknike (6%).  Modeli zbulon se 55.5% e klientëve që largoheshin janë identifikuuar nga ai.  Një hap tjetër i rëndësishëm është të shohim më detajuar këto veçori dhe të ndërtojmë strategji për klientët me rrezik më të madh.
```

**Number check:** every number comes from the given results.

## Native speaker review

Grammar and spelling (1-5): 

Natural for a business owner (1-5): 

Correct ML terms (1-5): 

Notes: 
