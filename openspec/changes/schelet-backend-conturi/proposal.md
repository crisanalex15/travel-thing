# Proposal

## Why

Itinerar nu are încă backend: codul vechi din `legacy/` e un monolit .NET 8 cu pagini Razor, SQLite și fără conturi pentru API. Aproape tot ce urmează (călătorii, cheltuieli, partajare, aplicația Android) depinde de un API cu utilizatori autentificați, așa că scheletul și conturile vin primele. Alegem **.NET 10**, pentru că .NET 8 și .NET 9 au ieșit din suport pe 10 noiembrie 2026, iar .NET 10 e LTS până în noiembrie 2028, adică acoperă predarea lucrării.

## What Changes

- Soluție nouă `backend/` pe .NET 10, pe straturi: `Itinerar.Api`, `Itinerar.Application`, `Itinerar.Domain`, `Itinerar.Infrastructure`, plus proiecte de teste.
- PostgreSQL cu EF Core, pornit local prin `docker-compose.yml`. Secretele (conexiunea, cheia JWT, datele SMTP) stau în `dotnet user-secrets`.
- Conturi cu **email și parolă** pe ASP.NET Core Identity, fără interfața Razor:
  - înregistrare cu **confirmarea emailului**;
  - login;
  - „am uitat parola” cu resetare prin email.
- Sesiuni cu **JWT de acces** (durată scurtă) și **refresh token**:
  - refresh token-ul e salvat hash-uit și rotit la fiecare folosire;
  - refolosirea unui token vechi e detectată și revocă toată familia lui;
  - se poate face logout de pe dispozitivul curent sau de pe toate.
- Două moduri de transport pentru refresh token:
  - **cookie httpOnly** pentru web;
  - **corpul cererii** pentru aplicația mobilă.
- Trimiterea emailurilor printr-o interfață, cu SMTP în spate (un server de test în dezvoltare).
- Documentarea API-ului (OpenAPI) și un endpoint de stare (`/health`).

**În afara acestei schimbări:**
- login cu Google, care vine în schimbarea următoare, `login-google`, după ce există contul Google Cloud și client ID-urile OAuth;
- entitățile de călătorie;
- frontend-ul.

## Capabilities

### New Capabilities
- `conturi`: crearea și confirmarea contului, autentificarea cu email și parolă, sesiunile (token de acces, refresh token, logout) și recuperarea parolei.

### Modified Capabilities
<!-- Nu există specificații anterioare. -->

## Impact

- **Cod:** apare `backend/`. Din `legacy/backend/` nu se copiază nimic; codul vechi rămâne doar ca referință.
- **Dependențe noi:**
  - .NET 10 SDK;
  - Npgsql.EntityFrameworkCore.PostgreSQL;
  - Microsoft.AspNetCore.Identity.EntityFrameworkCore;
  - Microsoft.AspNetCore.Authentication.JwtBearer;
  - o bibliotecă SMTP (MailKit);
  - Testcontainers pentru teste.
- **Infrastructură:** Docker e necesar pentru Postgres, local și în teste.
- **Documente:**
  - în `docs/ITINERAR.md`, decizia #1 trece pe .NET 10;
  - `openspec/config.yaml` încă menționează .NET 8 și trebuie actualizat separat.
- **Clienți viitori:** web-ul și aplicația Android vor folosi endpoint-urile `/auth/*` definite aici.
