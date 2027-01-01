# Tasks

## 1. Prețurile la carburant (backend)

- [x] 1.1 Scrie `PecoOnlineParser` pentru căutarea pe județ (JSON-ul `rezultate`, token-ul `locationTokenPayload`, mesajul „prea multe căutări”) și pentru statistici (ultima zi din seria benzină și motorină), plus lista celor 42 de județe (numele fără diacritice, cum le folosește site-ul). Verificare: testele unitare pe paginile salvate (Arad, București, fără rezultate, limitare, statistici) trec.
- [x] 1.2 Adaugă entitățile `NationalFuelPrice` și `CountyFuelPrice`, migrarea EF, `IFuelPriceStore` (EF) și `FuelPriceQuery`. Statistica are prioritate la benzină și motorină, iar în rest se folosește mediana județelor; plus intervalul, data și „învechit” (peste 3 zile). Verificare: teste unitare pentru mediană (număr par și impar) și pentru combinarea surselor, plus teste de integrare pentru citirea din bază.
- [x] 1.3 Implementează `FuelPriceRefresher` (statistica; runda pe județe cu regula „jumătate din județe” și oprirea la limitare), `PecoOnlineClient` și `FuelPriceWorker`, înregistrat doar cu `FuelPrices:Enabled`. Verificare: teste cu o sursă falsă pentru „preluare reușită”, „pagină indisponibilă”, „site-ul limitează căutările” și „prea puține județe”, plus un test că job-ul lipsește când e dezactivat.
- [x] 1.4 Adaugă `GET /api/fuel-prices` (public) și documentează prețurile în `backend/README.md` (sursele, frecvența, mediana, `FuelPrices:*`). Verificare: testele de integrare pentru „prețuri disponibile”, „prețuri vechi” și „fără prețuri” trec.

## 2. Calculul planului (backend)

- [x] 2.1 Implementează `TripEstimator` în `Application/Planning`: costul carburantului (preț mediu cu intervalul sau preț manual), consumul orientativ din tabelul din design, totalul, costul pe persoană și rotunjirea la 2 zecimale (design, deciziile 1 și 6). Verificare: teste unitare cu exemplele din spec (2.500 km × 7 L × 7,50 lei = 1.312,50 lei; 4 persoane = 328,13 lei), consum necunoscut și preț lipsă.
- [x] 2.2 Adaugă opțiunile `Vignette:Variants`, cu prețurile pentru autoturisme pe norme de poluare (Ordinul MTI 888/2026) și data verificării în `PricesCheckedOn`, plus validarea la pornire și alegerea celei mai ieftine variante care acoperă zilele (cel mult 60). Verificare: teste unitare pentru 1, 5, 10, 11 și 60 de zile, pentru „are rovinietă”, pentru norma de poluare și pentru configurarea invalidă.
- [x] 2.3 Implementează `GoogleRoutesProvider` (`IRouteProvider`) pe Routes API, cu antetul cheii, masca de câmpuri și `TRAFFIC_UNAWARE`, plus maparea spre distanță, durată, polilinie și porțiuni (design, decizia 4). Verificare: teste cu `HttpMessageHandler` fals pentru corpul cererii, antete, maparea răspunsului și „fără rute”.
- [x] 2.4 Adaugă `POST /api/trip-plans/estimate`: validarea (puncte, cel mult 10 opriri, persoane 1–9, consum sau tip de mașină, datele în ordine, cel mult 60 de zile), 422 pentru traseu imposibil și 503 fără cheie de server. Verificare: teste de integrare cu `IRouteProvider` fals pentru fiecare scenariu din spec-ul `planificare`, inclusiv faptul că nu se scrie nimic în baza de date.
- [x] 2.5 Adaugă limita pe IP (`RateLimiter`, politica `trip-estimate`, configurabilă) cu 429, ProblemDetails și `Retry-After`. Documentează endpoint-ul, limita, rovinieta și cheia `GoogleMaps:ServerApiKey` în `backend/README.md`. Verificare: test de integrare cu limita micșorată, unde cererea de după limită primește 429 cu `Retry-After`.

## 3. Web: fundația planificării

- [x] 3.1 Mută pagina contului pe `/cont` (`AccountPage`, protejată) și pune pe `/` o pagină publică de planificare, deocamdată goală, cu antetul comun `AppHeader` („Autentificare” sau „Contul meu”). Actualizează testele existente de rute și autentificare. Verificare: testele pentru scenariile modificate din `web-conturi` (`/cont` protejat, `/` public) trec.
- [x] 3.2 Rulează `npm run api:types` pe backend-ul nou și adaugă `@vis.gl/react-google-maps`, modulul `src/maps/places.ts` (căutare restrânsă la RO, cu token de sesiune, și detaliile locului) și componenta `RouteMap` (polilinie și markere numerotate). Adaugă `VITE_GOOGLE_MAPS_API_KEY` în `.env.example` (design, decizia 8). Verificare: `npm run build` trece, iar un test arată mesajul „harta nu e configurată” fără cheie.
- [x] 3.3 Implementează `planReducer` și păstrarea planului în `localStorage` (`itinerar.plan.v1`, versionat și validat la citire), cu valorile implicite din design (decizia 9). Verificare: teste unitare pentru acțiuni (adăugare, mutare, ștergere oprire, limita de 10, sosire implicită), pentru restaurare, pentru un plan invalid ignorat și pentru „Plan nou”.

## 4. Web: pagina de planificare

