# Itinerar: stare actuală și plan de lucru

> Document de lucru pentru lucrarea de licență. Ultima actualizare: 4 decembrie 2026 (logica de planificare stabilită).
> Proiectul a pornit ca **Travel-Thing** (anul 2) și devine **Itinerar**.

---

## 1. Viziunea

Itinerar este o aplicație care te ajută să **planifici o călătorie cu mașina, să știi cât te costă și să ții evidența a ce ai cheltuit**. Are două componente legate de același cont: site-ul și aplicația de Android.

**Fluxul principal:**

1. Pe calculator îți planifici călătoria: de unde, până unde, cu ce mașină.
2. Aplicația îți arată pe traseu benzinăriile, locurile de oprire și zonele turistice, iar tu alegi ce vrei.
3. Primești un **preț total estimat**: carburant, cazare, activități.
4. Pe telefon intri în cont, alegi călătoria și pornești navigația cu opririle tale.
5. Pe drum sau după, adaugi **cheltuielile reale**.
6. Călătoriile pot fi **văzute și de alții**: partajare și/sau comunitate.

**Rolurile:** site-ul e pentru planificare, telefonul e pentru drum și cheltuieli, iar contul le leagă.

---

## 2. Ce există deja (Travel-Thing)

### Backend: ASP.NET Core 8 + EF Core + SQLite
| Zonă | Ce face |
|---|---|
| Calcul rută | Rută între două locații (nume sau coordonate) prin **OpenRouteService**, cu 3 preferințe (Eco / Normal / Combinat) |
| Rută + carburant | Calculează costul carburantului. Sub 200 km ia prețul din baza de date, peste 200 km face scraping live, apoi fallback pe prețul mediu |
| Prețuri carburant | Scraping pe **peco-online.ro** (HtmlAgilityPack), salvare în DB, prețuri medii pe tip de carburant, prețuri pe oraș |
| Atracții turistice | Căutare în jurul unui punct / zone prin **OpenTripMap**, pe categorii |
| Conturi | ASP.NET Identity cu pagini Razor (Login/Register). **Nefolosit de frontend** |
| Documentație API | Swagger |

### Frontend: React + Vite + Leaflet (OpenStreetMap)
- Formular de călătorie: start / destinație (scrise sau alese pe hartă), consum, tip carburant, preț manual sau automat
- Hartă cu traseul desenat, markere, alegerea punctelor prin click
- Dus-întors, împărțirea costului pe persoane
- Căutare de atracții pe categorii și rază, afișate pe hartă
- Afișarea prețurilor medii la carburant

Codul vechi se află acum în `legacy/` (`legacy/backend`, `legacy/web`) și e marcat cu tag-ul git `travel-thing-v1`.

### Probleme identificate în codul existent

> Rezolvate pe 4 decembrie 2026: cheile API au fost scoase din cod (acum în `dotnet user-secrets`), s-a adăugat `.gitignore`, au fost scoase artefactele de build, s-au șters fișierul `Controllers/date`, `last-peco-response.html` și copia veche `frontend/src/`, iar repo-ul a fost reorganizat ca monorepo.
- **Cheia API OpenRouteService e scrisă direct în cod** (în 2 locuri) și urcată în git. Trebuie **regenerată** și mutată în configurare.
- **Nu există `.gitignore` în rădăcină.** În git sunt `bin/`, `obj/`, `.vs/` și baza de date `.db`.
- **Cod duplicat:** logica de scraping apare în 3 locuri (`CarburantController`, `FuelPriceService`, `RouteCalculatorController`).
- **Resturi:**
  - fișierul `Controllers/date` (fără extensie);
  - folderul `frontend/src/`, copie veche;
  - două fișiere `vite.config`;
  - `last-peco-response.html`;
  - cheia Google lăsată `YOUR_GOOGLE_API_KEY`.
- **Controllere foarte mari** (peste 600 de linii), care amestecă apeluri HTTP, scraping, parsare și acces la DB.
- **`Home.jsx` are aproape 1000 de linii**, plus 1800 de linii de CSS. Categoriile de atracții au nume greșite (`lakes` = cazare, `beaches` = transport). „Electric” e calculat în litri. URL-ul backend-ului e scris direct în cod.
- **Google Places era folosit doar pentru poze**, cu API-ul vechi și fără cheie, deci nu a funcționat niciodată.
- **Nu există teste.**
- **Scraping fragil:** depinde de structura HTML a peco-online și de un regex.

---

## 3. Decizii luate

