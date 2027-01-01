# Design

## Context

Backend-ul are deja conturile, pe straturi:
- `Api`: controllere, ProblemDetails, CORS;
- `Application`: serviciile și interfețele pentru ce e extern;
- `Infrastructure`: EF Core pe PostgreSQL, Identity, email cu coadă în fundal.

Nu există încă nimic pentru prețuri, rute sau Google Maps. Cheia de server e în user-secrets, ca `GoogleMaps:ServerApiKey`. Cheia de web există în Google Cloud, dar nu e folosită încă.

Aplicația web (`web/`, change-ul `schelet-web`) are:
- Mantine, cu tema verde;
- React Router;
- TanStack Query;
- clientul generat din OpenAPI;
- sesiunea, cu `RequireAuth`.

Pagina `/` e acum pagina contului și e protejată.

Travel-Thing (`legacy/`) avea:
- prețurile de pe peco-online.ro: un POST pe `index.php` cu `carburant`, `locatie=Judet`, `nume_locatie` și `retele[]`, pentru 16 orașe. Pentru fiecare lua cel mai mic preț, apoi făcea media;
- pagina `Home`: formularul într-un card alb de 400 px pe stânga și un card cu harta (65%) și rezultatele (35%) pe dreapta. Avea fundal `#f8f9fa`, titluri `h3` în `#4caf50`, etichete cu majuscule în verde și împărțirea costului pe fundal `#e8f5e9`.

Motivația e în proposal.md, iar cerințele în `specs/`.

## Goals / Non-Goals

**Goals:**
- calculul de cost testabil fără Google și fără peco, cu toată logica în `Application`;
- un singur apel Google Routes pe calcul, în nivelul de preț cel mai ieftin;
- prețuri robuste la o benzinărie cu preț greșit sau la un județ lipsă;
- pagina de planificare în stilul Travel-Thing, peste componentele Mantine.

**Non-Goals:**
- „Mașinile mele” din profil, cu rovinieta valabilă până la o dată și avertismentul la planificare (change separat, după acesta); deocamdată, rovinieta se cere la fiecare plan;
- salvarea planului în cont, împărțirea pe zile, benzinăriile de pe traseu, zonele turistice, recomandările (change-uri separate);
- trasee în afara României (căutarea e limitată la RO; un punct ales altfel nu e blocat de server);
- prețul pe județele traversate de traseu (vezi decizia 2, alternative);
- ordinea optimă a opririlor.

## Decisions

### 1. Logica în `Application`, furnizorii în `Infrastructure`
`Application/Planning` are:
- `TripEstimator`: validarea, consumul orientativ, costul carburantului, alegerea rovinietei, totalul și costul pe persoană;
- interfața `IRouteProvider` (traseu prin puncte);
- `FuelPriceQuery` (prețul pe țară, decizia 2), peste `IFuelPriceStore`.

`Infrastructure` implementează interfețele cu Google Routes și cu EF Core. Testele unitare acoperă `TripEstimator` cu furnizori falși, iar testele de integrare înlocuiesc `IRouteProvider` cu unul fals, ca la `IGoogleSigningKeyProvider`.

- *Alternativă:* calculul direct în controller. Respinsă: logica de cost e miezul lucrării și trebuie testată izolat.

### 2. Prețurile: statistica zilnică pe țară, plus mediana pe județe
La implementare, peco-online.ro arăta altfel decât în Travel-Thing:
- fiecare căutare cere un token semnat, luat din pagină (`locationTokenPayload`: `req_action`, `req_expires`, `req_nonce`, `req_token`);
- după vreo 45 de căutări la 1,5 secunde, site-ul răspunde „Prea multe căutări într-un timp scurt”.

Planul inițial, cu 210 căutări de două ori pe zi, nu ține. Prețurile vin din două surse:

- **Pe țară, din `istoric.php` (Statistici):**
  - pagina are seria zilnică a prețului pe țară la benzină și motorină (`data2.addRow([new Date(an, lună-0, zi), benzină, motorină])`);
  - o singură cerere pe zi dă prețul de referință al celor două carburanți folosiți cel mai des;
  - se salvează ultima zi din serie, în tabelul `NationalFuelPrices` (`FuelType`, `Price`, `PriceDate`, `FetchedAt`).
