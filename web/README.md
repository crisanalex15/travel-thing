# Itinerar – web

Aplicația web: React 19 + TypeScript (strict) + Vite, cu Mantine pentru componente, React Router pentru pagini, TanStack Query pentru cereri și un client generat din OpenAPI-ul backend-ului.

Cerințele sunt în `openspec/specs/` (`web-conturi`, `web-planificare`), iar deciziile în design-urile change-urilor din `openspec/changes/`.

## Ce îți trebuie

- Node.js 22 sau mai nou, cu npm
- backend-ul pornit local (vezi [`backend/README.md`](../backend/README.md))

## Pornire

1. Pornește backend-ul pe profilul `http`, din rădăcina repo-ului:

   ```
   docker compose up -d
   dotnet run --project backend/src/Itinerar.Api --launch-profile http
   ```

   API-ul ascultă pe `http://localhost:5133`.

2. În `web/`, instalează pachetele și creează `.env.local` din exemplu:

   ```
   cd web
   npm install
   cp .env.example .env.local
   ```

   În `.env.local`:
   - `VITE_GOOGLE_CLIENT_ID` e client ID-ul web din `Google:ClientIds` (`backend/src/Itinerar.Api/appsettings.Development.json`). Fără el, butonul Google lipsește, iar restul aplicației merge.
   - `VITE_GOOGLE_MAPS_API_KEY` e cheia pentru hartă și căutarea locurilor (vezi [Google Maps](#google-maps)). Fără ea, planificarea arată „Harta nu e configurată”, iar locurile nu se pot căuta.

   `.env.local` e ignorat de git.

3. Pornește aplicația:

   ```
   npm run dev
   ```

   Aplicația e pe `http://localhost:5173`. Portul e fix (`strictPort`): linkurile din emailuri și originea permisă de Google depind de el.

Vite trimite `/auth` și `/api` spre backend (`server.proxy` din `vite.config.ts`), deci browserul vede o singură origine și cookie-ul de refresh (`SameSite=Strict`, `Path=/auth`) circulă fără CORS. Emailurile trimise în dezvoltare apar în Mailpit, pe `http://localhost:8025`.

## Google Maps

Planificarea (`/`) folosește două chei Google, din același proiect Google Cloud:

| Cheie | Unde | API-uri activate | Restricție |
|---|---|---|---|
| cheia de web („API MAPS JS Key”) | `web/.env.local`, `VITE_GOOGLE_MAPS_API_KEY` | Maps JavaScript API, Places API (New), Geocoding API | HTTP referrer: `http://localhost:5173/*` (și domeniul de producție) |
| cheia de server („API Routes Key”) | user-secrets backend, `GoogleMaps:ServerApiKey` | Routes API | doar API-ul Routes |

Cheia de web ajunge în browser, deci restricția pe referrer e cea care o protejează. Traseul nu se calculează în browser: pagina trimite punctele la `POST /api/trip-plans/estimate`, iar backend-ul cere traseul de la Routes API cu cheia de server.

Pași:

1. În Google Cloud Console → *APIs & Services* → *Library*, activează Maps JavaScript API, Places API (New), Geocoding API și Routes API. Dacă cheia de web are restricții de API, adaugă-le acolo pe primele trei: altfel căutarea arată sub câmp „Căutarea Google nu merge”, iar pinul pe hartă primește doar coordonatele.
2. În *Credentials*, creează (sau folosește) cele două chei și pune-le restricțiile din tabel.
3. Pune cheia de web în `web/.env.local` și cheia de server în user-secrets (`backend/README.md`), apoi repornește `npm run dev` și backend-ul.

Opțional, `VITE_GOOGLE_MAPS_MAP_ID` e un Map ID propriu (pentru markerele numerotate). Fără el se folosește `DEMO_MAP_ID`, bun pentru dezvoltare.

## Comenzi

| Comandă | Ce face |
|---|---|
| `npm run dev` | serverul de dezvoltare, pe portul 5173 |
| `npm test` | testele (Vitest + React Testing Library + MSW), o singură rulare |
| `npm run test:watch` | testele, la fiecare modificare |
| `npm run lint` | oxlint |
| `npm run build` | verificarea tipurilor și build-ul de producție în `dist/` |
| `npm run api:types` | regenerează `src/api/schema.d.ts` din `http://localhost:5133/openapi/v1.json` (backend-ul trebuie să fie pornit) |

Pe Windows, rulează testele dintr-un terminal în care calea începe cu `C:\` (majusculă). Dintr-o cale cu `c:\`, Vitest încarcă modulele de două ori și toate fișierele pică cu „Vitest failed to find the runner”.

Rulează `npm run api:types` după fiecare schimbare a API-ului și pune în commit `src/api/schema.d.ts`, ca build-ul să nu depindă de un backend pornit. Scriptul folosește `openapi-typescript` prin `npx`, cu TypeScript 5, pentru că versiunea lui nu merge încă cu TypeScript 7 din proiect.

## Structura

```
src/
  api/         clientul openapi-fetch, tipurile generate, erorile de la server
  auth/        sesiunea (token doar în memorie, reînnoire), RequireAuth, butonul Google
  components/  cadrul paginilor de cont și antetul comun
  maps/        harta (RouteMap), căutarea locurilor (places.ts) și încărcarea Maps JavaScript API
  pages/       paginile de cont, fiecare cu testele ei
  planner/     planificarea: starea planului (plan.ts), formularul, rezultatele
  test/        configurarea testelor și serverul MSW
  routes.tsx   rutele aplicației
  theme.ts     tema Mantine, în verdele Itinerar
```

## Sesiunea, pe scurt

- Token-ul de acces stă doar în memoria paginii, niciodată în `localStorage` sau `sessionStorage`. La pornire, aplicația îl cere din nou cu `POST /auth/refresh`, pe baza cookie-ului httpOnly.
- Pe un răspuns 401, clientul reînnoiește sesiunea o singură dată și repetă cererea. Cererile simultane așteaptă aceeași reînnoire, iar tab-urile se așteaptă unul pe altul prin Web Locks (`itinerar-refresh`).
- Dacă reînnoirea e refuzată, persoana ajunge la `/autentificare`, iar după login se întoarce la pagina cerută (doar căi interne).