| # | Subiect | Decizie |
|---|---|---|
| 1 | Backend | Trece pe **.NET 10** (LTS până în noiembrie 2028), refăcut ca **API REST pe straturi** (Api / Application / Domain / Infrastructure), fără pagini Razor. .NET 8 și .NET 9 au ieșit din suport pe 10 noiembrie 2026 (decizie din 4 decembrie 2026) |
| 2 | Frontend web | Rămâne **React** (19), trecut pe **TypeScript** strict, cu Vite. Componente **Mantine**, pagini cu **React Router**, cereri prin **TanStack Query** și un client tipizat **generat din OpenAPI-ul backend-ului** (openapi-typescript + openapi-fetch). Token-ul de acces stă doar în memorie, iar sesiunea se reia din cookie-ul httpOnly (change-ul `schelet-web`, decembrie 2026) |
| 3 | Hărți și locuri | **Google Maps Platform**: Places API (New) pentru atracții, hoteluri, restaurante, pârtii și benzinării, inclusiv **căutare de-a lungul traseului**. Harta devine și ea Google, pentru că termenii Google nu permit date Google pe hartă OpenStreetMap |
| 4 | Conturi și date | Același cont pe web și mobil (**token-uri JWT**, opțional login cu Google). Baza de date trece pe **PostgreSQL** |
| 5 | Design | **Refresh ușor**: păstrăm ideea și culorile, refacem structura paginilor |
| 6 | Android | **React Native (Expo)**. Aplicația e un însoțitor de călătorie, iar navigația pas cu pas se face în **Google Maps / Waze** |
| 7 | Social | **Ambele:** o călătorie are **membri** (organizator + participanți, cheltuieli comune, „cine cui datorează”) și, separat, o **vizibilitate** (privată / link / publică). Călătoriile publice pot primi stele și alimentează recomandările |
| 8 | Termen | Predare la **începutul verii 2027** (~6 luni de la decembrie 2026) |
| 9 | Vehicul | Utilizatorul dă **doar consumul mediu** (L/100 km) și tipul de carburant. **Nu cerem rezervorul**: costul carburantului se calculează pe distanța totală a traseului (vezi secțiunea 5), iar omul alimentează unde și cât vrea |
| 10 | Zile de condus | Setare „cât vrei să conduci pe zi” (implicit ~4–5 h). Călătoria se poate împărți în **oricâte zile**, cu cazare între ele |
| 11 | Recomandări | Pe baza **suprapunerii traseelor** (vezi secțiunea 5.1), inclusiv trasee parțiale, afișate cu procent |
| 12 | Date demo | Generator de **utilizatori și călătorii demo** pe trasee reale, pentru recomandări și susținere |
| 13 | Rovinietă | Intră în bugetul estimat. Formularul întreabă „Ai rovinietă valabilă pe toată durata călătoriei?”: da înseamnă cost 0, nu înseamnă cea mai ieftină variantă care acoperă zilele călătoriei. Prețurile stau într-un tabel actualizat de mână (sursa: erovinieta.ro). Costul se împarte la persoane, ca și carburantul. Fără taxe de pod deocamdată (decizie din 11 decembrie 2026). **Amânată spre final** (16 decembrie 2026): scoasă din pagina de planificare; calculul de pe server (tabelul de prețuri, alegerea variantei, testele) rămâne și se reactivează în pagină abia când site-ul e aproape gata (~90%), împreună cu rovinieta din „vehiculele mele”; până atunci nu se mai discută |
| 14 | Fără cont | Oricine poate planifica un traseu și vedea costul fără cont; planul ține doar în browser. Salvarea, istoricul și restul cer cont, iar la „Salvează” planul trece în contul nou. Calculul e un endpoint care nu salvează nimic, cu limită de cereri pe IP, pentru că apelurile Google se plătesc. **Deocamdată doar organizatorul modifică o călătorie**: invitații, membrii și partea de grup se discută mai târziu, după ce vedem cât am construit (decizie din 11 decembrie 2026) |

Rămân în afara Google:
- **prețurile la carburant**, tot de pe peco-online;
- **cheltuielile**, care sunt datele utilizatorului.

---

## 4. Arhitectura țintă

