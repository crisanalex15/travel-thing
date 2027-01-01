# web-planificare Specification

## Purpose

Descrie pagina de planificare din aplicația web: persoana alege traseul, mașina și dacă împarte costul, apoi vede traseul pe hartă și costul estimat al drumului, cu sau fără cont.

## Requirements

### Requirement: Pagina de planificare
Aplicația web SHALL afișa planificarea pe pagina de start `/`, accesibilă și fără autentificare. Pe ecrane late, harta MUST ocupa toată pagina sub antet, cu panoul planului deasupra ei, în stânga, și costul drumului, după calcul, în dreapta. Pe ecrane înguste, harta MUST sta sus, iar planul și costul dedesubt, unele sub altele. Antetul paginii MUST oferi autentificarea, pentru o persoană neautentificată, sau legătura spre cont, pentru una autentificată.

#### Scenario: Vizitator fără cont
- **WHEN** o persoană neautentificată deschide `/`
- **THEN** vede formularul de planificare, harta și un link spre autentificare

#### Scenario: Persoană autentificată
- **WHEN** o persoană autentificată deschide `/`
- **THEN** vede planificarea și, în antet, un link spre contul ei

### Requirement: Panoul care crește odată cu planul
Panoul planului SHALL arăta doar pasul la care a ajuns persoana. La început MUST cere doar plecarea („Unde pleci?”). După plecare MUST apărea linia traseului, „Mașina și drumul” și „Calculează”. „Mașina și drumul” MUST apărea ca rezumat când datele sunt complete, cu „Modifică” pentru câmpuri, și deschisă, cu ce lipsește, când nu sunt.

#### Scenario: Primul pas
- **WHEN** o persoană deschide `/` fără niciun plan salvat
- **THEN** panoul arată doar întrebarea „Unde pleci?”, fără restul formularului și fără „Calculează”

#### Scenario: Plan complet la revenire
- **WHEN** persoana revine pe `/` cu un plan salvat care are toate datele drumului
- **THEN** vede traseul, iar mașina și drumul ca rezumat, pe care îl poate deschide cu „Modifică”

### Requirement: Alegerea punctelor traseului
Aplicația SHALL permite alegerea punctului de plecare, a opririlor și a punctului de sosire prin căutarea locurilor Google, limitată la România, sau cu un pin pus pe hartă. Implicit, sosirea MUST fi aceeași cu plecarea („Mă întorc de unde am plecat”). Persoana MUST putea alege altă sosire. Opririle MUST putea fi adăugate, mutate mai sus sau mai jos și șterse, până la cel mult 10.

#### Scenario: Plecare cu întoarcere acasă
- **WHEN** persoana alege Arad ca plecare și nu schimbă sosirea
- **THEN** traseul se termină tot în Arad

#### Scenario: Punct ales pe hartă
- **WHEN** persoana pune un pin pe hartă pentru o oprire și confirmă locația
- **THEN** oprirea primește coordonatele pinului și numele locului (sau coordonatele, dacă numele nu se poate afla)

#### Scenario: Reordonarea opririlor
- **WHEN** persoana mută o oprire mai sus în listă
- **THEN** ordinea opririlor se schimbă, iar următorul calcul trece prin ele în noua ordine

#### Scenario: Limita de opriri
- **WHEN** planul are deja 10 opriri
- **THEN** aplicația nu mai permite adăugarea uneia noi și spune de ce

### Requirement: Datele drumului
Aplicația SHALL cere tipul carburantului, consumul mediu (L/100 km) sau „Nu știu” cu tipul mașinii (mică, compactă, SUV). Pagina MUST NOT cere datele de plecare și întoarcere, pentru că nu schimbă costul; datele reale le notează aplicația Android la pornirea călătoriei. Rovinieta nu apare deocamdată: cererea o dă drept valabilă, deci costul ei e 0. Înainte de calcul, aplicația MUST verifica plecarea și limitele valorilor.

#### Scenario: Date incomplete
- **WHEN** persoana cere calculul fără punct de plecare (de exemplu l-a șters după ce a adăugat opriri)
- **THEN** aplicația afișează eroarea lângă câmpul de plecare și nu trimite cererea

#### Scenario: Consum necunoscut
- **WHEN** persoana bifează „Nu știu” la consum
- **THEN** aplicația ascunde câmpul de consum și cere tipul mașinii

### Requirement: Împărțirea costului
Aplicația SHALL întreba dacă persoana împarte costul între cei din mașină („Împart costul între persoane”), implicit nu. Doar dacă îl împarte MUST cere numărul de persoane (1–9) și MUST arăta costul pe persoană; altfel arată doar totalul.

#### Scenario: Drum în familie
- **WHEN** persoana nu alege împărțirea și calculează un plan valid
- **THEN** rezultatele arată totalul, fără costul pe persoană, iar câmpul cu numărul de persoane nu apare

#### Scenario: Drum cu prietenii
- **WHEN** persoana alege „Împart costul între persoane”, 4 persoane, iar totalul e 1.312,50 lei
- **THEN** rezultatele arată și costul pe persoană, 328,13 lei

### Requirement: Prețul carburantului în formular
Prețul carburantului SHALL fi implicit cel automat: media pe țară a carburantului ales, afișată cu data actualizării. Persoana MUST putea trece pe un preț introdus de ea, ca în Travel-Thing, și înapoi.

