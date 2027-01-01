# planificare Specification

## Purpose

Descrie calculul unui plan de drum cu mașina în România: traseul prin toate punctele alese, în ordine, și costul estimat al drumului (carburant și rovinietă), total și pe persoană, fără ca planul să fie salvat.

## Requirements

### Requirement: Calculul traseului prin toate punctele
Sistemul SHALL calcula un singur traseu cu mașina, de la punctul de plecare, prin opriri, în ordinea dată, până la punctul de sosire; distanța nu se dublează pentru întoarcere. Un plan MUST avea plecare și sosire (pot fi același loc) și cel mult 10 opriri, fiecare punct cu coordonate și nume. Rezultatul MUST cuprinde distanța totală, durata totală, linia traseului pentru hartă și distanța și durata fiecărei porțiuni dintre două puncte consecutive.

#### Scenario: Traseu dus-întors cu opriri
- **WHEN** se cere un plan Arad → Deva → Sibiu → Arad
- **THEN** sistemul întoarce un singur traseu prin cele patru puncte, cu distanța totală și trei porțiuni

#### Scenario: Traseu imposibil
- **WHEN** între puncte nu există drum cu mașina
- **THEN** sistemul răspunde cu o eroare care spune că traseul nu poate fi calculat, fără cost

#### Scenario: Prea multe opriri
- **WHEN** planul are mai mult de 10 opriri
- **THEN** sistemul refuză cererea cu o eroare de validare

### Requirement: Costul carburantului
Sistemul SHALL estima costul carburantului ca distanța totală × consumul mediu / 100 × prețul pe litru. Prețul MUST fi cel dat de persoană sau, altfel, prețul mediu pe țară al carburantului ales; cu prețul mediu, rezultatul MUST include și costul la cel mai mic și la cel mai mare preț județean, când acestea sunt cunoscute. Rezultatul MUST cuprinde litrii necesari, prețul folosit, sursa și data lui.

#### Scenario: Cost cu prețul mediu
- **WHEN** traseul are 2.500 km, consumul e 7 L/100 km, iar prețul mediu al benzinei e 7,50 lei
- **THEN** sistemul estimează 175 de litri și 1.312,50 lei, plus costul la prețul județean minim și maxim, dacă sunt cunoscute

#### Scenario: Preț dat de persoană
- **WHEN** persoana dă un preț de 8 lei pe litru
- **THEN** costul se calculează cu 8 lei, iar sursa prețului e „introdus manual”

#### Scenario: Fără preț disponibil
- **WHEN** nu există preț mediu pentru carburantul ales, iar persoana nu a dat un preț
- **THEN** sistemul calculează traseul, dar spune că lipsește prețul carburantului, fără un cost inventat

### Requirement: Consumul orientativ
Când persoana nu-și știe consumul, sistemul SHALL folosi un consum orientativ după tipul mașinii (mică, compactă, SUV) și tipul carburantului, iar costul MUST fi marcat ca estimare.

#### Scenario: Consum necunoscut
- **WHEN** persoana nu știe consumul și alege „SUV” cu motorină
- **THEN** sistemul folosește consumul orientativ pentru SUV pe motorină și marchează costul ca estimare

### Requirement: Costul rovinietei
Sistemul SHALL întreba dacă persoana are rovinietă valabilă pe toată durata călătoriei. Dacă are, costul rovinietei MUST fi 0. Dacă nu are, costul MUST fi prețul celei mai ieftine variante de rovinietă pentru autoturisme care acoperă toate zilele călătoriei, dintre variantele din tabelul de prețuri, la norma de poluare a mașinii (implicit Euro VI). Zilele MUST fi numărate de la plecare până la întoarcere, inclusiv. Fără taxe de pod.

#### Scenario: Are rovinietă
- **WHEN** persoana spune că are rovinietă valabilă
- **THEN** costul rovinietei e 0

#### Scenario: Călătorie de 5 zile fără rovinietă
- **WHEN** persoana nu are rovinietă, iar călătoria ține 5 zile
- **THEN** sistemul alege cea mai ieftină variantă care acoperă 5 zile și îi afișează numele și prețul

#### Scenario: Prețul după norma de poluare
- **WHEN** persoana nu are rovinietă, iar mașina e Euro III
- **THEN** costul rovinietei e prețul variantei alese pentru normele Euro III–0, mai mare decât pentru Euro VI

#### Scenario: Perioadă invalidă
- **WHEN** data întoarcerii e înainte de data plecării
- **THEN** sistemul refuză cererea cu o eroare de validare pe data întoarcerii

### Requirement: Totalul și costul pe persoană
Sistemul SHALL aduna costul carburantului și al rovinietei într-un total și SHALL împărți totalul la numărul de persoane, între 1 și 9. Sumele MUST fi în lei, rotunjite la două zecimale. Dacă lipsește prețul carburantului, totalul MUST lipsi și el.

#### Scenario: Patru persoane
- **WHEN** carburantul costă 1.312,50 lei, rovinieta 0 lei, iar în mașină sunt 4 persoane
- **THEN** totalul e 1.312,50 lei, iar costul pe persoană 328,13 lei

### Requirement: Calcul fără cont, fără salvare și cu limită de cereri
Calculul SHALL fi disponibil și fără autentificare și MUST NOT salva planul. Sistemul MUST limita numărul de calcule pe adresă IP, la cel mult 30 pe oră. Peste limită MUST răspunde cu 429 și antetul `Retry-After`.

#### Scenario: Fără cont
- **WHEN** o persoană neautentificată cere un calcul valid
- **THEN** primește traseul și costul, iar în baza de date nu apare niciun plan

#### Scenario: Limită depășită
- **WHEN** de pe aceeași adresă IP vine al 31-lea calcul în aceeași oră
- **THEN** sistemul răspunde 429, cu numărul de secunde până la următorul calcul permis