```
                ┌──────────────┐      ┌──────────────────┐
                │  Web (React) │      │ Android (Expo RN)│
                └──────┬───────┘      └────────┬─────────┘
                       │   HTTPS + JWT         │
                       └──────────┬────────────┘
                                  ▼
                    ┌───────────────────────────┐
                    │  Itinerar.Api (.NET 10)   │
                    │  controllere, auth, docs  │
                    ├───────────────────────────┤
                    │   Itinerar.Application    │
                    │ cost, buget, opriri, share│
                    ├───────────────────────────┤
                    │     Itinerar.Domain       │
                    │        entități           │
                    ├───────────────────────────┤
                    │  Itinerar.Infrastructure  │
                    │ EF Core, Google, scraper, │
                    │    job prețuri (fundal)   │
                    └──────┬─────────────┬──────┘
                           ▼             ▼
                    ┌────────────┐  ┌─────────────────────┐
                    │ PostgreSQL │  │ Google Maps Platform│
                    └────────────┘  │ peco-online.ro      │
                                    └─────────────────────┘
```

**Principii:**
- Serviciile externe stau în spatele unor interfețe (furnizor de rute, de locuri, de prețuri), ca să poată fi înlocuite.
- Prețurile la carburant se actualizează **în fundal**, de câteva ori pe zi. Cererile utilizatorilor citesc doar din DB.
- Din Google salvăm **doar ID-ul locului** și datele noastre. Detaliile se cer la afișare, conform termenilor Google.
- Secretele (chei API, conexiune DB, cheie JWT) stau în configurare / user-secrets, **niciodată în cod**.

### Model de date (schiță)
- **Utilizator**: cont, profil
- **Vehicul**: nume, tip carburant, consum
- **Călătorie**: titlu, start, destinație, dată, vehicul, vizibilitate, buget estimat
- **Oprire**: aparține unei călătorii; tip (benzinărie, cazare, atracție, restaurant, pârtie…), ID loc Google, ordine
- **Cheltuială**: aparține unei călătorii (opțional și unei opriri); categorie, sumă, dată, poză bon
- **Preț carburant**: oraș/județ, tip, preț, dată (istoric)
- **Partajare**: cine are acces la o călătorie și cu ce drepturi

---

## 5. Logica de planificare (stabilită pe 4 decembrie 2026)

```
  [1] Punct de plecare -> opriri (in ordine) -> Punct de sosire
      (sosirea = plecarea implicit, se poate schimba)
      (+ data, masina, cate persoane)
                 |
                 v
  [2] Calcul ruta prin toate punctele, in ordine
      (ex. Arad -> Constanta: ~ 700 km, ~ 9-10 h)
                 |
                 v
  [3] INSPIRATIE: "Altii au mers pe aici"  (vezi 5.1)
      -> opririle lor de pe bucata comuna, cu [+ adauga]
                 |
                 v
  [4] Drumul depaseste "cat vrei sa conduci pe zi"?
         |                    |
        DA                   NU
         v                    |
  [4a] "Vrei sa o imparti     |
       in N zile?"            |
       DA -> puncte de        |
            innoptare +       |
            cazari acolo      |
       NU ----------------+   |
         |                |   |
         v                v   v
  [5] PENTRU ORICE CALATORIE (pe fiecare zi, daca e impartita):
      - cele mai ieftine benzinarii de pe traseu (informativ,
        preturi peco); omul alimenteaza unde si cat vrea
      - zone turistice pe o fasie larga pe langa traseu
      - zone turistice la destinatie
                      |
                      v
  [6] Buget estimat: carburant + rovinieta + cazare + activitati,
      total si / persoana
      carburant = km totali x consum / 100 x pret mediu de azi
```

**Împărțirea pe zile:**
- Exemplu, Arad → Constanța (~9–10 h): la 5 h/zi ies 2 zile (o cazare, de exemplu Sibiu); la 4 h/zi ies 3 zile (două cazări).
- Punctul de înnoptare e orașul cu cazări cel mai apropiat de momentul în care se termină orele de condus ale zilei. Au prioritate orașele unde alți utilizatori au dormit și au dat note bune.

**Traseul (stabilit pe 10 decembrie 2026):**
- Utilizatorul alege la început **punctul de plecare** și **punctul de sosire**. Sosirea e implicit aceeași cu plecarea (călătorie cu întoarcere acasă), dar se poate schimba.
- Între ele pune opririle, în ordine. Drumul înapoi poate fi altul decât dus: Arad → Deva → Craiova → București → Brașov → Arieșeni → Arad.
- Ruta se calculează o singură dată, prin toate punctele, în ordine. **Nu dublăm** distanța de dus: ar fi greșit când întoarcerea trece pe altundeva.