- **Pe județe, din căutarea `index.php`:**
  - rezultatele vin ca JSON în pagină (`var rezultate = JSON.parse('[[rețea, lat, lng, localitate, adresă, preț], …]')`), deci parserul nu depinde de HTML;
  - pentru fiecare județ și tip, păstrăm **mediana** prețurilor din benzinării, fără cele din afara intervalului 3–20 lei;
  - tabelul e `CountyFuelPrices` (`FuelType`, `County`, `Price`, `StationCount`, `UpdatedAt`), cu cheia `(FuelType, County)`;
  - o rundă reușită pentru un tip înlocuiește într-o tranzacție toate rândurile acelui tip, iar un tip cu sub jumătate din județe rămâne neatins.

**Prețul pe țară** e prețul din statistici pentru benzină și motorină. Pentru GPL și premium, sau dacă statistica lipsește, e mediana prețurilor județene. Intervalul afișat e minimul și maximul județean, când există.

Față de Travel-Thing:
- cel mai mic preț din județ e o benzinărie anume, la care persoana rar ajunge; mediana e prețul obișnuit;
- mediana nu se mișcă din cauza unei benzinării cu preț greșit pe site;
- intervalul arată cât de mult poate varia costul, în locul unei marje fixe de ±50 de bani.

Tipurile sunt `benzina`, `motorina`, `gpl`, `benzina-premium` și `motorina-premium`, mapate pe valorile peco `Benzina_Regular`, `Motorina_Regular`, `GPL`, `Benzina_Premium` și `Motorina_Premium`.

Numele județelor sunt în forma fără diacritice („Bistrita-Nasaud”, „Caras-Severin”, „Satu Mare”, „Bucuresti” etc.). „Arad” și „Bucuresti” sunt verificate. O verificare a tuturor numelor s-a lovit de limitare, iar un nume greșit întoarce `null` fără mesaj, nu o eroare. De aceea job-ul loghează județele fără rezultate, iar testul manual verifică lista după prima rundă.

- *Alternativă:* doar statistica pe țară. Respinsă: n-ar avea GPL, premium și interval. Rămâne însă sursa principală pentru benzină și motorină, deci prețul merge și când căutările pe județe sunt limitate.
- *Alternativă:* preț ponderat cu kilometrii parcurși prin fiecare județ. Respins acum: ar cere geocodare inversă pe traseu (cereri Google în plus), iar diferența e de obicei sub intervalul afișat.

### 3. Job-urile peco: `BackgroundService`, zilnic și rar
`FuelPriceWorker` verifică o dată pe oră (și la pornire) ce e de făcut, după regulile din `FuelPriceSchedule`:
- **Statistica:** dacă prețul salvat are cel puțin 24 de ore și nu s-a încercat în ultima oră. Un eșec se reîncearcă deci după o oră.
- **Runda pe județe:** la cel puțin 24 de ore de la începutul rundei anterioare, oricum s-ar fi terminat. Trimite căutările pe rând, cu o pauză configurabilă (`FuelPrices:CountySearchDelay`, implicit 75 de secunde): 42 × 5 = 210 căutări, cam 4–5 ore. Dacă pagina spune „prea multe căutări”, runda se oprește și se reia a doua zi.

Starea fiecărui job se salvează în tabela `FuelPriceJobRuns`: începutul, starea (`Running`, `Completed`, `RateLimited`, `Failed`) și, la runda pe județe, primul tip de carburant încă nesalvat. Pauzele se păstrează și după o repornire a API-ului. O rundă întreruptă (repornire sau eroare) se reia automat, la verificarea următoare, de la tipul la care rămăsese; una oprită de limitare așteaptă ziua următoare.

Logica e în `Application`:
- `FuelPriceRefresher` aplică regula „cel puțin jumătate din județe” și calculează medianele;
- `FuelPriceQuery` combină prețurile pentru API și pentru calcul.

Infrastructura are:
- `PecoOnlineClient`, cu `HttpClient` cu cookie-uri și timeout de 30 de secunde. Ia token-ul din ultima pagină primită sau, dacă lipsește, din `index.php`. `User-Agent`-ul e sincer: `Itinerar/1.0 (proiect de licență)`;
- `PecoOnlineParser`, testat pe paginile salvate la implementare (Arad, București, fără rezultate, limitare, statistici).

Job-ul se înregistrează doar cu `FuelPrices:Enabled = true`, ca testele și CI-ul să nu trimită cereri la peco-online.

- *Alternativă:* Quartz sau Hangfire. Respinse: sunt două bucle simple, iar `BackgroundService` ajunge.

