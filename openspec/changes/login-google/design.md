# Design

## Context

Change-ul pornește de la backend-ul din `schelet-backend-conturi` (vezi `openspec/specs/conturi/spec.md` și designul arhivat):
- `SessionService` deschide sesiuni după `IAccountStore.CheckPasswordAsync`;
- `IdentityAccountStore` implementează conturile peste `UserManager<ApplicationUser>`;
- `ItinerarDbContext` moștenește `IdentityDbContext`, deci tabela `AspNetUserLogins` (furnizor, cheie, utilizator) există deja și e goală.

Răspunsul de sesiune (`SessionResponse`, cookie pe web, corp pe mobil) e construit în `AuthController` și trebuie refolosit fără schimbări. De ce facem change-ul: vezi proposal.md, Why. Cerințele sunt în spec-ul delta.

## Goals / Non-Goals

**Goals:**
- un singur loc unde se decide „ce cont corespunde acestui token Google”, testabil fără rețea;
- zero schimbări la sesiuni, refresh, logout și contractul de răspuns;
- validarea token-ului făcută cu bibliotecile JWT pe care le avem deja.

**Non-Goals:**
- fluxul OAuth cu redirect prin backend;
- folosirea token-urilor de acces Google pentru alte API-uri Google (calendar, Drive);
- revocarea sesiunilor Itinerar când utilizatorul își revocă accesul din contul Google.

## Decisions

### 1. Clientul aduce ID token-ul, backend-ul doar îl verifică
Web-ul (Google Identity Services) și Android-ul (Credential Manager) primesc direct de la Google un ID token și îl trimit la `POST /auth/google` cu `{ idToken, client }`. Backend-ul nu vorbește cu Google decât ca să-i descarce cheile publice.
- *Alternativă:* fluxul „authorization code” prin backend (`AddGoogle` din ASP.NET Core, cu redirect și cookie de corelare). Respinsă: cere secretul clientului pe server, redirecturi și un cookie de autentificare separat de JWT-ul nostru, iar pe Android nu se potrivește cu login-ul nativ.

### 2. Validare cu `JsonWebTokenHandler` și metadatele OpenID ale Google
`GoogleIdTokenValidator`, din Infrastructure, implementează `IGoogleIdTokenValidator` din Application. Folosește `JsonWebTokenHandler` (deja folosit pentru JWT-ul nostru) și un `ConfigurationManager<OpenIdConnectConfiguration>` pe `https://accounts.google.com/.well-known/openid-configuration`, care descarcă și ține în cache cheile de semnare.

Verificările făcute:
- semnătura RSA;
- emitentul `https://accounts.google.com` sau `accounts.google.com`;
- audiența, care trebuie să fie unul dintre `Google:ClientIds`;
- expirarea, cu toleranță de 30 de secunde, ca la JWT-ul nostru;
- `email_verified == true`.

Rezultatul e un `GoogleIdentity(Subject, Email, EmailVerified, Name?)` sau un refuz. Validatorul nu atinge conturile.
- *Alternativă:* pachetul `Google.Apis.Auth` (`GoogleJsonWebSignature`). Respins: dependență nouă pentru ce face deja `Microsoft.IdentityModel`, iar în teste e mai greu să-i înlocuiești cheile.

### 3. Identitatea Google se recunoaște după `sub`, nu după email
Legătura se salvează în `AspNetUserLogins` cu furnizorul `Google` și cheia `sub` (ID-ul stabil al contului Google), prin `UserManager.AddLoginAsync` și `FindByLoginAsync`. Emailul se folosește doar la prima întâlnire, ca să găsească un cont existent.

Ordinea de căutare, într-o metodă nouă `IAccountStore.SignInWithGoogleAsync(GoogleIdentity)`:
1. există un cont legat de `sub` → acel cont (scenariul „emailul contului Google s-a schimbat”);
2. altfel, există un cont cu acel email → legare (decizia 4);
3. altfel → cont nou, cu `EmailConfirmed = true` și fără `PasswordHash`. Numele vine din claim-ul `name`, altfel din partea din fața lui „@”, tăiat la 100 de caractere.

Rezultat: `GoogleSignInResult.Success(Account)`. Contul nou și legarea se fac în aceeași tranzacție cu `AddLoginAsync`. Indexul unic de pe `AspNetUserLogins` (furnizor + cheie) garantează că o identitate Google nu ajunge legată de două conturi. Dacă două cereri simultane leagă aceeași identitate, a doua prinde conflictul și citește legătura câștigătoare, ca la înregistrare.

### 4. Legarea de un cont neconfirmat șterge parola
Atacul pe care îl previne („pre-account hijacking”): cineva își face cont cu parolă pe emailul victimei și nu-l confirmă. Victima se loghează mai târziu cu Google, contul devine confirmat, iar atacatorul ar putea intra cu parola lui.

Așa că, la legarea unui cont cu `EmailConfirmed == false`:
- `RemovePasswordAsync` șterge parola;
- emailul se marchează confirmat;
- se schimbă security stamp-ul, deci orice link de confirmare sau resetare trimis înainte devine invalid.

Un cont neconfirmat nu putea avea sesiuni, deci nu e nimic de revocat. Contul confirmat își păstrează parola, pentru că proprietarul și-a dovedit deja emailul.