**Costul carburantului (stabilit pe 10 decembrie 2026):**
- Strict pentru România. Formula: **distanța totală × consumul mediu / 100 × prețul mediu de azi** al carburantului.
- Exemplu: 2.500 km × 7 L/100 km = 175 L; la 7,50 lei/L ies ~1.310 lei (~330 lei de persoană la 4 persoane).
- Nu mai planificăm unde se alimentează: fără rezervor, fără autonomie, fără prag de 20%. Costul total nu depinde de unde alimentezi.
- Alimentările reale se trec la cheltuieli, iar la final se vede estimat vs. cheltuit.
- Cine nu-și știe consumul apasă „Nu știu” și primește o valoare orientativă după tipul mașinii (mică, compactă, SUV), marcată ca estimare.

**Benzinării și zone turistice:**
- Benzinăriile apar ca listă informativă: cele mai ieftine de pe traseu, cu prețul de azi. Nu sunt un plan de alimentare.
- Zonele turistice de pe traseu se caută cu o toleranță de ocol (de exemplu maxim 20–30 de minute în plus).
- Zonele de la destinație sunt o căutare separată, în jurul destinației.

### 5.1 Recomandări: „Altții au mers pe aici”

```
   Tu:        Arad =====================================> Constanta

   Ion:       Timisoara -\
                          +=== Deva === Alba === Sibiu ===> Constanta    90%
   Maria:     Arad =========== Deva === Alba === Sibiu ===> Brasov       45%
   Andrei:    Arad ===> Oradea                                          0% (alta directie)
```

1. **Filtrare:** călătorii publice cu plecarea la cel mult **50–100 km** de a utilizatorului (PostgreSQL + PostGIS). Destinația **nu** trebuie să fie aceeași.
2. **Suprapunere:** traseul utilizatorului se împarte în puncte la câțiva km. Se numără câte puncte sunt la cel mult ~2–3 km de traseul celuilalt, iar rezultatul e un **procent de acoperire**. Sub un prag minim (propunere: 25%) călătoria nu se afișează.
3. **Clasament:** suprapunere + stele + cât de recentă e călătoria.
4. **Afișare:** doar opririle celuilalt de pe **bucata comună** (cele de dinainte de unirea traseelor nu sunt relevante), fiecare cu „adaugă la traseul meu”.

Aceasta e principala **contribuție algoritmică proprie** a lucrării.

---

## 6. Funcționalități planificate

### Web: planificare
- [ ] Cont: înregistrare, login, profil, vehiculele mele (consum, tip carburant, rovinietă valabilă până la). Planificarea ia mașina din profil și nu mai întreabă de rovinietă dacă aceasta acoperă perioada; dacă expiră în timpul călătoriei, avertizează și include costul uneia noi. Mai târziu, notificare pe telefon înainte de expirare (decizie din 16 decembrie 2026)
- [x] Planificare călătorie: punct de plecare, opriri în ordine, punct de sosire (implicit = plecarea), vehicul, număr de persoane (vehiculul se descrie în formular; din profil, după change-ul „Mașinile mele”)
- [x] Hartă Google cu traseul
- [ ] Recomandări „Alții au mers pe aici” (suprapunere trasee, secțiunea 5.1)
- [ ] Împărțire pe zile după „cât vrei să conduci pe zi”, cu cazări la punctele de înnoptare
- [ ] Cele mai ieftine benzinării de pe traseu (informativ, nu plan de alimentare)
- [x] Cost carburant: distanța totală × consum mediu × prețul mediu de azi; „Nu știu” → consum orientativ după tipul mașinii
- [ ] Zone turistice pe lângă traseu și la destinație
- [x] Adăugare / ordonare / ștergere opriri
- [ ] **Buget estimat**: carburant + rovinietă + cazare + activități, total și, dacă se împarte, pe persoană (deocamdată doar carburantul; rovinieta e amânată spre final, vezi decizia 13)
- [x] Planificare fără cont (doar calcul, plan ținut în browser), cu limită de cereri pe IP
- [ ] Salvarea călătoriei în cont

### Web: istoric și cheltuieli
- [ ] „Călătoriile mele”, cu filtre
- [ ] Detalii călătorie: traseu, opriri, **estimat față de cheltuit**
- [ ] Adăugare / editare cheltuieli pe categorii
- [ ] Statistici: cât ai cheltuit pe an / categorie / călătorie

### Android: însoțitor de călătorie
- [ ] Login cu același cont, sincronizare călătorii
- [ ] Modul „Pornește călătoria”: poziția pe harta proprie, distanța până la următoarea oprire. Tot aici se notează datele reale ale călătoriei: plecarea la „Pornește”, întoarcerea la încheiere (planificarea de pe web nu mai cere date, decizie din 1 ianuarie 2027)
- [ ] Buton „Navighează” care deschide Google Maps / Waze cu traseul și opririle
- [ ] Notificări de apropiere de opriri
- [ ] Benzinăria cea mai ieftină din apropiere / ce e în jur
- [ ] Adăugare rapidă de cheltuieli, cu poză la bon, legate automat de locul curent
- [ ] Înregistrarea kilometrilor reali parcurși
- [ ] Funcționare fără internet (date locale, sincronizare ulterioară)
- [ ] Merge și fără GPS (fără urmărire; alegere manuală a locației)