### 4. Google Routes API, nivelul Essentials
`GoogleRoutesProvider` trimite `POST https://routes.googleapis.com/directions/v2:computeRoutes`:
- cheia de server merge în antetul `X-Goog-Api-Key`;
- cererea folosește `travelMode: DRIVE`, `routingPreference: TRAFFIC_UNAWARE`, `languageCode: ro` și `units: METRIC`;
- câmpurile cerute sunt doar `routes.distanceMeters`, `routes.duration`, `routes.polyline.encodedPolyline`, `routes.legs.distanceMeters`, `routes.legs.duration` și `routes.legs.polyline.encodedPolyline` (linia fiecărei porțiuni, pentru dus și întors pe hartă).

Fără trafic și cu cel mult 10 puncte intermediare, cererea intră în nivelul Essentials, cel mai ieftin. De aici vine limita de 10 opriri din spec. Un răspuns fără rute devine `RouteNotFound`, iar API-ul îl transformă în 422.

Cheia se citește din `GoogleMaps:ServerApiKey`. Dacă lipsește, endpoint-ul de calcul răspunde 503 („planificarea nu e configurată”), iar restul API-ului pornește normal.

- *Alternativă:* Directions API (vechi). Respins: Google îl înlocuiește cu Routes, iar Routes permite cererea doar a câmpurilor de care avem nevoie.

### 5. Rovinieta din configurare
Secțiunea `Vignette:Variants` din `appsettings.json` are pentru fiecare variantă numele, numărul de zile acoperite și prețul în lei pentru fiecare normă de poluare: `Electric`, `EuroVI`, `EuroIVtoV` și `EuroUpToIII`. De la 1 octombrie 2026 (Ordinul MTI 888/2026), prețul depinde de normă, iar variantele sunt `1 zi`, `10 zile`, `30 de zile`, `60 de zile` și `12 luni` (365 de zile). Are și `PricesCheckedOn`, data la care prețurile au fost verificate.

Pe 16 decembrie 2026, erovinieta.ro (aplicație JavaScript) nu s-a putut citi automat; prețurile sunt luate din surse secundare care citează ordinul (erovinieta.net, dosar-auto.ro) și se confirmă pe erovinieta.ro la testul manual. Cererea are `emissionClass` (implicit `euroVI`); în formular apare doar când persoana nu are rovinietă.

La pornire, opțiunile se validează: măcar o variantă care acoperă 60 de zile, zilele pozitive și un preț pozitiv pentru fiecare normă. Alegerea ia cea mai ieftină variantă cu `Days ≥ zilele călătoriei`.

O călătorie poate avea cel mult 60 de zile, ca să existe mereu o variantă care o acoperă și să nu apară perioade absurde. Peste limită, cererea primește o eroare de validare pe data întoarcerii.

- *Alternativă:* tabel în baza de date. Respins: prețurile se schimbă rar, iar o modificare în configurare e mai simplă decât o migrare sau o pagină de administrare.

### 6. Contractul API
- **`GET /api/fuel-prices`**, public: pentru fiecare tip, `fuelType`, `averagePrice`, `minPrice`, `maxPrice`, `countyCount`, `updatedAt` și `isStale` (actualizat acum peste 3 zile). Tipurile fără date apar cu prețurile `null`.
- **`POST /api/trip-plans/estimate`**, public, cu limită de cereri:
  - **Cererea:**
    - `start`, `stops[]` și `end`, fiecare cu `name`, `lat`, `lng` și `placeId` opțional;
    - `fuelType`;
    - `consumption` (L/100 km) sau `carType` (`small`, `compact`, `suv`);
    - `fuelPrice`, opțional, prețul manual;
    - `people`;
    - `departureDate` și `returnDate`;
    - `hasValidVignette` și `emissionClass` (`electric`, `euroVI`, `euroIVtoV`, `euroUpToIII`, implicit `euroVI`).
  - **Răspunsul:**
    - `route`: `distanceKm`, `distanceMeters` (distanța exactă, ca web-ul să refacă costul la fel ca serverul), `durationMinutes`, `polyline` și `legs[]` (fiecare cu `distanceKm`, `durationMinutes` și `polyline`);
    - `fuel`: `consumption`, `consumptionIsEstimate`, `liters`, `pricePerLiter`, `priceSource` (`average` sau `manual`), `priceUpdatedAt`, `cost`, `costMin`, `costMax` și `missingPrice`;
    - `vignette`: `days`, `variant` și `cost`;
    - `total` și `perPerson`, ambele `null` când lipsește prețul.
  - **Erorile** sunt ValidationProblemDetails pe câmpuri, 422 pentru un traseu imposibil, 429 la limita de cereri și 503 când planificarea nu e configurată.

