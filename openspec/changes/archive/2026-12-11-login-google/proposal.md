# Proposal

## Why

Login-ul cu email și parolă cere ca omul să-și facă o parolă nouă și să-și confirme emailul înainte să intre. Majoritatea utilizatorilor au deja cont Google, deci „Continuă cu Google” scurtează intrarea în aplicație la un singur pas, pe web și pe Android. Contul Google Cloud există deja, așa că acum se poate face.

Email și parola rămân: sunt varianta de rezervă, contul cu care intri la demo și partea în care lucrarea arată munca de securitate.

## What Changes

- **Endpoint nou `POST /auth/google`:**
  - primește un ID token Google, obținut de aplicația web sau de cea Android, și tipul clientului (web sau mobil);
  - backend-ul verifică token-ul (semnătura Google, emitentul, că a fost emis pentru aplicația noastră, expirarea, emailul verificat);
  - apoi deschide o sesiune exact ca la login-ul cu parolă: același token de acces, același refresh token, pe același canal (cookie pe web, corpul răspunsului pe mobil).
- **Cont nou prin Google:** dacă nu există cont nici pentru identitatea Google, nici pentru email, se creează unul, cu emailul confirmat, numele afișat luat de la Google și fără parolă.
- **Legare automată:** dacă emailul are deja cont cu parolă, identitatea Google se leagă de el, iar omul poate intra în ambele feluri.
  - Dacă acel cont nu era confirmat, parola lui se șterge la legare. Așa nimeni nu poate pregăti dinainte un cont pe emailul altcuiva ca să intre după ce adevăratul proprietar se loghează cu Google.
- **Cont fără parolă:** un cont creat prin Google își poate seta o parolă prin fluxul existent „Am uitat parola”. Nu apare o pagină separată.
- **Configurare:** client ID-urile Google permise stau în configurare, nu în cod. Fără ele, login-ul cu Google e oprit, iar restul API-ului funcționează normal.

**În afara acestei schimbări:**
- dezlegarea contului Google;
- alți furnizori (Apple, Facebook);
- butoanele din aplicația web și din cea Android, care vin odată cu aplicațiile;
- afișarea în `/auth/me` a felurilor în care se poate loga contul.

## Capabilities

### New Capabilities
<!-- Niciuna: autentificarea cu Google ține de conturi. -->

### Modified Capabilities
- `conturi`: se adaugă autentificarea cu un cont Google, crearea contului prin Google, legarea de un cont existent cu același email și setarea unei parole pentru un cont creat fără ea. Cerințele existente rămân neschimbate.

## Impact

- **API:** endpoint nou `POST /auth/google`, cu același răspuns ca `POST /auth/login`. Endpoint-urile existente nu se schimbă.
- **Cod:**
  - în `Application`, o interfață pentru validarea ID token-ului Google și un caz de utilizare nou în sesiuni;
  - în `Infrastructure`, validarea cu cheile publice Google și legarea prin tabela de login-uri externe a Identity (`AspNetUserLogins`), care există deja;
  - fără migrare nouă de bază de date.
- **Dependențe:** niciuna nouă. Validarea folosește bibliotecile Microsoft.IdentityModel pe care le aduce deja autentificarea JWT.
- **Configurare:**
  - `Google:ClientIds` (client ID-ul web acum, cel Android mai târziu);
  - în Google Cloud, ecranul de consimțământ OAuth și un OAuth Client ID de tip Web, făcute de mână.
- **Teste:** nu vorbesc cu Google. Token-urile sunt semnate cu o cheie RSA de test, pe care testele de integrare o pun în locul cheilor Google.
- **Clienți viitori:** web-ul (Google Identity Services) și Android-ul trimit ID token-ul la `/auth/google`.
