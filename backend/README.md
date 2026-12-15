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
