# Proposal

## Why

Backend-ul are conturi complete: email și parolă plus Google. Până acum însă se pot folosi doar prin curl sau Scalar, iar linkurile din emailuri (`/confirmare`, `/resetare`, `/parola-uitata`) duc la pagini care nu există. Planificarea călătoriei, următorul pas din roadmap, are nevoie de o aplicație web în care omul e deja autentificat. Scheletul web și paginile de cont vin deci primele.

## What Changes

- **Aplicație nouă în `web/`:** React + TypeScript, construită cu Vite, servită în dezvoltare pe `http://localhost:5173`. Codul vechi din `legacy/web/` rămâne doar ca referință pentru idee și culori.
- **Fundația tehnică:**
  - Mantine ca bibliotecă de componente, cu tema în verdele din aplicația veche;
  - React Router pentru pagini;
  - TanStack Query pentru cererile către API;
  - un client TypeScript generat din documentul OpenAPI al backend-ului, ca tipurile să rămână aliniate.
- **Proxy de dezvoltare:** Vite trimite mai departe la backend rutele `/auth` și `/api`. Pentru browser, aplicația și API-ul sunt atunci pe aceeași origine, așa cum cere cookie-ul de refresh `SameSite=Strict`.
- **Paginile de cont, în română, legate la endpoint-urile existente:**
  - înregistrare;
  - confirmarea emailului din link și retrimiterea confirmării;
  - autentificare cu email și parolă, cu **„Continuă cu Google”** ca buton principal (Google Identity Services);
  - parolă uitată și resetare din link;
  - o pagină de start pentru utilizatorul autentificat, cu numele lui;
  - deconectare de pe dispozitivul curent și de pe toate dispozitivele.
- **Sesiunea pe web:**
  - token-ul de acces stă doar în memorie, iar refresh token-ul doar în cookie-ul httpOnly;
  - la deschiderea aplicației, sesiunea se reia din cookie;
  - un token de acces expirat se reînnoiește fără ca omul să observe;
  - reînnoirile sunt serializate între cereri și între tab-uri, ca să nu declanșeze detectarea refolosirii din backend.
- **Teste:** Vitest și React Testing Library, cu API-ul simulat prin MSW.

**În afara acestei schimbări:**
- planificarea călătoriei, harta și cheia Maps de web;
- aplicația Android;
- deploy-ul în producție și domeniul final;
- profilul utilizatorului, cu schimbarea numelui sau a emailului.

## Capabilities

### New Capabilities
- `web-conturi`: ce face aplicația web cu contul utilizatorului: paginile de înregistrare, confirmare, autentificare (inclusiv cu Google), recuperarea parolei și deconectare, păstrarea și reînnoirea sesiunii în browser și accesul la paginile care cer autentificare.

### Modified Capabilities
<!-- Niciuna: comportamentul API-ului din „conturi” nu se schimbă. -->

## Impact

- **Cod:** apare `web/`. Backend-ul nu se schimbă: endpoint-urile `/auth/*`, `Web:BaseUrl` (`http://localhost:5173`) și căile din emailuri există deja.
- **Dependențe noi (npm):**
  - React 19, Vite, TypeScript;
  - Mantine, React Router, TanStack Query;
  - openapi-typescript și openapi-fetch;
  - Vitest, React Testing Library, MSW.
- **Unelte:** Node.js (instalat local: 26.x) și npm.
- **Configurare:** `VITE_GOOGLE_CLIENT_ID` în `web/.env.local`, care e ignorat de git. Un `web/.env.example` arată ce trebuie completat. Client ID-ul nu e secret, dar respectăm regula `.env` din proiect.
- **Documente:**
  - `web/README.md` cu pornirea locală;
  - `README.md` de la rădăcină trimite la el;
  - în `docs/ITINERAR.md`, decizia 2 se completează cu bibliotecile alese.
