# Proposal

## Why

Aplicația web are acum conturi, dar nu face încă ce promite Itinerar: să planifici un drum și să vezi cât te costă. Planificarea de bază (traseu, hartă și cost estimat) e piesa de care depind toate etapele următoare: salvarea călătoriei, cheltuielile, împărțirea pe zile și recomandările.

## What Changes

- **Prețurile la carburant:** un job în fundal citește zilnic de pe peco-online.ro prețul pe țară (benzină, motorină, din pagina de statistici) și, rar, prețurile pe județe (toate carburanții, pentru GPL, premium și intervalul de variație). API-ul dă prețul pe țară cu intervalul și data lui.
- **Calculul planului:** un endpoint care nu salvează nimic primește traseul (plecare, opriri în ordine, sosire), mașina, numărul de persoane și perioada. Întoarce distanța, durata, linia traseului pentru hartă și costul estimat (carburant + rovinietă), total și pe persoană. Merge și fără cont, cu limită de cereri pe IP, pentru că apelurile Google se plătesc.
- **Rovinieta:** tabelul de prețuri pe norme de poluare (de la 1 octombrie 2026, Ordinul MTI 888/2026), completat de mână după erovinieta.ro, și alegerea celei mai ieftine variante care acoperă zilele călătoriei, când persoana nu are rovinietă valabilă (decizia 13). Pe 16 decembrie 2026, rovinieta a fost scoasă din pagină și amânată spre final; calculul de pe server rămâne.
- **Pagina de planificare** din web, în stilul din Travel-Thing:
  - formularul într-o coloană pe stânga;
  - harta Google și rezultatele într-un card pe dreapta;
  - locurile se aleg cu căutarea Google (doar în România);
  - opririle se pot adăuga, muta și șterge;
  - planul rămâne în browser între vizite.
- **BREAKING (web):** pagina de start `/` devine planificarea și e publică. Pagina contului, cu numele, emailul și deconectarea, se mută la `/cont`.

În afara change-ului: salvarea călătoriei în cont, împărțirea pe zile, benzinăriile de pe traseu, zonele turistice și recomandările.

## Capabilities

### New Capabilities
- `preturi-carburant`: preluarea zilnică a prețurilor de pe peco-online (pe țară și pe județe) și prețul pe țară pentru fiecare tip de carburant, cu intervalul și data lui.
- `planificare`: calculul unui plan de drum (traseu prin toate punctele, în ordine) și al costului estimat: carburant, rovinietă, total și pe persoană.
- `web-planificare`: pagina de planificare din aplicația web: alegerea punctelor, mașina, persoanele, perioada, harta și rezultatele.

### Modified Capabilities
- `web-conturi`: pagina de start nu mai cere autentificare; datele contului și deconectarea se mută pe pagina protejată `/cont`.

## Impact

- **Backend:**
  - entități și migrare pentru prețurile pe țară și pe județe; tabelul rovinietei stă în `appsettings.json`;
  - un serviciu în fundal (hosted service) pentru peco-online;
  - client pentru Google Routes API, cu cheia de server din user-secrets (`GoogleMaps:ServerApiKey`);
  - rate limiting pe IP;
  - endpoint-urile noi `GET /api/fuel-prices` și `POST /api/trip-plans/estimate` (în engleză, ca rutele `/auth/*` existente).
- **Web:**
  - Google Maps JavaScript API și Places, cu cheia de web din `.env.local` (`VITE_GOOGLE_MAPS_API_KEY`);
  - pagina nouă de planificare;
  - pagina de start mutată la `/cont`;
  - tipurile API regenerate.
- **Costuri Google:** fiecare calcul înseamnă o cerere Routes, iar căutarea locurilor și harta se taxează pe cheia de web. Limita pe IP și restricțiile cheilor țin costul sub control.
- **Dependență externă:** peco-online.ro, care limitează căutările automate (token pe căutare, „prea multe căutări”). De aceea, căutările pe județe sunt rare, iar prețul pe țară vine dintr-o singură pagină pe zi. Dacă site-ul se schimbă, prețurile rămân cele de la ultima actualizare reușită, iar persoana poate introduce prețul manual.