#### Scenario: Preț automat
- **WHEN** persoana lasă prețul pe „automat”
- **THEN** aplicația afișează prețul mediu al carburantului ales și data actualizării lui

#### Scenario: Preț manual
- **WHEN** persoana trece pe preț manual și introduce 8 lei
- **THEN** calculul folosește 8 lei pe litru

### Requirement: Harta și rezultatele
După calcul, aplicația SHALL afișa traseul pe harta Google, cu un marcaj pentru fiecare punct în ordine, și rezultatele: distanța totală, durata, porțiunile dintre puncte, carburantul (litri, preț, cost), totalul și, când costul se împarte, costul pe persoană. Valorile estimate (consum orientativ, interval de preț) MUST fi marcate ca estimări. Când prețul e automat, aplicația MUST arăta și intervalul costului carburantului, de la prețul minim la cel maxim.

#### Scenario: Calcul reușit
- **WHEN** persoana cere calculul unui plan valid
- **THEN** harta arată traseul și punctele, iar rezultatele arată costul total

#### Scenario: Traseu imposibil
- **WHEN** serverul răspunde că traseul nu poate fi calculat
- **THEN** aplicația afișează mesajul și păstrează formularul completat

#### Scenario: Limită de calcule depășită
- **WHEN** serverul refuză calculul pentru prea multe cereri
- **THEN** aplicația spune peste câte minute se poate calcula din nou

#### Scenario: Preț lipsă
- **WHEN** serverul răspunde că lipsește prețul carburantului
- **THEN** aplicația afișează traseul, spune că lipsește prețul și propune introducerea manuală

#### Scenario: Dus și întors pe hartă
- **WHEN** persoana calculează un drum cu opriri și întoarcere acasă, de exemplu Arad → Deva → Sibiu → Arad
- **THEN** fiecare porțiune (Arad → Deva, Deva → Sibiu, Sibiu → Arad) are pe hartă altă culoare, aceeași ca în lista porțiunilor, iar comutatorul „Traseul | Dus | Întors” arată tot traseul, doar dusul sau doar întorsul, cu opțiunea aleasă evidențiată

### Requirement: Rezultatele urmează planul
După primul calcul, costul SHALL urma planul pe loc: o schimbare de consum, carburant, preț sau împărțire MUST schimba costul fără alt calcul la server și fără mesaj de recalculare, iar sumele MUST trece animat la valoarea nouă, în afară de „mișcare redusă”. O schimbare de traseu MUST reface singură traseul, când toate punctele sunt alese.

#### Scenario: Consum schimbat după calcul
- **WHEN** după calcul persoana schimbă consumul de la 7 la 8 L/100 km, la 2.500 km și 7,50 lei pe litru
- **THEN** totalul devine 1.500,00 lei pe loc, fără „Calculează”

#### Scenario: Oprire ștearsă după calcul
- **WHEN** după calcul persoana șterge o oprire
- **THEN** aplicația reface singură traseul prin punctele rămase

#### Scenario: Oprire încă nealeasă
- **WHEN** după calcul persoana adaugă o oprire, dar nu alege încă locul
- **THEN** rămâne traseul de dinainte, cu mențiunea că trebuie alese toate punctele, fără cerere la server

### Requirement: Planul păstrat în browser
Aplicația SHALL păstra planul curent în browser (puncte, mașină, împărțirea costului, preț), ca la o vizită următoare să fie completat la loc. Aplicația MUST NOT păstra acolo token-uri sau date ale contului. Persoana MUST putea începe un plan nou, care golește formularul.

#### Scenario: Revenire pe pagină
- **WHEN** persoana completează un plan, închide pagina și o redeschide
- **THEN** formularul are aceleași valori

#### Scenario: Plan nou
- **WHEN** persoana alege „Plan nou”
- **THEN** formularul se golește, iar harta nu mai arată niciun traseu

### Requirement: Stilul Itinerar
Pagina de planificare SHALL păstra stilul vizual din Travel-Thing:
- verdele Itinerar și fundalul gri foarte deschis;
- planul și costul în carduri albe, cu colțuri rotunjite și umbră discretă;
- titlurile secțiunilor în verdele Itinerar;
- etichetele rezultatelor în verde, scrise normal (fără majuscule);
- costul pe persoană, când se împarte, evidențiat pe fundal verde deschis.

#### Scenario: Aspectul paginii
- **WHEN** persoana deschide planificarea pe un ecran lat
- **THEN** vede harta pe toată pagina, panoul planului în stânga și, după calcul, costul drumului în dreapta, în culorile Itinerar

### Requirement: Linia traseului și bonul
Traseul din panou SHALL folosi aceleași marcaje ca harta (P, 1…n, S), legate de o linie gri, punctată spre întoarcerea acasă. Pe hartă, marcajele MUST fi închise la culoare, iar porțiunile în culori care nu sunt verzi, ca să se vadă pe verdele hărții. Costul MUST arăta ca un bon: fiecare cost cu suma aliniată la dreapta, apoi totalul și, când costul se împarte, costul pe persoană.

#### Scenario: Drum cu întoarcere acasă
- **WHEN** traseul pleacă din Arad, trece prin Deva și se întoarce acasă
- **THEN** panoul arată P Arad, 1 Deva și „Înapoi în Arad”, cu linia punctată spre întoarcere

#### Scenario: Bonul după calcul
- **WHEN** calculul reușește
- **THEN** costul arată carburantul, cu suma în dreapta, apoi totalul
