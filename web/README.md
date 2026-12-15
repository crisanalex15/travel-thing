# Itinerar – web

Aplicația web: React 19 + TypeScript (strict) + Vite, cu Mantine pentru componente, React Router pentru pagini, TanStack Query pentru cereri și un client generat din OpenAPI-ul backend-ului.

Cerințele sunt în `openspec/specs/web-conturi/spec.md`, iar deciziile în `openspec/changes/archive/2026-12-15-schelet-web/design.md`.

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

   În `.env.local`, `VITE_GOOGLE_CLIENT_ID` e client ID-ul web din `Google:ClientIds` (`backend/src/Itinerar.Api/appsettings.Development.json`). Fără el, butonul Google lipsește, iar restul aplicației merge. `.env.local` e ignorat de git.

3. Pornește aplicația:

   ```
   npm run dev
   ```

   Aplicația e pe `http://localhost:5173`. Portul e fix (`strictPort`): linkurile din emailuri și originea permisă de Google depind de el.

Vite trimite `/auth` și `/api` spre backend (`server.proxy` din `vite.config.ts`), deci browserul vede o singură origine și cookie-ul de refresh (`SameSite=Strict`, `Path=/auth`) circulă fără CORS. Emailurile trimise în dezvoltare apar în Mailpit, pe `http://localhost:8025`.

## Comenzi

| Comandă | Ce face |
|---|---|
| `npm run dev` | serverul de dezvoltare, pe portul 5173 |
| `npm test` | testele (Vitest + React Testing Library + MSW), o singură rulare |
| `npm run test:watch` | testele, la fiecare modificare |
| `npm run lint` | oxlint |
| `npm run build` | verificarea tipurilor și build-ul de producție în `dist/` |
| `npm run api:types` | regenerează `src/api/schema.d.ts` din `http://localhost:5133/openapi/v1.json` (backend-ul trebuie să fie pornit) |

Rulează `npm run api:types` după fiecare schimbare a API-ului și pune în commit `src/api/schema.d.ts`, ca build-ul să nu depindă de un backend pornit. Scriptul folosește `openapi-typescript` prin `npx`, cu TypeScript 5, pentru că versiunea lui nu merge încă cu TypeScript 7 din proiect.

## Structura

```
src/
  api/         clientul openapi-fetch, tipurile generate, erorile de la server
  auth/        sesiunea (token doar în memorie, reînnoire), RequireAuth, butonul Google
  components/  cadrul paginilor de cont
  pages/       paginile, fiecare cu testele ei
  test/        configurarea testelor și serverul MSW
  routes.tsx   rutele aplicației
  theme.ts     tema Mantine, în verdele Itinerar
```

## Sesiunea, pe scurt

- Token-ul de acces stă doar în memoria paginii, niciodată în `localStorage` sau `sessionStorage`. La pornire, aplicația îl cere din nou cu `POST /auth/refresh`, pe baza cookie-ului httpOnly.
- Pe un răspuns 401, clientul reînnoiește sesiunea o singură dată și repetă cererea. Cererile simultane așteaptă aceeași reînnoire, iar tab-urile se așteaptă unul pe altul prin Web Locks (`itinerar-refresh`).
- Dacă reînnoirea e refuzată, persoana ajunge la `/autentificare`, iar după login se întoarce la pagina cerută (doar căi interne).
