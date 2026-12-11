# Design

## Context

Nu există încă backend nou. În `legacy/backend/` e un monolit .NET 8 cu Razor, SQLite și Identity UI, păstrat doar ca referință. Pe mașina de dezvoltare sunt instalate .NET SDK 10 și Docker, dar nu și PostgreSQL. Motivația e în proposal.md (secțiunea „Why”), iar comportamentul cerut e în `specs/conturi/spec.md`.

Aceeași autentificare trebuie să servească doi clienți foarte diferiți: o aplicație web (React, în browser) și una Android (Expo), plus login-ul cu Google, care vine în schimbarea următoare.

## Goals / Non-Goals

**Goals:**
- Un schelet pe straturi în care regulile de dependență se respectă de la început și pot fi verificate prin teste.
- Un singur tip de sesiune (JWT propriu + refresh token), indiferent de clientul care se autentifică sau de metoda de login. Login-ul cu Google se va conecta tot aici.
- Teste de integrare pe un PostgreSQL real, nu pe o bază în memorie.

**Non-Goals:**
- Roluri și permisiuni. Accesul la date pe călătorie (membri, partajare) vine cu entitățile de călătorie.
- Autentificare în doi pași (2FA).
- Deploy în producție. Aici avem doar mediul local și teste.

## Decisions

### 1. .NET 10, nu 8 sau 9
.NET 8 (LTS) și .NET 9 (STS, cu suportul prelungit la 24 de luni) au ieșit amândouă din suport pe 10 noiembrie 2026. .NET 10 e LTS până în noiembrie 2028.
- *Alternativă:* .NET 8, pe care îl cunoaștem din codul vechi. Respinsă: lucrarea ar fi predată pe un framework fără actualizări de securitate.

### 2. Patru proiecte, dependențe spre interior
```
  Itinerar.Api  ------------> Itinerar.Application ----> Itinerar.Domain
       |                              ^
       +----> Itinerar.Infrastructure-+   (implementează interfețele din Application)
```
- `Domain`: entități și reguli, fără referințe la framework-uri.
- `Application`: cazurile de utilizare (înregistrare, login, refresh...) și interfețele pentru ce e extern: stocarea token-urilor, trimiterea emailurilor, ceasul.
- `Infrastructure`: EF Core, Identity, MailKit, emiterea JWT.
- `Api`: controllere, configurare, middleware.

Un test de arhitectură verifică regulile de dependență: `Domain` nu referă nimic, iar `Application` nu referă `Infrastructure`.
- *Alternativă:* un singur proiect cu foldere. E mai puțin cod, dar regulile n-ar mai putea fi verificate automat. Respinsă, pentru că arhitectura curată e un punct al lucrării.
- *Alternativă:* Vertical Slice. E un model bun, dar e mai greu de pus în corespondență cu diagrama din `docs/ITINERAR.md`. Îl putem folosi în interiorul `Application`, cu câte un folder pe caz de utilizare.

### 3. ASP.NET Core Identity doar pentru parole și blocare, fără UI și fără `MapIdentityApi`
Folosim `UserManager` / `SignInManager` pentru:
- hash-ul parolelor (PBKDF2);
- blocarea după încercări eșuate;
- token-urile de confirmare și de resetare.

Fluxul de sesiuni e scris de noi.
- *Alternativă:* `MapIdentityApi`. Emite token-uri opace proprii, nu JWT, are endpoint-uri fixe și nu știe de cookie pentru web și body pentru mobil. Respinsă.
- *Alternativă:* totul de mână (BCrypt + tabel propriu). Respinsă: ar însemna să reimplementăm exact partea cea mai riscantă.

### 4. Token de acces: JWT semnat HS256, 15 minute
Claims: `sub` (ID-ul userului), `email`, `jti`, `iat`, `exp`. Cheia de semnare are cel puțin 256 de biți și stă în user-secrets.

