# Tasks

## 1. Scheletul soluției

- [x] 1.1 Creează `backend/Itinerar.sln` cu proiectele `Itinerar.Api`, `Itinerar.Application`, `Itinerar.Domain`, `Itinerar.Infrastructure` (net10.0) și referințele din design (decizia 2). Verificare: `dotnet build backend` trece.
- [x] 1.2 Adaugă proiectele de teste `Itinerar.UnitTests`, `Itinerar.IntegrationTests`, `Itinerar.ArchitectureTests` (xUnit). Verificare: `dotnet test backend` rulează fără erori, cu zero teste sau doar teste de probă.
- [x] 1.3 Scrie testele de arhitectură pentru regulile de dependență: `Domain` nu referă alte proiecte, iar `Application` nu referă `Infrastructure` sau `Api`. Verificare: testele trec acum și pică dacă se adaugă temporar o referință interzisă.
- [x] 1.4 Adaugă `Directory.Build.props` (nullable, warnings as errors, analizoare) și `.gitignore`/`.editorconfig` pentru `backend/`. Verificare: build curat, fără avertismente.

## 2. Infrastructură locală și configurare

- [x] 2.1 Adaugă la rădăcină `docker-compose.yml` cu `postgres:17` și `mailpit`. Verificare: `docker compose up -d` pornește ambele servicii, iar interfața Mailpit răspunde pe portul ei.
- [x] 2.2 Configurează opțiunile tipizate (conexiune DB, JWT, SMTP, `WebBaseUrl`, origine CORS) cu validare la pornire, iar secretele în `dotnet user-secrets`. Verificare: API-ul refuză să pornească, cu mesaj clar, dacă lipsește cheia JWT.
- [x] 2.3 Adaugă `GET /health`, care verifică și conexiunea la PostgreSQL. Verificare: un test de integrare cu Testcontainers primește `200 Healthy`.
- [x] 2.4 Configurează `ProblemDetails` global, OpenAPI și Scalar (doar în Development). Verificare: `/openapi/v1.json` se generează, iar o excepție netratată întoarce `application/problem+json` fără stack trace.
- [x] 2.5 Scrie `backend/README.md` cu pașii de pornire locală (compose, user-secrets, migrări, rulare, teste). Verificare: pașii, urmați de la zero, duc la un `/health` verde.

## 3. Modelul de date și persistența

- [x] 3.1 Definește entitatea utilizator (Identity, cu `DisplayName`) și entitatea `RefreshToken` (design, decizia 5) cu `DbContext`-ul pe Npgsql. Verificare: build curat.
- [x] 3.2 Configurează Identity: parola de minimum 10 caractere, blocare după 5 încercări pentru 15 minute, email unic, confirmare obligatorie, durata token-urilor (24 h la confirmare, 1 h la resetare). Verificare: test unitar sau de integrare care citește opțiunile efective.
- [x] 3.3 Generează migrarea inițială și aplicarea automată doar în Development. Verificare: pe o bază goală, pornirea creează schema, iar testul de integrare pornește pe container curat.

## 4. Trimiterea emailurilor

- [x] 4.1 Definește `IEmailSender` în `Application` și implementarea MailKit în `Infrastructure`. Verificare: un email trimis manual apare în Mailpit.
- [x] 4.2 Adaugă coada în memorie (`Channel` + `BackgroundService`), ca endpoint-urile să răspundă înainte de trimitere. Verificare: test unitar care arată că cererea se termină fără să aștepte expeditorul.
- [x] 4.3 Scrie șabloanele de email în română (confirmare, cont deja existent, resetare) cu linkuri spre `WebBaseUrl`. Verificare: test unitar care verifică linkurile generate și codarea parametrilor.
- [x] 4.4 Adaugă expeditorul fals pentru teste, care reține mesajele. Verificare: e folosit de `WebApplicationFactory` în proiectul de integrare.

## 5. Înregistrare și confirmare email