### 5. Sesiunea se deschide prin același cod ca la parolă
`SessionService.LoginWithGoogleAsync(idToken, clientType)` validează token-ul, apelează `SignInWithGoogleAsync`, apoi folosește același `StartSession` și aceleași token-uri ca `LoginAsync`. Partea comună se mută într-o metodă privată `OpenSessionAsync(Account, ClientType)`.

Rezultatele posibile:
- `LoginOutcome.Success`;
- `InvalidGoogleToken` → 401, cu titlul „Autentificarea cu Google a eșuat.”;
- `GoogleEmailNotVerified` → 403;
- `GoogleNotConfigured` → 404, cu ProblemDetails.

Blocarea nu se verifică pe această cale (spec: „Blocarea nu afectează autentificarea cu Google”).

### 6. Parola lipsă și fluxurile existente
Fluxurile existente se comportă corect fără modificări:
- `UserManager.CheckPasswordAsync` întoarce `false` pentru un cont fără `PasswordHash`. Login-ul cu parolă dă deci același „Email sau parolă greșită” și numără încercarea, ca la orice parolă greșită;
- `ResetPasswordAsync` setează parola și când nu exista una, deci „Am uitat parola” e calea spre prima parolă;
- înregistrarea pe un email care are cont creat prin Google trimite emailul „există deja un cont” cu link spre resetare, ca acum.

Testele de integrare le verifică explicit pe toate trei.

### 7. Configurare și dezactivare
`GoogleAuthOptions { ClientIds: string[] }`, citit din secțiunea `Google`. Client ID-urile nu sunt secrete: ID-ul web stă în `appsettings.Development.json`, iar cel de producție în variabile de mediu. Dacă lista e goală, validatorul nu descarcă nimic, iar endpoint-ul răspunde 404 („Autentificarea cu Google nu e activată.”). API-ul pornește oricum, ca testele și mediile fără Google să meargă.

### 8. Teste fără Google
- **Unitare:**
  - `SessionService.LoginWithGoogleAsync` cu un validator fals;
  - ordinea de căutare din decizia 3 cu un `IAccountStore` fals, unde se poate.
- **Integrare:**
  - `ItinerarApiFactory` înlocuiește sursa de chei a validatorului cu o cheie RSA generată în test și setează `Google:ClientIds` la un ID de test;
  - un helper `GoogleTestTokens` emite token-uri semnate cu acea cheie, cu claim-urile alese de test (`sub`, `email`, `email_verified`, `aud`, `exp`);
  - câte un test pentru fiecare scenariu din spec-ul delta, plus cele trei de la decizia 6.
- Pentru asta, validatorul primește cheile printr-o abstracție mică, `IGoogleSigningKeyProvider`: în producție vin din `ConfigurationManager`, în teste dintr-o listă fixă.

### 9. Endpoint și contract
`POST /auth/google` primește `GoogleLoginRequest(string IdToken, ClientKind Client)`, cu validare de model (token-ul e obligatoriu și are cel mult 4096 de caractere). Răspunsul e identic cu `POST /auth/login`, prin metoda `Session(...)` existentă din controller. În OpenAPI apar coduri de răspuns separate pentru 200, 400, 401, 403 și 404.

## Risks / Trade-offs

- **[ID token furat și refolosit]** Un ID token Google e valid până la o oră. Cine îl interceptează îl poate schimba pe o sesiune Itinerar. → Token-ul circulă doar prin HTTPS, direct de la Google la clientul nostru. Când facem web-ul, putem cere un `nonce` legat de pagină, verificat de backend. Deocamdată nu e cerut.
- **[Google indisponibil la descărcarea cheilor]** → `ConfigurationManager` ține cheile în cache și le reîmprospătează periodic. Fără chei, login-ul cu Google eșuează cu 401, iar login-ul cu parolă continuă să meargă.
- **[Ecranul de consimțământ în modul „Testing”]** Doar utilizatorii de test adăugați de mână se pot loga cu Google. → E suficient pentru dezvoltare și demo. Pentru publicare, cu scope-urile de bază (`openid email profile`), trecerea în producție nu cere verificare de la Google.
- **[Conturi Google cu email non-Gmail]** Un cont Google poate avea orice adresă de email. → Ne bazăm pe `email_verified`: Google îl pune doar după ce a verificat adresa.
- **[Legarea automată pe email]** Dacă cineva controlează emailul cuiva, poate intra în contul lui prin Google. → E același risc ca la „Am uitat parola”, care dă și el acces cu emailul. Nu adaugă o vulnerabilitate nouă.

## Migration Plan

Nu e nevoie de migrare: `AspNetUserLogins` există din migrarea `Initial`. La lansare:
1. se configurează ecranul de consimțământ și OAuth Client ID-ul web în Google Cloud;
2. se pune ID-ul în configurare.

Retragerea e simplă: se golește `Google:ClientIds`, iar conturile create prin Google pot intra în continuare după ce își setează o parolă.

## Open Questions

- Client ID-ul Android se adaugă în `Google:ClientIds` când facem aplicația mobilă, cu amprenta SHA-1 a cheii de semnare. Nu schimbă nimic aici.