Sumele se rotunjesc la 2 zecimale cu `MidpointRounding.AwayFromZero`, doar la final.

Consumul orientativ (L/100 km), ca tabel în `Application`:

| | benzină | motorină | GPL |
|---|---|---|---|
| mică | 6,0 | 5,0 | 7,5 |
| compactă | 7,0 | 5,5 | 8,5 |
| SUV | 9,0 | 7,0 | 11,0 |

Variantele premium folosesc consumul variantei standard.

### 7. Limita de cereri: `RateLimiter` din ASP.NET Core
Politica `trip-estimate` e o fereastră fixă de o oră, cu 30 de cereri, partiționată după `HttpContext.Connection.RemoteIpAddress`. Valorile vin din configurarea `RateLimiting:TripEstimate`, ca testele să le poată micșora. La respingere, răspunsul e 429, cu ProblemDetails și cu `Retry-After` din metadata `RetryAfter`.

În spatele unui proxy, IP-ul real va veni din `ForwardedHeaders`, configurat la deploy.

- *Alternativă:* limită în cache-ul nostru. Respinsă: mecanismul din framework e testat și standard.

### 8. Web: harta și căutarea prin `@vis.gl/react-google-maps`
- **Hartă:** `APIProvider` încarcă Maps JavaScript API cu `VITE_GOOGLE_MAPS_API_KEY` și bibliotecile `places` și `geometry`. Harta e componenta `Map`. Traseul se desenează cu `google.maps.Polyline`, din `polyline` decodat cu `geometry.encoding.decodePath`. Punctele apar ca markere numerotate (P, 1…n, S).
- **Căutare:** folosește `AutocompleteSuggestion.fetchAutocompleteSuggestions` din Places API (New), cu `includedRegionCodes: ["ro"]` și un token de sesiune pe fiecare alegere. Rezultatele apar într-un `Autocomplete` Mantine, deci căutarea arată ca restul formularului. Coordonatele vin din `place.fetchFields({ fields: ["location", "displayName"] })`.
- **Teste:** codul Google e ascuns în spatele modulului `src/maps/places.ts` (căutare și detalii) și al componentei `RouteMap`, iar testele le simulează cu `vi.mock`.
- **Fără `VITE_GOOGLE_MAPS_API_KEY`:** în locul hărții și al căutării apare un mesaj că harta nu e configurată, iar calculul nu se poate porni.

- *Alternativă:* `PlaceAutocompleteElement`, elementul gata făcut al Google. Respins: are stilul lui, greu de potrivit cu restul paginii, și e greu de testat în jsdom.

- **Pin pe hartă:** fiecare câmp de loc are un buton 📍 care deschide un modal cu harta, ca `LocationPickerModal` din Travel-Thing: click pe hartă, apoi „Confirmă locația”. Numele vine din geocodarea inversă (`Geocoder`, Geocoding API); dacă nu se poate afla, punctul se numește după coordonate.
- **Erorile căutării** (de exemplu Places API neactivat pentru cheie) apar sub câmp, nu ca „nicio sugestie”.
- **Dus și întors:** la un drum dus-întors cu opriri, porțiunile se suprapun des (Arad → Deva → Sibiu → Arad), iar o singură linie verde nu arată pe unde se merge. Fiecare porțiune vine cu linia ei și are culoarea ei, dintr-o paletă fără verde (albastru, portocaliu, mov, roz, …), reluată după 8 porțiuni; în lista „Porțiuni”, bulina fiecărui rând are aceeași culoare. Ultima porțiune e întorsul. Dusul e mai gros și sub întors, deci pe un drum comun se văd ambele culori. Liniile au un contur alb, iar markerele sunt închise la culoare, cu margine albă: pe verdele hărții, verde pe verde nu se vedea. Săgețile arată direcția. Deasupra hărții, comutatorul „Pe hartă: Traseul | Dus | Întors” alege ce se vede; opțiunea aleasă e plină, verde închis, iar celelalte stau pe fond gri. Dacă lipsește linia vreunei porțiuni, se desenează traseul întreg, ca înainte.