- [x] 5.1 `POST /auth/register`: validare și creare cont neconfirmat; la email existent, același răspuns plus emailul „cont deja existent”. Verificare: teste de integrare pentru scenariile „Înregistrare reușită”, „Parolă prea scurtă” și „Email deja folosit”.
- [x] 5.2 `POST /auth/confirm-email` (ID utilizator + token din link). Verificare: teste de integrare pentru „Confirmare reușită” și „Link expirat sau invalid”, inclusiv folosirea de două ori.
- [x] 5.3 `POST /auth/resend-confirmation`, cu același răspuns pentru toate adresele. Verificare: test de integrare pentru „Retrimitere”, cu cele trei cazuri (neconfirmat, confirmat, inexistent).

## 6. Login și token de acces

- [x] 6.1 Implementează emiterea JWT (HS256, 15 min, claims din design, decizia 4) și validarea în pipeline. Verificare: teste unitare pentru claims și expirare.
- [x] 6.2 Implementează crearea refresh token-ului (aleator, hash SHA-256, sesiune nouă, `ClientType`). Verificare: test unitar care arată că în depozit ajunge doar hash-ul.
- [x] 6.3 `POST /auth/login` cu `clientType`: cookie `itinerar_rt` pentru web, body pentru mobil. Verificare: teste de integrare pentru „Autentificare reușită”, „Date greșite”, „Cont neconfirmat”, „Client web” și „Client mobil”, cu atributele cookie-ului verificate.
- [x] 6.4 Adaugă blocarea după încercări eșuate. Verificare: test de integrare pentru „Prea multe încercări”, cu ceasul controlat.
- [x] 6.5 Adaugă `GET /auth/me` ca endpoint protejat de probă. Verificare: teste de integrare pentru „Acces cu token valid” și „Acces fără token sau cu token expirat”, cu token expirat și cu token modificat.
- [x] 6.6 Configurează CORS cu credențiale doar pentru originea web. Verificare: test de integrare care arată că o origine străină nu primește `Access-Control-Allow-Credentials`.

## 7. Refresh, logout și detectarea refolosirii

- [x] 7.1 `POST /auth/refresh`: token din cookie sau body, rotire, răspuns pe canalul sesiunii. Verificare: teste de integrare pentru „Reînnoire reușită” (web și mobil) și „Refresh token expirat”.
- [x] 7.2 Detectează refolosirea și revocă toată sesiunea. Verificare: teste unitare pe lanțul T1→T2→T3 și test de integrare pentru „Token rotit folosit din nou”.
- [x] 7.3 `POST /auth/logout`: revocă sesiunea curentă și șterge cookie-ul. Verificare: test de integrare pentru „Logout”, în care o a doua sesiune rămâne validă.
- [x] 7.4 `POST /auth/logout-all`. Verificare: test de integrare pentru „Logout peste tot”, cu două sesiuni pe tipuri de client diferite.

## 8. Recuperarea parolei

- [x] 8.1 `POST /auth/forgot-password`, cu același răspuns pentru toate adresele. Verificare: test de integrare pentru „Cerere de resetare”, cu adresă existentă și inexistentă.
- [x] 8.2 `POST /auth/reset-password`: schimbă parola, revocă toate sesiunile și confirmă emailul. Verificare: teste de integrare pentru „Resetare reușită” (sesiunea veche nu mai poate face refresh) și „Link de resetare expirat”.

## 9. Securitate și verificare finală

- [x] 9.1 Verifică logarea: niciun log nu conține parole, token-uri sau hash-uri. Verificare: test de integrare care capturează logurile unui flux complet și caută valorile trimise; pentru „Parola în baza de date”, se citește direct coloana din DB.
- [x] 9.2 Rulează fluxul complet de mână: register → email în Mailpit → confirmare → login web → refresh → logout-all, documentat cu exemple în `backend/README.md`. Verificare: fiecare pas reușește pe un mediu pornit de la zero.
- [x] 9.3 Rulează `openspec validate schelet-backend-conturi --strict` și toată suita `dotnet test backend`. Verificare: ambele trec.

## Workflow follow-up

- Arhivează schimbarea după implementare și verificare (`/openspec-archive-change`).
- Următoarea schimbare: `login-google`, după crearea contului Google Cloud și a client ID-urilor OAuth.
