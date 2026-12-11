# Tasks

## 1. Validarea ID token-ului Google

- [x] 1.1 Adaugă `GoogleAuthOptions` (secțiunea `Google`, `ClientIds`) și înregistrarea lui în `AddInfrastructure`. Pune un client ID web de exemplu în `appsettings.Development.json` și documentează secțiunea în tabelul de configurare din `backend/README.md` (design, decizia 7). Verificare: build curat; API-ul pornește și cu lista goală.
- [x] 1.2 Definește în Application `IGoogleIdTokenValidator`, `GoogleIdentity` și rezultatul validării (valid, invalid, email neverificat, neconfigurat). Verificare: build curat; testele de arhitectură trec, deci Application nu referă nimic din Microsoft.IdentityModel.
- [x] 1.3 Implementează în Infrastructure `GoogleIdTokenValidator` cu `JsonWebTokenHandler` și `IGoogleSigningKeyProvider`: semnătură, emitent, audiență, expirare cu 30 s toleranță, `email_verified` (design, decizia 2). Implementarea de producție a provider-ului folosește `ConfigurationManager<OpenIdConnectConfiguration>` pe metadatele Google. Verificare: teste unitare cu o cheie RSA de test pentru token valid, semnătură greșită, audiență străină, emitent străin, token expirat, `email_verified` fals și listă de client ID-uri goală.

## 2. Conturile: găsire, creare și legare prin Google

- [x] 2.1 Adaugă `IAccountStore.SignInWithGoogleAsync(GoogleIdentity)` și implementează-l în `IdentityAccountStore`, în ordinea din design (decizia 3): întâi după `sub` din `AspNetUserLogins`, apoi după email (legare), altfel cont nou confirmat, fără parolă, cu numele din Google sau din partea din fața lui „@”. Verificare: build curat; comportamentul e acoperit de testele de integrare din grupul 4.
- [x] 2.2 La legarea unui cont neconfirmat, șterge parola, confirmă emailul și schimbă security stamp-ul (design, decizia 4). Fă crearea și legarea într-o tranzacție și tratează conflictul pe indexul unic de login-uri ca la înregistrare. Verificare: testele de integrare „cont neconfirmat cu parolă” și „cerere dublă simultană” din grupul 4.

## 3. Sesiunea și endpoint-ul

- [x] 3.1 Mută deschiderea sesiunii din `SessionService.LoginAsync` într-o metodă comună și adaugă `LoginWithGoogleAsync(idToken, clientType)`, cu rezultatele din design (decizia 5). Verificare: testele unitare existente pentru `LoginAsync` trec neschimbate; teste unitare noi, cu validator și cont false, pentru succes, token invalid, email neverificat și neconfigurat.
- [x] 3.2 Adaugă `GoogleLoginRequest` și `POST /auth/google` în `AuthController`, cu răspunsul de sesiune existent și codurile 200/400/401/403/404 ca ProblemDetails (design, decizia 9). Verificare: `/openapi/v1.json` conține ruta cu cele cinci răspunsuri; un test de integrare cu corp gol primește 400.
- [x] 3.3 Adaugă `POST /auth/google` în tabelul de endpoint-uri din `backend/README.md` și în fluxul curl de exemplu, cu nota că ID token-ul vine de la Google Identity Services. Verificare: README-ul descrie ruta, iar tabelul are 11 endpoint-uri.

## 4. Teste de integrare fără Google

- [x] 4.1 În `ItinerarApiFactory`, înlocuiește `IGoogleSigningKeyProvider` cu o cheie RSA de test și setează `Google:ClientIds` la un ID de test. Adaugă helper-ul `GoogleTestTokens` pentru token-uri cu claim-uri alese (design, decizia 8). Verificare: un test „token valid, cont nou” trece fără acces la rețea.
- [x] 4.2 Scrie câte un test pentru fiecare scenariu din `specs/conturi/spec.md` al change-ului: token valid cu cont existent, token invalid, email neverificat, neconfigurat, prima autentificare, fără nume, legare de cont confirmat, legare de cont neconfirmat, email schimbat, parolă pe cont fără parolă, setarea primei parole, cont blocat. Verificare: `dotnet test backend` trece, iar fiecare test poartă numele scenariului.
- [x] 4.3 Verifică transportul pe tip de client și fluxurile existente pe conturi create prin Google: cookie fără refresh token în corp pe web, refresh token în corp pe mobil, refresh și logout pe o sesiune deschisă prin Google, înregistrare pe emailul unui cont Google (emailul „există deja un cont”), două cereri simultane cu aceeași identitate nouă (un singur cont). Verificare: testele trec.
- [x] 4.4 Extinde `SensitiveDataTests` ca ID token-ul Google să nu apară în loguri. Verificare: testul trece și pică dacă token-ul e logat temporar.

## 5. Verificare de ansamblu

- [x] 5.1 Rulează toată suita (arhitectură, unitare, integrare) și `openspec validate login-google --strict`. Verificare: totul trece, fără avertismente de build.
- [x] 5.2 Test manual cu un ID token real: cu OAuth Client ID-ul web din Google Cloud și o pagină HTML minimă (Google Identity Services) servită pe `http://localhost:5173`, ID token-ul primit merge la `POST /auth/google`, apoi la `/auth/me`. Verificare: `/auth/me` întoarce contul Google; pagina de test nu intră în repo.

## Workflow follow-up

- Arhivarea change-ului după ce PR-ul e aprobat și are merge.
- Pentru 5.2 trebuie făcute de mână, în Google Cloud, ecranul de consimțământ OAuth (modul „Testing”, cu tine ca utilizator de test) și OAuth Client ID-ul de tip Web.