### 9. Web: pagina și starea planului
- **`PlannerPage`** pe `/`, publică. `AccountPage` (fosta `HomePage`) pe `/cont`, protejată.
- **Antetul comun (`AppHeader`):** titlul „Itinerar” în verde și, în dreapta, „Autentificare” sau „Contul meu”.
- **Așezarea:** harta pe tot ecranul, sub antet. Deasupra ei plutesc două carduri albe: panoul planului în stânga (384 px) și, după calcul, bonul cu costul în dreapta (360 px). Harta își încadrează traseul lăsând loc cardurilor. Sub 900 px, harta trece sus, iar cardurile dedesubt.
- **Panoul care crește:** la început doar „Unde pleci?”. După plecare apar linia traseului, „Mașina și drumul” și „Calculează”, lipit jos în panou. „Mașina și drumul” e un rezumat (carburant și consum, împărțirea costului, preț) cu „Modifică”; e deschis când îi lipsește ceva, iar o eroare de validare a câmpurilor lui îl deschide.
- **Stilul din Travel-Thing, rafinat:** verdele `#4caf50` (accente) cu `#2e7d32` pentru text, ca titlurile să fie lizibile pe alb; textul `#1f2d27`; fundalul `#f6f8f6`; liniile `#e2e8e3`; portocaliul `#ef6c00` (estimări). Cardurile mari au `border-radius: 16px` și o umbră pe două straturi; costul pe persoană rămâne pe `#e8f5e9`. Etichetele nu mai sunt cu majuscule.
- **Font:** Overpass (variabil, prin `@fontsource-variable/overpass`, servit de aplicație, fără Google Fonts), inspirat din fontul indicatoarelor rutiere. Are ă, â, î, ș și ț, iar cifrele de lățime egală aliniază sumele. Iconițele sunt din `@tabler/icons-react`.
- **Componentele:** traseul e o linie verticală cu marcajele de pe hartă (P, 1…n, S), la fel de închise la culoare, cu margine albă; „Înapoi în …” e același marcaj, gol pe dinăuntru; linia dintre ele e gri, punctată spre întoarcere, ca să nu se confunde cu culorile porțiunilor de pe hartă; carburantul se alege din butoane alăturate; rovinieta e un comutator; costul e un bon (etichetă în stânga, sumă în dreapta, apoi totalul și costul pe persoană). Singura animație e apariția bonului, oprită la „mișcare redusă”.

- *Alternativă:* formularul pe pași (Traseu, Mașina, Cost), cu costul în locul formularului după calcul. Respins: mai lent pentru cine schimbă des valorile și recalculează.
- **Starea planului:** un reducer (`planReducer`) cu acțiuni pentru puncte, opriri și câmpuri. Se salvează în `localStorage`, la cheia `itinerar.plan.v1`, ca JSON versionat. La citire se validează, iar un plan invalid se ignoră. Datele implicite: benzină și costul neîmpărțit (2 persoane, dacă se alege împărțirea). Planul nu are date de plecare și întoarcere (1 ianuarie 2027): costul nu depinde de ele, cererea de traseu trimite ziua de azi, iar datele reale le va nota aplicația Android la pornirea și la încheierea călătoriei. Un plan salvat cu datele vechi se citește, iar câmpurile se lasă deoparte.
- **Rovinieta, amânată:** din 16 decembrie 2026 nu mai apare în pagină (formular, rezumat, bon). Cererea trimite `hasValidVignette: true`, deci serverul pune 0 lei, iar totalul e carburantul. Calculul de pe server rămâne neschimbat și testat, ca la final să se reactiveze doar pagina. Un plan salvat cu câmpurile rovinietei se citește, iar câmpurile se lasă deoparte.
- **Împărțirea costului:** implicit nu, pentru că la un drum în familie costul pe persoană nu spune nimic. Fără împărțire, numărul de persoane nu se validează și nu apare. Un plan salvat înainte de opțiune se citește cu împărțirea oprită.
- **Prețurile:** `useQuery(["fuel-prices"])`, cu `staleTime` de o oră.
- **Traseul de la server, costul în browser:** primul calcul pornește la „Calculează” (`useMutation`). Din răspuns, web-ul păstrează doar traseul, cu punctele lui. Costul (`tripCost`) se calculează la fiecare randare din `distanceMeters`, planul de acum și prețurile din `GET /api/fuel-prices`, cu formula și rotunjirea din `TripCost.cs` și consumul orientativ copiat din `TypicalConsumption`; testele folosesc aceleași exemple ca pe server, ca cele două să nu se despartă. Cererea de traseu are câmpurile de cost neutre (compactă, fără preț, o persoană, data de azi), ca un consum încă necompletat să nu blocheze traseul. API-ul rămâne complet, pentru Android.
- **Traseul refăcut singur:** după primul calcul, când punctele se schimbă și sunt toate alese, cererea pleacă singură după 700 ms, ca mai multe mutări la rând să facă o singură cerere (apelurile Google se plătesc). Între timp rămâne traseul vechi, cu „Se reface traseul…”. Cu un punct încă nealeas, harta arată punctele alese, fără linie, iar bonul spune că trebuie alese toate punctele. Dacă refacerea eșuează, mesajul serverului apare deasupra și nu se reîncearcă până nu se schimbă punctele.
- **Sumele animate:** distanța, carburantul, totalul și costul pe persoană „curg” spre valoarea nouă în 600 ms (la apariție, de la 0), cu `requestAnimationFrame`; cu „mișcare redusă” apar direct.
- *Alternativă:* un calcul nou la server la fiecare schimbare de cost. Respins: ar cere Google Routes pentru un traseu care nu s-a schimbat.

