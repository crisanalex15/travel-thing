# Design

## Context

Backend-ul (`openspec/specs/conturi/spec.md`) expune rutele `/auth/*` pe `http://localhost:5133` (profilul `http`) și pe `https://localhost:7281`. Documentul OpenAPI e la `/openapi/v1.json`, publicat doar în Development.

Refresh token-ul de web stă în cookie-ul `itinerar_rt`: `HttpOnly`, `Secure`, `SameSite=Strict`, `Path=/auth`. Emailurile trimit la `{Web:BaseUrl}/confirmare?userId&token`, `/resetare?userId&token` și `/parola-uitata`, cu `Web:BaseUrl = http://localhost:5173` în dezvoltare. Erorile vin ca ProblemDetails, iar cele de validare ca `ValidationProblemDetails`, cu `errors` pe câmpuri. Login-ul blocat răspunde 429 cu `Retry-After`.

`legacy/web/` e o aplicație React 18 + Vite fără TypeScript strict. Paleta ei e verdele Material (`#4caf50`, nuanțele închise `#388e3c` și `#2e7d32`, fundalul `#e8f5e9`), cu text `#2c3e50` și fontul Roboto.

Pe calculator sunt Node 26 și npm 11. Motivația change-ului e în proposal.md, iar cerințele în `specs/web-conturi/spec.md`.

## Goals / Non-Goals

**Goals:**
- un schelet pe care planificarea se poate adăuga ca pagini noi, fără să schimbe fundația;
- un singur loc pentru sesiune: token, reînnoire, deconectare;
- tipurile API-ului generate, nu scrise de mână;
- comportamentul de sesiune testat automat, inclusiv reînnoirile simultane.

**Non-Goals:**
- randare pe server (SSR), aplicație instalabilă (PWA), funcționare offline;
- mai multe limbi: textele sunt în română, direct în componente;
- tema întunecată: Mantine o permite, dar o lăsăm pentru mai târziu;
- teste end-to-end în browser real (Playwright). Ultimul task e o verificare manuală.

## Decisions

### 1. Vite + React 19 + TypeScript strict, în `web/`
Proiectul pornește din șablonul oficial `react-ts` al Vite și folosește `strict: true`. Linter-ul e oxlint, cel pe care îl aduce acum șablonul, cu regulile pentru hook-uri (nu ESLint, cum plănuiam inițial). Serverul de dezvoltare rulează pe portul 5173 cu `strictPort: true`, pentru că emailurile și CORS-ul depind de acest port. Gestionarul de pachete e npm, iar `package-lock.json` intră în git. Versiunile majore sunt cele curente la implementare: Vite 8, Mantine 9, React Router 8, TanStack Query 5.
- *Alternativă:* Next.js. Respins: n-avem nevoie de randare pe server, iar backend-ul e deja separat.

### 2. Mantine, cu tema în verdele vechi
`MantineProvider` primește o culoare primară `itinerar`, adică 10 nuanțe construite în jurul lui `#4caf50`, cu `primaryShade` pe nuanța `#388e3c`, ca textul alb de pe butoane să fie lizibil. Fontul rămâne Roboto, prin `@fontsource/roboto`, fără cereri la Google Fonts. Formularele folosesc `@mantine/form`, iar mesajele `@mantine/notifications`.
- *Alternativă:* shadcn/ui + Tailwind. Respins pentru licență: fiecare componentă devine cod de întreținut în proiect, iar formularele și alegerea datelor trebuie asamblate separat.

### 3. Proxy Vite, fără CORS în dezvoltare
`server.proxy` trimite `/auth` și `/api` la `http://localhost:5133`. Pentru browser, totul vine atunci de la `http://localhost:5173`: cookie-ul `SameSite=Strict` circulă, iar `Path=/auth` se potrivește. Browserele tratează `http://localhost` ca origine sigură, deci acceptă și cookie-ul `Secure` fără HTTPS local. Clientul folosește adrese relative (`/auth/login`), deci în producție merge la fel dacă API-ul e servit pe același domeniu.
- *Alternativă:* apeluri directe spre `https://localhost:7281`, cu CORS și credențiale. Respins: cookie-ul `SameSite=Strict` nu pleacă de pe alt site, iar certificatul de dezvoltare complică pornirea.

### 4. Client generat din OpenAPI: openapi-typescript + openapi-fetch
Scriptul `npm run api:types` descarcă `http://localhost:5133/openapi/v1.json`, cu backend-ul pornit, și generează `src/api/schema.d.ts`. Fișierul generat intră în git, ca `npm run build` să nu depindă de un backend pornit. `openapi-typescript` rulează prin `npx`, cu TypeScript 5, pentru că versiunea lui actuală nu acceptă TypeScript 7 din șablon. `openapi-fetch` dă un client tipizat (`api.POST("/auth/login", { body })`) cu middleware.

TanStack Query folosește clientul în `useQuery` și `useMutation`. Interogarea `["me"]` ține contul curent.
- *Alternativă:* Orval sau un client scris de mână cu axios. Orval generează mai mult cod; clientul de mână ar duce la tipuri care se pot desincroniza de backend.

### 5. Sesiunea: un singur modul, token doar în memorie
`src/auth/session.ts` ține token-ul de acces într-o variabilă de modul și notifică abonații prin `useSyncExternalStore`. Nu există niciun apel la `localStorage` sau `sessionStorage`; un test verifică asta.