Validăm emitentul, audiența, durata de viață și semnătura, cu o toleranță de ceas de 30 de secunde.
- *Alternativă:* RS256 cu pereche de chei. E util când alte servicii trebuie să verifice token-ul fără secret. Aici avem un singur API, așa că HS256 e mai simplu. Se poate schimba fără impact asupra clienților.

### 5. Refresh token: opac, hash-uit, rotit, grupat pe sesiune
Tabelul `RefreshTokens` are coloanele:
- `Id`;
- `UserId`;
- `SessionId` (familia);
- `TokenHash` (SHA-256);
- `CreatedAt`, `ExpiresAt`;
- `ReplacedById`;
- `RevokedAt`, `RevokedReason`;
- `ClientType` (web sau mobil).

Fiecare token e un șir aleator de 32 de octeți, codat Base64Url.

```
  login ----> T1 (sesiune S)
  refresh T1 ----> T1.ReplacedBy = T2, întoarce T2
  refresh T2 ----> T3
  refresh T1 (din nou!) --> T1 e deja înlocuit --> revocă tot S (T1, T2, T3)
```
- SHA-256 e suficient (fără sare sau algoritm lent) pentru că token-ul e aleator, cu 256 de biți de entropie. Nu poate fi ghicit dintr-un dicționar, ca o parolă.
- „Logout peste tot” revocă toate rândurile active ale userului.
- Resetarea parolei face același lucru.
- *Alternativă:* refresh token tot JWT, fără stocare. Respinsă: nu ar mai putea fi revocat și n-am putea detecta refolosirea.

### 6. Canal după tipul clientului
`POST /auth/login` primește `clientType: "web" | "mobile"`, iar tipul se salvează pe sesiune. Endpoint-urile `refresh` și `logout` caută token-ul întâi în cookie, apoi în body, și răspund pe canalul salvat al sesiunii, nu pe cel declarat în cerere.

Cookie-ul:
- se numește `itinerar_rt`;
- are `HttpOnly`, `Secure`, `SameSite=Strict`;
- are `Path=/auth`, ca să nu plece la fiecare cerere.

Pe web, accesul cu credențiale (cookie) e permis prin CORS doar pentru originea web configurată.
- *Alternativă:* totul în body, inclusiv pe web, cu token-ul în `localStorage`. Respinsă: orice XSS ar fura sesiunea pe termen lung.

### 7. Prevenirea enumerării conturilor
Înregistrarea, retrimiterea confirmării și „am uitat parola” răspund identic indiferent dacă adresa există. Trimiterea emailului se face după răspuns, printr-o coadă în memorie (`Channel` + `BackgroundService`), ca nici timpul de răspuns să nu trădeze rezultatul.
- *Compromis:* dacă procesul se oprește, emailurile din coadă se pierd. E acceptabil acum; utilizatorul poate cere retrimiterea. O coadă persistentă (tabel outbox) se poate adăuga mai târziu.

### 8. Email: interfață `IEmailSender` + MailKit
- **În dezvoltare:** SMTP către **Mailpit**, pornit în `docker-compose.yml`, care prinde toate emailurile local și le arată într-o interfață web.
- **În teste:** un `IEmailSender` fals care reține mesajele, ca testele să poată extrage linkurile.
- **În producție:** orice SMTP (de ex. Brevo), configurat prin secrete.

Linkurile din email duc la paginile web (`{WebBaseUrl}/confirmare?...`, `/resetare?...`), care apelează API-ul.
- *Alternativă:* Mailtrap (serviciu online). Respinsă pentru dezvoltare: Mailpit nu cere cont și rulează local.

### 9. PostgreSQL în Docker Compose, migrări EF Core
`docker-compose.yml` la rădăcină pornește `postgres:17` și `mailpit`. Schema se creează prin migrări EF Core, aplicate automat la pornire **doar în Development**. În alte medii se aplică explicit.

Conexiunea stă în user-secrets. Valorile din `docker-compose.yml` sunt doar pentru dezvoltarea locală.