- [x] 4.1 Construiește aspectul în stilul Travel-Thing (`PlannerPage.module.css`: grila `400px 1fr`, cardurile, titlurile verzi, rezultatele 65/35, coloane una sub alta sub 768 px) și secțiunea „Traseu”: plecare, opriri (adaugă, mută, șterge), „Mă întorc de unde am plecat” și sosirea. Verificare: teste pentru „Plecare cu întoarcere acasă”, „Reordonarea opririlor” și „Limita de opriri”, cu căutarea simulată.
- [x] 4.2 Adaugă secțiunile „Mașina și drumul” (carburant, consum sau „Nu știu” cu tipul mașinii, persoane, date, rovinietă și norma de poluare când nu are) și „Preț carburant” (automat, cu data și intervalul, sau manual), plus validarea dinaintea calculului. Verificare: teste pentru „Preț automat”, „Preț manual”, „Date incomplete” și „Consum necunoscut”.
- [x] 4.3 Adaugă „Calculează” și panoul de rezultate: harta cu traseul, distanța, durata, porțiunile, carburantul, rovinieta, totalul și costul pe persoană pe fundal verde deschis, cu estimările marcate și mesajul „Planul s-a schimbat. Recalculează.”. Tratează erorile 422, 429 (minutele) și prețul lipsă. Verificare: teste MSW pentru fiecare scenariu din cerința „Harta și rezultatele”.
- [x] 4.4 Actualizează `web/README.md` (cheia de hartă, API-urile Google care trebuie activate) și bifează în `docs/ITINERAR.md` (secțiunea 6) ce intră acum în planificare. Verificare: pașii din README duc la harta funcțională.

- [x] 4.5 Adaugă alegerea unui punct cu pin pe hartă (modal ca în Travel-Thing, numele din geocodarea inversă sau din coordonate) și afișează erorile căutării Google sub câmp. Verificare: teste pentru numele punctului (cu și fără geocodare) și pentru lipsa pinului fără cheie de hartă.
- [x] 4.6 Desenează dusul și întorsul separat: backend-ul trimite linia fiecărei porțiuni (`legs[].polyline`), harta le colorează diferit, cu săgeți, iar comutatorul „Traseul | Dus | Întors” alege ce se vede; rândurile din „Porțiuni” au culoarea direcției. Verificare: teste pentru direcțiile porțiunilor, comutator și linia porțiunilor din răspunsul Google.
- [x] 4.7 Refă aspectul: harta pe tot ecranul, panoul planului care crește odată cu planul („Unde pleci?”, apoi traseul ca linie cu marcaje, „Mașina și drumul” ca rezumat cu „Modifică”, „Calculează” lipit jos) și costul ca bon în dreapta; fontul Overpass, iconițele Tabler, culorile rafinate și etichetele fără majuscule. Verificare: teste pentru primul pas, rezumatul la revenire și perioada drumului, plus testele existente adaptate.
- [x] 4.8 Fă traseul mai ușor de citit: fiecare porțiune cu culoarea ei pe hartă și în „Porțiuni”, markere închise la culoare și linii cu contur alb, comutatorul „Pe hartă” cu opțiunea aleasă plină. Adaugă „Împart costul între persoane”, oprit implicit: numărul de persoane și costul pe persoană apar doar cu el. Verificare: teste pentru culorile porțiunilor, cererea cu o persoană, costul pe persoană doar la împărțire și planul salvat fără câmp.
- [x] 4.9 Scoate rovinieta din pagină (formular, rezumat, bon) și din planul salvat; cererea o dă drept valabilă, iar serverul rămâne neschimbat. Notează amânarea în `docs/ITINERAR.md` (decizia 13, etapa din mai). Verificare: test că rovinieta nu apare și că cererea are `hasValidVignette: true`, plus planul salvat cu câmpurile vechi.
- [x] 4.10 Fă costul să urmeze planul: `distanceMeters` în răspuns, costul calculat în browser (`tripCost`, ca `TripCost.cs`), traseul refăcut singur după schimbarea punctelor și fără mesajul „Recalculează”; sumele animate (`AnimatedNumber`). Verificare: teste pentru costul din browser cu exemplele din spec, rotunjire, consumul orientativ, schimbarea consumului fără cerere nouă, traseul refăcut singur, oprirea nealeasă și animația.
- [x] 4.11 Scoate datele de plecare și întoarcere din pagină, din rezumat și din planul salvat; cererea de traseu trimite ziua de azi. Notează în `docs/ITINERAR.md` că datele reale vin din Android. Verificare: testele planului gol, al planului salvat cu câmpurile vechi și al opririi goale.

## 5. Verificare de ansamblu

- [x] 5.1 Rulează `dotnet test` în `backend/`, apoi `npm run lint`, `npm run build` și `npm test` în `web/`, plus `openspec validate planificare-web --strict`. Verificare: totul trece.
- [x] 5.2 Test manual cu backend-ul real și cheile Google (confirmarea prețurilor rovinietei pe erovinieta.ro se face când rovinieta revine în pagină):
  - prețurile apar după prima actualizare, iar după prima rundă pe județe log-ul nu are județe fără rezultate (numele sunt corecte);
  - planul Arad → Deva → Sibiu → Arad, cu preț automat și manual, cu și fără împărțirea costului;
  - „Nu știu” la consum;
  - reîncărcarea paginii păstrează planul;
  - „Plan nou”;
  - `/cont` cere autentificare;
  - pagina arată ca în Travel-Thing pe ecran lat și se așază pe o coloană pe telefon.

  Verificare: fiecare pas se comportă ca în spec.

## Workflow follow-up

- Înainte de 2.3 și 3.2, în Google Cloud: activează Routes API, Maps JavaScript API și Places API (New), apoi pune restricțiile pe chei (design, Migration Plan). Cheia de web se pune în `web/.env.local`, ca `VITE_GOOGLE_MAPS_API_KEY`.
- Arhivarea change-ului se face pe același branch, ca ultim commit din PR, după testul manual.