- **La pornire:** `AuthProvider` apelează o dată `POST /auth/refresh`. Pe 200 salvează token-ul și starea devine `authenticated`, pe 401 devine `anonymous`. Până atunci, `status = "loading"`, iar rutele protejate afișează un indicator de încărcare.
- **Middleware pe clientul API:**
  - adaugă `Authorization: Bearer` la cererile care nu sunt sub `/auth/`, plus la `/auth/me` și `/auth/logout-all`;
  - pe un 401, apelează `refreshOnce()` și repetă cererea o singură dată;
  - dacă și refresh-ul primește 401, starea devine `anonymous`, iar router-ul duce persoana la `/autentificare`.
- **Login și Google:** trimit `clientType: "web"`. Răspunsul aduce token-ul de acces, iar cookie-ul îl pune browserul.

### 6. O singură reînnoire, și între tab-uri
`refreshOnce()` ține promisiunea reînnoirii în curs, deci cererile simultane din același tab o așteaptă pe aceeași. Între tab-uri, reînnoirea rulează sub Web Locks API: `navigator.locks.request("itinerar-refresh", …)`.

Cookie-ul e comun tuturor tab-urilor. Al doilea tab intră după primul, deci trimite cookie-ul deja rotit. Fără asta, două tab-uri ar trimite același refresh token, iar backend-ul ar vedea o refolosire și ar închide sesiunea (riscul notat în designul `schelet-backend-conturi`). Dacă `navigator.locks` lipsește, ca în browserele foarte vechi sau în jsdom, rămâne doar serializarea din tab.
- *Alternativă:* perioadă de grație în backend pentru token-ul tocmai rotit. Respinsă acum: slăbește detectarea refolosirii, iar problema se rezolvă în client.

### 7. Rute în română, aceleași căi ca în emailuri

| Rută | Acces | Pagină |
|---|---|---|
| `/` | protejată | start: nume, email, deconectare, deconectare peste tot |
| `/autentificare` | publică | Google, apoi email și parolă; legături spre înregistrare și parolă uitată |
| `/inregistrare` | publică | înregistrare |
| `/confirmare` | publică | confirmarea din link |
| `/retrimite-confirmarea` | publică | retrimiterea confirmării |
| `/parola-uitata` | publică | cererea linkului de resetare |
| `/resetare` | publică | parola nouă din link |
| `*` | publică | pagină „nu există” |

`RequireAuth` învelește rutele protejate și duce persoana la `/autentificare?inapoi=<cale>`. După login, aplicația merge doar la căi interne, care încep cu `/` și nu cu `//`, ca să nu poată fi folosită ca redirect deschis. O persoană autentificată care deschide `/autentificare` e trimisă la `/`.

### 8. Google Identity Services
Componenta `GoogleButton` încarcă `https://accounts.google.com/gsi/client` o singură dată, inițializează `google.accounts.id` cu `VITE_GOOGLE_CLIENT_ID` și desenează butonul standard („Continuă cu Google”, în română). Callback-ul trimite `credential` la `POST /auth/google` cu `clientType: "web"`. Fără `VITE_GOOGLE_CLIENT_ID`, componenta nu desenează nimic. Erorile 401, 403 și 404 afișează titlul ProblemDetails primit.

### 9. Erorile de la server în formulare
O funcție comună transformă `ValidationProblemDetails.errors` (chei precum `Password`, `Email`) în erorile de câmp din `@mantine/form`. Restul răspunsurilor ProblemDetails devin un mesaj deasupra formularului, cu `title` și `detail`. Pentru 429, minutele de așteptare vin din `Retry-After`, rotunjite în sus.

### 10. Teste: Vitest + React Testing Library + MSW
Vitest rulează în jsdom, iar MSW simulează rutele `/auth/*`. Ce acoperă:
- modulul de sesiune: o singură reînnoire pentru cereri simultane, repetarea cererii, trecerea la `anonymous` la un refresh refuzat, nimic salvat în storage;
- `RequireAuth` și întoarcerea la pagina cerută;
- fiecare pagină de cont, pe scenariile din spec.

Butonul Google se testează cu un `google.accounts.id` simulat.

## Risks / Trade-offs

- **[Cookie `Secure` pe `http://localhost`]** Chrome, Edge și Firefox îl acceptă; un browser care nu tratează localhost ca origine sigură l-ar respinge. → Verificat la testul manual. Alternativa e să rulăm Vite cu HTTPS.
- **[Web Locks lipsă]** → Rămâne serializarea în același tab. Două tab-uri pe un browser fără Web Locks pot închide sesiunea, iar efectul e doar o nouă autentificare.
- **[Schema API învechită]** Dacă backend-ul se schimbă și nimeni nu rulează `npm run api:types`, tipurile rămân în urmă. → Scriptul e documentat în README, iar change-urile care modifică API-ul îl au ca task.
- **[Token-ul de acces se pierde la reîncărcare]** E intenționat: se reia din cookie, cu o cerere în plus la pornire.
- **[Butonul Google și politica de cookie-uri a browserului]** Google Identity Services poate fi blocat de extensii sau de setări stricte de cookie-uri. → Formularul cu email și parolă rămâne mereu disponibil.

## Migration Plan

Nu se migrează nimic: `legacy/web/` rămâne neatins până la ștergere. Pentru pornire sunt necesari backend-ul pe profilul `http` și `npm run dev` în `web/`. Nu există încă deploy.

## Open Questions

- Domeniul de producție și felul în care servim web-ul și API-ul împreună (un reverse proxy sau web-ul servit din API) se hotărăsc la deploy. Proxy-ul de dezvoltare și adresele relative merg cu ambele variante.