### 10. Teste
- **Unitare (xUnit):** logica din `Application`, de exemplu rotirea și detectarea refolosirii, cu depozite false.
- **De integrare:** `WebApplicationFactory` + **Testcontainers** (PostgreSQL real), câte un test pentru fiecare scenariu din `specs/conturi/spec.md`.
- **De arhitectură:** regulile de dependență de la decizia 2.

### 11. Contract de erori
Toate erorile se întorc ca `ProblemDetails` (RFC 9457). Erorile de validare se întorc ca `ValidationProblemDetails`, cu câmpurile greșite. Documentația API e generată cu OpenAPI-ul integrat în .NET 10 și se poate citi într-o interfață (Scalar) doar în Development.

### 12. Resetarea parolei confirmă emailul
Dacă cineva a primit linkul de resetare pe email și l-a folosit, adresa e dovedit a lui. De aceea un cont neconfirmat devine confirmat după resetare (vezi specificația). Asta evită situația în care cineva își resetează parola și apoi tot nu se poate loga.

### 13. Decizii luate la implementare
- **PostgreSQL pe portul 5433.** Containerul din `docker-compose.yml` publică portul 5433, nu 5432, pentru că pe calculatorul de dezvoltare un PostgreSQL instalat direct în Windows ocupă deja 5432. Connection string-ul din user-secrets folosește 5433.
- **Concurență pe `xmin` la rotire.** Rândul de refresh token are control de concurență pe coloana de sistem `xmin` din PostgreSQL. Dacă două cereri rotesc același token simultan, a doua primește conflict și e tratată ca refolosire (decizia 5), în loc să creeze încă un token valid în sesiune.
- **429 la cont blocat.** Login-ul pe un cont blocat răspunde `429 Too Many Requests` cu antetul `Retry-After`. Compromis acceptat: răspunsul arată că emailul are cont, dar omul află de ce nu poate intra și cât să aștepte. Celelalte rute de cont rămân fără enumerare (decizia 7). Ca să nu se vadă nici din timpul de răspuns dacă emailul există, login-ul pe un email inexistent calculează totuși un hash de parolă.

## Risks / Trade-offs

- **[Cheia JWT compromisă]** Oricine ar putea emite token-uri. → Cheia stă doar în secrete, are cel puțin 256 de biți, iar token-urile de acces trăiesc doar 15 minute. Rotirea cheii invalidează doar token-urile de acces, nu sesiunile.
- **[Cookie `SameSite=Strict` cu web-ul pe alt domeniu decât API-ul]** Cookie-ul nu s-ar trimite. → Web-ul și API-ul trebuie să fie pe același site. În dezvoltare, Vite face proxy pentru `/api` și `/auth` către backend. În producție folosim același domeniu sau subdomenii ale lui.
- **[Cursă la refresh]** Două tab-uri reînnoiesc simultan cu același token, iar al doilea arată ca o refolosire și închide sesiunea. → Pe web, refresh-ul se face o singură dată, partajat între cereri. Dacă apare des, adăugăm o perioadă de grație de câteva secunde pentru token-ul tocmai înlocuit.
- **[Emailuri pierdute la restart]** Vezi decizia 7. → Utilizatorul poate cere retrimiterea.
- **[Tabelul de refresh token-uri crește]** → Un job periodic șterge rândurile expirate sau revocate mai vechi de 30 de zile. Poate veni mai târziu, împreună cu job-ul de prețuri.

## Migration Plan

Nu migrăm nimic. Datele și utilizatorii din `legacy/` (SQLite) nu se preiau. Noul backend pornește cu o bază goală, iar `legacy/backend/` rămâne neatins până la ștergerea lui.

## Open Questions

- Furnizorul SMTP pentru producție (Brevo sau altul): se alege la deploy și nu schimbă nimic aici.
- Domeniul final al web-ului și al API-ului: influențează doar configurarea CORS și a cookie-ului.
