# Tasks

## 1. Scheletul aplicației

- [x] 1.1 Creează `web/` din șablonul Vite `react-ts`, cu TypeScript `strict`, portul 5173 cu `strictPort` și proxy pentru `/auth` și `/api` spre `http://localhost:5133` (design, deciziile 1 și 3). Verificare: `npm run build` și `npm run lint` trec, iar `npm run dev` servește pagina pe `http://localhost:5173`.
- [x] 1.2 Adaugă Mantine (core, form, notifications), `@fontsource/roboto`, tema `itinerar` în verdele din legacy și React Router cu rutele din design (decizia 7), deocamdată ca pagini goale, plus pagina „nu există”. Verificare: fiecare rută din tabel se deschide în browser, iar o rută necunoscută arată pagina „nu există”.
- [x] 1.3 Configurează Vitest cu jsdom, React Testing Library și MSW, cu un test de probă care randează aplicația. Verificare: `npm test` trece.
- [x] 1.4 Adaugă `web/.env.example` cu `VITE_GOOGLE_CLIENT_ID`, verifică faptul că `.env.local` e ignorat și scrie `web/README.md` cu pornirea (backend pe profilul `http`, `npm install`, `.env.local`, `npm run dev`, `npm test`). Verificare: `git status` nu arată `.env.local`, iar pașii din README duc la aplicația pornită.

## 2. Clientul API și sesiunea

- [x] 2.1 Adaugă scriptul `npm run api:types` (openapi-typescript) și generează `src/api/schema.d.ts` din backend-ul pornit. Creează clientul `openapi-fetch` și `QueryClientProvider` (design, decizia 4). Verificare: `src/api/schema.d.ts` conține `/auth/google` și `/auth/login`, iar `npm run build` trece fără backend pornit.
- [x] 2.2 Implementează `src/auth/session.ts`: token în memorie, stările `loading`, `authenticated` și `anonymous`, `refreshOnce()` cu o singură promisiune în curs și Web Locks între tab-uri (deciziile 5 și 6). Verificare: teste unitare pentru reînnoiri simultane (un singur `POST /auth/refresh`), refresh refuzat (devine `anonymous`), lipsa `navigator.locks` și faptul că nimic nu ajunge în `localStorage` sau `sessionStorage`.
- [x] 2.3 Adaugă middleware-ul clientului: `Authorization: Bearer` și, pe 401, o singură reînnoire urmată de repetarea cererii. Adaugă și `AuthProvider`, care reia sesiunea la pornire. Verificare: teste MSW pentru „token expirat, cererea se repetă”, „trei cereri respinse simultan, o singură reînnoire”, „pornire cu cookie valid, autentificat” și „pornire fără cookie, neautentificat”.
- [x] 2.4 Adaugă `RequireAuth`, cu trimiterea la `/autentificare?inapoi=…` și întoarcerea doar spre căi interne, plus trimiterea persoanei autentificate de pe `/autentificare` pe `/` (decizia 7). Verificare: testele pentru scenariul „pagină protejată fără autentificare” și pentru respingerea unui `inapoi=//evil.example`.

## 3. Paginile de cont

- [x] 3.1 Adaugă funcția comună pentru erorile de la server: `ValidationProblemDetails` devin erori pe câmpuri, ProblemDetails devin un mesaj, iar 429 dă minutele din `Retry-After` (decizia 9). Verificare: teste unitare pe exemple din fiecare tip de răspuns.
- [x] 3.2 Pagina `/inregistrare` și pagina `/retrimite-confirmarea`. Verificare: teste pentru scenariile „Înregistrare trimisă”, „Parolă prea scurtă”, „Eroare de validare de la server” și „Cerere de retrimitere”.
- [x] 3.3 Pagina `/confirmare`, care confirmă automat din `userId` și `token`. Verificare: teste pentru „Link valid” și „Link invalid sau expirat”, inclusiv link fără parametri.
- [x] 3.4 Pagina `/autentificare` cu email și parolă. Verificare: teste pentru „Autentificare reușită” (cu întoarcerea la pagina cerută), „Date greșite”, „Email neconfirmat” (cu legătura spre retrimitere) și „Cont blocat temporar” (minutele afișate).
- [x] 3.5 Componenta `GoogleButton` (Google Identity Services) deasupra formularului de autentificare (decizia 8). Verificare: teste cu `google.accounts.id` simulat pentru „Autentificare reușită cu Google”, „Google refuzat de server” și „Fără client ID Google”.
- [x] 3.6 Paginile `/parola-uitata` și `/resetare`. Verificare: teste pentru „Cerere de link”, „Parolă nouă setată” și „Link de resetare invalid”.
- [x] 3.7 Pagina de start `/`, cu numele și emailul din `/auth/me`, plus deconectare și deconectare de pe toate dispozitivele. Verificare: teste pentru „Pagina de start”, „Deconectare” (după repornirea sesiunii, persoana e neautentificată) și „Deconectare de pe toate dispozitivele”.

## 4. Documentație

- [x] 4.1 Actualizează `README.md` de la rădăcină: backend-ul e .NET 10, nu 8, iar `web/` trimite la `web/README.md`. Completează decizia 2 din `docs/ITINERAR.md` cu Mantine, React Router, TanStack Query și clientul generat. Verificare: cele două fișiere descriu stiva reală.

## 5. Verificare de ansamblu

- [x] 5.1 Rulează `npm run lint`, `npm run build`, `npm test` în `web/` și `openspec validate schelet-web --strict`. Verificare: totul trece.
- [x] 5.2 Test manual cu backend-ul real (docker compose, profilul `http`) și Mailpit: înregistrare, confirmare din linkul din email, autentificare, reîncărcarea paginii (persoana rămâne autentificată), două tab-uri deschise după expirarea token-ului de acces (ambele rămân autentificate), parolă uitată și resetare, autentificare cu Google, deconectare peste tot. Verificare: fiecare pas se comportă ca în spec, inclusiv cookie-ul `Secure` pe `http://localhost`.

## Workflow follow-up

- Arhivarea change-ului se face pe același branch, ca ultim commit din PR, după testul manual.
- Pentru 5.2, `web/.env.local` trebuie să conțină `VITE_GOOGLE_CLIENT_ID`, adică client ID-ul web din `backend/src/Itinerar.Api/appsettings.Development.json`.
