# Itinerar – backend

API REST în .NET 10, pe straturi:

```
src/
  Itinerar.Api             controllere, configurare, middleware
  Itinerar.Application     cazuri de utilizare + interfețe pentru ce e extern
  Itinerar.Domain          entități și reguli, fără framework-uri
  Itinerar.Infrastructure  EF Core (PostgreSQL), Identity, email, JWT
tests/
  Itinerar.UnitTests
  Itinerar.IntegrationTests   API pornit în memorie + PostgreSQL în Docker (Testcontainers)
  Itinerar.ArchitectureTests  regulile de dependență dintre straturi
```

Cerințele pentru conturi sunt în `openspec/specs/conturi/spec.md`, iar deciziile de design în `openspec/changes/archive/2026-12-11-schelet-backend-conturi/design.md` (conturi și sesiuni) și `openspec/changes/archive/2026-12-11-login-google/design.md` (login cu Google).

## Diagrame

Fișierele SVG sunt în [`docs/diagrame/backend/`](../docs/diagrame/backend/).

| Diagramă | Ce arată |
|---|---|
| [Straturi](../docs/diagrame/backend/01-straturi.svg) | Cine de cine depinde: Api, Application, Domain, Infrastructure, PostgreSQL, SMTP |
| [Login și refresh](../docs/diagrame/backend/02-login-refresh.svg) | Login web, access token expirat, refresh cu cookie-ul |
| [Rotirea refresh token-ului](../docs/diagrame/backend/03-rotire-refresh-token.svg) | Lanțul A → B → C și revocarea sesiunii la refolosire |
| [Emailuri](../docs/diagrame/backend/04-emailuri.svg) | Înregistrare, coada de emailuri, confirmarea prin link |
| [Baza de date](../docs/diagrame/backend/05-baza-de-date.svg) | Tabelele `AspNetUsers`, `RefreshTokens`, `DataProtectionKeys` |

![Straturile backend-ului](../docs/diagrame/backend/01-straturi.svg)

## Ce îți trebuie