### Social
- [ ] Vizibilitate călătorie: privată / doar cu link / publică
- [ ] Membri: organizator + participanți; fiecare adaugă cheltuieli, cu calculul „cine cui datorează” (amânat: deocamdată doar organizatorul modifică, vezi decizia 14)
- [ ] Stele / note pentru călătoriile publice
- [ ] Pagină „Explorează” cu călătorii publice
- [ ] Generator de date demo (utilizatori și călătorii pe trasee reale)
- [ ] „Copiază itinerarul” (recalculat cu prețurile de azi)
- [ ] Confidențialitate: ascunderea adresei exacte de plecare, sumele afișate opțional

### Extra (dacă e timp)
- [ ] Citirea automată a sumei de pe bon (OCR)
- [ ] Grafice cu evoluția prețurilor la carburant
- [ ] Consumul real calculat din alimentările trecute (litri + km), propus pentru călătoria următoare
- [ ] Ordinea optimă a opririlor
- [ ] Catalog de modele de mașini (marcă / model / an → consum)
- [ ] Mașini electrice (stații de încărcare, preț pe kWh). Propunere: scoase din licență, trecute la „dezvoltări viitoare”

### Calitate
- [ ] Teste unitare pe logica de cost / buget / parsarea prețurilor
- [ ] Teste de integrare pe API
- [ ] Limitarea numărului de cereri, validări, CORS restrictiv, HTTPS

---

## 7. Etape de lucru

Calendar orientativ (predare la începutul verii 2027):

| Lună | Ce facem |
|---|---|
| decembrie | Curățenie + backend nou + conturi + cont Google configurat |
| ianuarie | Planificare pe web: rută, opriri, benzinării, buget estimat |
| februarie | Călătorii salvate, cheltuieli, membri + împărțirea costurilor |
| martie | Aplicația Android: login, călătorii, GPS, cheltuieli |
| aprilie | Recomandări („alții au mers pe aici”), împărțire pe zile, date demo |
| mai | Teste, finisare (inclusiv rovinieta în pagină, decizia 13); începe scrierea lucrării |
| iunie | Lucrarea scrisă, prezentarea |

Dacă rămânem în urmă, cad primele: OCR pe bonuri, funcționarea offline, ordinea optimă a opririlor.

Pașii, în detaliu:

1. **Curățenie:**
   - `.gitignore`;
   - scoaterea artefactelor din git;
   - regenerarea cheii ORS și mutarea secretelor în configurare;
   - ștergerea codului mort.
2. **Backend nou:**
   - structura pe straturi;
   - PostgreSQL;
   - conturi cu JWT;
   - entitățile principale;
   - job-ul de prețuri în fundal.
3. **Integrare Google:**
   - cont Google Cloud;
   - limită de buget și alerte;
   - rute și Places (inclusiv căutare de-a lungul traseului).
4. **Web:** refacerea frontend-ului pe pagini, cu planificare, buget, istoric și cheltuieli.
5. **Android:**
   - aplicația Expo;
   - login;
   - călătorii;
   - urmărire;
   - navigație externă;
   - cheltuieli.
6. **Social:** partajare / explorare.
7. **Teste, documentație, lucrarea scrisă.**

---

## 8. Întrebări deschise
- [x] Termenul de predare: începutul verii 2027
- [x] Model social: ambele (membri + vizibilitate)
- [x] Tema e aprobată
- [x] **Rezervorul:** nu mai e nevoie de el. Costul carburantului se calculează pe distanța totală (secțiunea 5)
- [ ] Mașinile electrice: scoase din licență? (amânat, de discutat mai târziu)
- [ ] Praguri: suprapunere minimă (25%?), lățimea fâșiei (2–3 km?)
- [x] Cheile OpenRouteService și OpenTripMap expuse în repo-ul public au fost regenerate
- [x] Cont Google Cloud cu facturare: proiect creat, cheie de server în user-secrets (`GoogleMaps:ServerApiKey`), cheie de web restricționată pe site
- [ ] Bugetul: intră și mâncarea, parcarea? (de discutat)
- [ ] Partea de grup: invitați, membri, linkuri de invitație (de discutat după ce avem planificarea)