### 10. Teste
- **Backend, unitare:**
  - `TripEstimator`: exemplele din spec, consumul orientativ, prețul lipsă, rotunjirea;
  - alegerea rovinietei;
  - medianele și regula „jumătate din județe” (`FuelPriceRefresher`);
  - `PecoOnlineParser`, pe paginile salvate.
- **Backend, integrare:**
  - `GET /api/fuel-prices` cu date puse în bază;
  - `POST /api/trip-plans/estimate` cu `IRouteProvider` fals: succes, validare, 422, 503 și 429 cu limita micșorată prin configurare;
  - faptul că nu se salvează nimic.
- **Web** (Vitest + MSW, cu modulul Google simulat):
  - alegerea și reordonarea punctelor;
  - validarea;
  - prețul automat și cel manual;
  - rezultatele;
  - erorile 422 și 429;
  - prețul lipsă;
  - planul păstrat și „Plan nou”;
  - `/` public și `/cont` protejat.

## Risks / Trade-offs

- **[peco-online își schimbă pagina sau blochează cererile]** → Statistica pe țară e o singură cerere pe zi, iar județele merg rar și se opresc la primul semn de limitare. Prețurile vechi rămân. După 3 zile răspunsul le marchează ca învechite, iar persoana poate introduce prețul manual. Parserul are teste pe HTML salvat, ca o reparație să fie rapidă.
- **[Costurile Google]** → Fiecare calcul e o singură cerere Routes, în nivelul Essentials, cu limită pe IP. Cheia de web e restricționată la `http://localhost:5173` și la API-urile folosite, cu alertele de buget din Google Cloud. Căutarea folosește token-uri de sesiune, deci o alegere se taxează o dată.
- **[Mediana pe țară nu e prețul exact de pe traseu]** → Intervalul min–max arată variația, iar prețul manual rămâne disponibil.
- **[IP-ul real în spatele unui proxy]** → În dezvoltare, IP-ul e cel al proxy-ului Vite, deci limita e comună. La deploy se configurează `ForwardedHeaders`.
- **[Limita de 10 opriri]** → E pragul Essentials al Routes API. Mai multe opriri ar costa mai mult. Se poate ridica mai târziu, dacă e nevoie.
- **[Plan în `localStorage`]** → Conține doar locuri și setări, nu date de cont. E pe același dispozitiv, iar „Plan nou” îl golește.

## Migration Plan

1. **În Google Cloud:**
   - activezi Routes API, Maps JavaScript API și Places API (New);
   - restricționezi cheia de server la Routes API;
   - restricționezi cheia de web la Maps JavaScript API și Places API (New), cu referrer `http://localhost:5173/*`.
2. Pui cheia de web în `web/.env.local`, ca `VITE_GOOGLE_MAPS_API_KEY`. Nu intră în git.
3. Migrarea EF pentru `NationalFuelPrices` și `CountyFuelPrices` se aplică automat la pornire, în Development. Prețul pe țară apare la câteva secunde după prima pornire, iar intervalul și GPL-ul după prima rundă pe județe (câteva ore).
4. **Revenire:** dacă trebuie oprită planificarea, se scoate cheia de server (endpoint-ul răspunde 503). Tabelul de prețuri nu afectează conturile.