- [.NET SDK 10](https://dotnet.microsoft.com/download/dotnet/10.0)
- Docker Desktop, pornit

## Pornire locală

Toate comenzile se dau din rădăcina repo-ului.

**1. Pornește PostgreSQL și Mailpit**

```bash
docker compose up -d
```

- PostgreSQL ascultă pe **portul 5433** al mașinii, nu pe 5432, ca să nu se ciocnească de un PostgreSQL instalat local.
- Mailpit prinde toate emailurile trimise de API: <http://localhost:8025>

**2. Setează secretele (o singură dată)**

Secretele nu stau în `appsettings*.json`, ci în `dotnet user-secrets`:

```bash
cd backend/src/Itinerar.Api
dotnet user-secrets set "ConnectionStrings:Default" "Host=localhost;Port=5433;Database=itinerar;Username=itinerar;Password=itinerar_dev"
dotnet user-secrets set "Jwt:SigningKey" "<cel puțin 32 de caractere aleatoare>"
dotnet user-secrets set "GoogleMaps:ServerApiKey" "<cheia de server Google, cu Routes API activat>"
```

O cheie bună se poate genera în PowerShell cu:

```powershell
[Convert]::ToBase64String([Security.Cryptography.RandomNumberGenerator]::GetBytes(48))
```

Dacă lipsește un secret, API-ul refuză să pornească și spune exact ce cheie lipsește.

**3. Rulează API-ul**

```bash
dotnet run --project backend/src/Itinerar.Api --launch-profile http
```

În Development, schema bazei de date se creează și se actualizează automat la pornire, prin migrările EF Core.

- Stare: <http://localhost:5133/health> → `Healthy`
- Documentația API (Scalar): <http://localhost:5133/scalar/v1>
- Documentul OpenAPI: <http://localhost:5133/openapi/v1.json>

## Conturi și sesiuni: exemplu complet

Endpoint-urile sunt sub `/auth`. Contractul complet e în Scalar (<http://localhost:5133/scalar/v1>).

| Endpoint | Ce face |
|---|---|
| `POST /auth/register` | creează un cont neconfirmat și trimite emailul de confirmare (mereu `202`) |
| `POST /auth/confirm-email` | confirmă emailul cu `userId` + `token` din link |
| `POST /auth/resend-confirmation` | retrimite linkul de confirmare (mereu `202`) |
| `POST /auth/login` | deschide o sesiune; `clientType`: `web` (refresh token în cookie) sau `mobile` (în răspuns) |
| `POST /auth/google` | deschide o sesiune cu un ID token Google (`idToken` + `clientType`); creează contul sau îl leagă de cel cu același email. Răspuns ca la `login` |
| `POST /auth/refresh` | schimbă refresh token-ul pe unul nou (din cookie sau din corp) |
| `POST /auth/logout` | închide sesiunea curentă |
| `POST /auth/logout-all` | închide toate sesiunile (cere token de acces) |
| `POST /auth/forgot-password` | trimite linkul de resetare (mereu `202`) |
| `POST /auth/reset-password` | parolă nouă cu `userId` + `token` din link; închide toate sesiunile |
| `GET /auth/me` | contul autentificat (cere token de acces) |

Fluxul de mai jos a fost rulat pe mediul local (bash, cu API-ul pornit pe profilul `https`, ca să circule cookie-ul `Secure`):

```bash
API=https://localhost:7281
EMAIL=ana@example.com

# 1. Înregistrare -> 202; emailul de confirmare apare în Mailpit (http://localhost:8025)
curl -k -X POST $API/auth/register -H "Content-Type: application/json" \
  -d "{\"email\":\"$EMAIL\",\"password\":\"parola-demo-12345\",\"displayName\":\"Ana\"}"

# 2. Confirmare cu userId și token din linkul primit (token-ul decodat din URL) -> 204
curl -k -X POST $API/auth/confirm-email -H "Content-Type: application/json" \
  -d '{"userId":"<userId>","token":"<token>"}'

# 3. Login web -> 200 cu accessToken; refresh token-ul vine doar în cookie-ul itinerar_rt
curl -k -c cookies.txt -X POST $API/auth/login -H "Content-Type: application/json" \
  -d "{\"email\":\"$EMAIL\",\"password\":\"parola-demo-12345\",\"clientType\":\"web\"}"

# 4. Contul curent -> 200
curl -k -H "Authorization: Bearer <accessToken>" $API/auth/me

# 4b. Alternativ, login cu Google. ID token-ul îl dă Google Identity Services în pagina web
#     (butonul „Continuă cu Google”, client ID-ul din Google:ClientIds); aici nu se poate obține cu curl.
curl -k -c cookies.txt -X POST $API/auth/google -H "Content-Type: application/json"   -d '{"idToken":"<ID token de la Google>","clientType":"web"}'

# 5. Refresh cu cookie-ul -> 200, cookie nou (cel vechi nu mai e valid)
curl -k -b cookies.txt -c cookies.txt -X POST $API/auth/refresh

# 6. Deconectare de pe toate dispozitivele -> 204; orice refresh ulterior -> 401
curl -k -H "Authorization: Bearer <accessToken>" -X POST $API/auth/logout-all
```

Pe mobil, `clientType` e `mobile`: refresh token-ul vine în corpul răspunsului și se trimite înapoi în corp: `{"refreshToken":"..."}`.

## Calculul unui plan

`POST /api/trip-plans/estimate` (public, nu salvează nimic) primește plecarea, opririle în ordine (cel mult 10) și sosirea, fiecare cu `name`, `lat` și `lng`, plus mașina și perioada. Întoarce traseul (distanța, durata, linia pentru hartă și porțiunile) și costul estimat: carburant, rovinietă, total și pe persoană.

```bash
curl -k -X POST $API/api/trip-plans/estimate -H "Content-Type: application/json" -d '{
  "start": {"name": "Arad", "lat": 46.1866, "lng": 21.3123},
  "stops": [{"name": "Sibiu", "lat": 45.7983, "lng": 24.1256}],
  "end": {"name": "Arad", "lat": 46.1866, "lng": 21.3123},
  "fuelType": "benzina", "consumption": 7, "people": 4,
  "departureDate": "2027-07-01", "returnDate": "2027-07-05",
  "hasValidVignette": false, "emissionClass": "euroVI"
}'
```

- **Traseul** vine de la Google Routes API (nivelul Essentials, fără trafic), cu cheia de server `GoogleMaps:ServerApiKey` din user-secrets. Fără cheie, endpoint-ul răspunde 503, iar restul API-ului merge. Un traseu imposibil dă 422 (`type: RouteNotFound`).
- **Carburantul:** prețul introdus (`fuelPrice`) sau prețul mediu pe țară, cu costul la prețul județean minim și maxim. Fără consum, `carType` (`small`, `compact`, `suv`) alege un consum orientativ, marcat ca estimare. Fără preț disponibil, costul și totalul lipsesc.
- **Rovinieta:** cea mai ieftină variantă care acoperă zilele călătoriei (plecarea și întoarcerea incluse, cel mult 60), la norma de poluare dată (`electric`, `euroVI`, `euroIVtoV`, `euroUpToIII`). Tabelul e în `appsettings.json`, la `Vignette`, cu data verificării în `PricesCheckedOn`. Prețurile din 1 octombrie 2026 (Ordinul MTI 888/2026) se schimbă rar: la o modificare, se actualizează tabelul și data.
- **Limita:** cel mult 30 de calcule pe oră de pe aceeași adresă IP (`RateLimiting:TripEstimate`). Peste limită, răspunsul e 429, cu antetul `Retry-After` și `retryAfterSeconds` în corp.

## Prețurile carburanților

`GET /api/fuel-prices` (public) dă, pentru benzină, motorină, GPL, benzină premium și motorină premium: prețul pe țară, cel mai mic și cel mai mare preț județean, numărul de județe cu preț, data prețului, sursa și dacă e învechit (mai vechi de 3 zile). Un tip fără date apare cu prețurile `null`.

Prețurile vin de pe [peco-online.ro](https://www.peco-online.ro/), prin job-ul `FuelPriceWorker`, în două feluri:

- **Statistici:** pagina `istoric.php` are prețul mediu zilnic pe țară la benzină și motorină. Se citește o dată pe zi (și la pornire, dacă prețul salvat e mai vechi de o zi). O preluare eșuată păstrează prețurile vechi.
- **Rundă pe județe:** o dată pe zi, câte o căutare pentru fiecare tip și fiecare din cele 42 de județe, cu o pauză între căutări (`FuelPrices:CountySearchDelay`, implicit 75 s), pentru că site-ul limitează căutările dese. O rundă durează câteva ore. Prețul unui județ e **mediana** prețurilor din benzinării, fără valorile sub 3 lei sau peste 20 de lei. Un tip se înlocuiește doar dacă are prețuri pentru cel puțin jumătate din județe. Dacă site-ul răspunde că s-au făcut prea multe căutări, runda se oprește și se reia a doua zi.

Prețul pe țară e cel din statistici la benzină și motorină; la celelalte tipuri (sau dacă statisticile lipsesc) e mediana prețurilor județene. Intervalul min–max vine mereu din județe.

Job-ul verifică o dată pe oră dacă e ceva de făcut. Starea preluărilor se salvează în bază (`FuelPriceJobRuns`), deci o repornire a API-ului nu scurtează pauzele: statisticile se reîncearcă după o oră de la un eșec, iar o rundă nouă pe județe pornește la cel puțin 24 de ore de la începutul celei anterioare. O rundă întreruptă de o repornire se reia automat de la tipul de carburant la care rămăsese.

Job-ul pornește doar cu `FuelPrices:Enabled` = `true` (setat în `appsettings.Development.json`). În teste e oprit, ca să nu se trimită cereri la peco-online. Logul arată la fiecare rundă județele fără rezultate: dacă apare mereu același județ, numele lui din `Counties.cs` nu se potrivește cu site-ul.

## Migrări

`dotnet-ef` e instalat ca tool local (`backend/dotnet-tools.json`):

```bash
cd backend
dotnet tool restore
dotnet ef migrations add <Nume> -p src/Itinerar.Infrastructure -s src/Itinerar.Api -o Persistence/Migrations
```

Migrările se aplică automat la pornire doar când `Database:MigrateOnStartup` e `true`, adică în Development și în teste. În alte medii se aplică explicit, cu `dotnet ef database update` sau cu un script generat prin `dotnet ef migrations script`.

## Teste

```bash
dotnet test backend
```

Testele de integrare pornesc singure un container PostgreSQL, deci Docker trebuie să ruleze. Nu folosesc baza din `docker compose`.

## Configurare

| Cheie | Unde | Ce e |
|---|---|---|
| `ConnectionStrings:Default` | user-secrets | conexiunea la PostgreSQL |
| `Jwt:SigningKey` | user-secrets | cheia HS256 pentru token-urile de acces (≥ 32 de caractere) |
| `Jwt:Issuer`, `Jwt:Audience`, `Jwt:AccessTokenLifetime` | `appsettings.json` | emitentul, audiența și durata token-ului (max. 15 min) |
| `Web:BaseUrl` | `appsettings.Development.json` | aplicația web: linkurile din emailuri și originea permisă de CORS |
| `Smtp:*` | `appsettings.Development.json` | serverul SMTP: în dezvoltare Mailpit, pe `localhost:2525` (portul 1025 din container) |
| `Google:ClientIds` | `appsettings.Development.json` | OAuth Client ID-urile (web, Android) pentru care se acceptă ID token-uri Google. Nu sunt secrete. Lista goală oprește `POST /auth/google` |
| `FuelPrices:Enabled` | `appsettings.Development.json` | pornește job-ul de prețuri (peco-online.ro); oprit implicit |
| `FuelPrices:CountySearchDelay` | `appsettings.json` (opțional) | pauza dintre căutările pe județe, implicit `00:01:15` |
| `GoogleMaps:ServerApiKey` | user-secrets | cheia Google pentru Routes API (cheia de server, nu cea a hărții din web). Fără ea, calculul planului răspunde 503 |
| `Vignette:*` | `appsettings.json` | tabelul rovinietei pe norme de poluare și data verificării prețurilor |
| `RateLimiting:TripEstimate:PermitLimit`, `:Window` | `appsettings.json` (opțional) | limita de calcule pe IP, implicit 30 pe oră |
