# conturi Specification

## Purpose

Permite unei persoane să-și creeze un cont Itinerar, să se autentifice în siguranță de pe web și de pe Android cu același cont, să-și gestioneze sesiunile și să-și recupereze parola.

## Requirements

### Requirement: Înregistrare cu email și parolă
Sistemul SHALL permite crearea unui cont pe baza unei adrese de email, a unei parole și a unui nume afișat. Parola MUST avea cel puțin 10 caractere. Contul nou e neconfirmat, iar sistemul trimite un email de confirmare. Răspunsul MUST fi același indiferent dacă emailul era deja folosit, ca să nu dezvăluie ce adrese au cont.

#### Scenario: Înregistrare reușită
- **WHEN** o persoană trimite un email nefolosit, o parolă validă și un nume afișat
- **THEN** sistemul creează un cont neconfirmat, trimite un email cu link de confirmare și răspunde cu succes

#### Scenario: Parolă prea scurtă
- **WHEN** o persoană trimite o parolă cu mai puțin de 10 caractere
- **THEN** sistemul refuză cererea cu o eroare de validare care spune ce regulă nu e respectată și nu creează contul

#### Scenario: Email deja folosit
- **WHEN** o persoană se înregistrează cu un email care are deja cont
- **THEN** sistemul răspunde la fel ca la o înregistrare reușită, nu creează un al doilea cont și trimite pe acel email un mesaj că există deja un cont, cu un link către resetarea parolei

### Requirement: Confirmarea emailului
Sistemul SHALL confirma un cont doar pe baza linkului din emailul de confirmare. Linkul MUST expira după 24 de ore și MUST putea fi folosit o singură dată. O persoană SHALL putea cere retrimiterea emailului de confirmare, fără ca răspunsul să dezvăluie dacă adresa are cont.

#### Scenario: Confirmare reușită
- **WHEN** o persoană deschide un link de confirmare valid și neexpirat
- **THEN** contul devine confirmat

#### Scenario: Link expirat sau invalid
- **WHEN** o persoană folosește un link de confirmare expirat, deja folosit sau modificat
- **THEN** sistemul refuză confirmarea, iar contul rămâne neconfirmat

#### Scenario: Retrimitere
- **WHEN** o persoană cere retrimiterea emailului de confirmare pentru un cont neconfirmat
- **THEN** sistemul trimite un link nou și răspunde cu succes; pentru o adresă fără cont sau deja confirmată răspunde la fel, dar nu trimite nimic

### Requirement: Autentificare cu email și parolă
Sistemul SHALL autentifica o persoană pe baza emailului și a parolei doar dacă contul e confirmat. La date greșite, mesajul de eroare MUST fi același, indiferent dacă greșit e emailul sau parola.

#### Scenario: Autentificare reușită
- **WHEN** o persoană cu cont confirmat trimite emailul și parola corecte
- **THEN** sistemul deschide o sesiune nouă și întoarce un token de acces și un refresh token

#### Scenario: Date greșite
- **WHEN** o persoană trimite un email inexistent sau o parolă greșită
- **THEN** sistemul refuză autentificarea cu același mesaj generic în ambele cazuri

#### Scenario: Cont neconfirmat
- **WHEN** o persoană cu cont neconfirmat trimite emailul și parola corecte
- **THEN** sistemul refuză autentificarea și indică faptul că emailul trebuie confirmat

### Requirement: Blocare temporară după încercări eșuate
Sistemul SHALL bloca autentificarea cu parolă a unui cont pentru 15 minute după 5 încercări eșuate la rând. O autentificare reușită resetează numărul de încercări.

#### Scenario: Prea multe încercări
- **WHEN** pentru același cont se trimite a cincea parolă greșită la rând
- **THEN** sistemul refuză orice autentificare cu parolă pe acel cont în următoarele 15 minute, chiar și cu parola corectă

### Requirement: Token de acces cu durată scurtă
Sistemul SHALL emite token-uri de acces valabile cel mult 15 minute. Endpoint-urile protejate MUST accepta doar un token de acces valid și neexpirat.

#### Scenario: Acces cu token valid
- **WHEN** un client apelează un endpoint protejat cu un token de acces valid
- **THEN** sistemul procesează cererea în numele utilizatorului din token

#### Scenario: Acces fără token sau cu token expirat
- **WHEN** un client apelează un endpoint protejat fără token, cu un token expirat sau cu unul modificat
- **THEN** sistemul răspunde cu „neautorizat” și nu procesează cererea

### Requirement: Transportul refresh token-ului pe tip de client
La autentificare, clientul SHALL declara dacă e web sau mobil. Pentru web, sistemul MUST trimite refresh token-ul doar într-un cookie inaccesibil scripturilor, transmis numai prin HTTPS și numai către aceeași origine. Pentru mobil, MUST îl întoarce în corpul răspunsului.

#### Scenario: Client web
- **WHEN** clientul web se autentifică
- **THEN** refresh token-ul e setat într-un cookie httpOnly, Secure și SameSite=Strict și nu apare în corpul răspunsului

#### Scenario: Client mobil
- **WHEN** aplicația mobilă se autentifică
- **THEN** refresh token-ul apare în corpul răspunsului și nu se setează niciun cookie

### Requirement: Reînnoirea sesiunii cu rotire
Sistemul SHALL emite, pe baza unui refresh token valid, un token de acces nou și un refresh token nou, invalidând refresh token-ul folosit. Un refresh token MUST expira după cel mult 30 de zile de la emiterea lui. Sistemul MUST NOT stoca refresh token-urile în clar.

#### Scenario: Reînnoire reușită
- **WHEN** un client trimite un refresh token valid
- **THEN** sistemul întoarce un token de acces nou și un refresh token nou, pe același canal ca la autentificare, iar token-ul vechi nu mai poate fi folosit

#### Scenario: Refresh token expirat
- **WHEN** un client trimite un refresh token mai vechi de 30 de zile
- **THEN** sistemul refuză reînnoirea, iar clientul trebuie să se autentifice din nou

### Requirement: Detectarea refolosirii unui refresh token
Dacă primește un refresh token care a fost deja rotit, sistemul SHALL trata situația ca pe un posibil furt și MUST revoca toate refresh token-urile din aceeași sesiune.

#### Scenario: Token rotit folosit din nou
- **WHEN** un client trimite un refresh token care a fost deja schimbat pe unul nou
- **THEN** sistemul refuză cererea și revocă sesiunea, astfel că și cel mai nou refresh token din ea devine invalid

### Requirement: Deconectare de pe dispozitivul curent
Sistemul SHALL permite închiderea sesiunii curente, care revocă refresh token-urile ei. Pentru clientul web MUST șterge și cookie-ul.

#### Scenario: Logout
- **WHEN** un utilizator autentificat cere deconectarea
- **THEN** refresh token-ul sesiunii curente devine invalid, iar celelalte sesiuni ale lui rămân active

### Requirement: Deconectare de pe toate dispozitivele
Sistemul SHALL permite unui utilizator autentificat să revoce dintr-o dată toate sesiunile contului său.

#### Scenario: Logout peste tot
- **WHEN** un utilizator cere deconectarea de pe toate dispozitivele
- **THEN** niciun refresh token emis anterior pentru contul lui nu mai poate fi folosit

### Requirement: Recuperarea parolei
Sistemul SHALL permite cererea unui link de resetare a parolei pe email. Răspunsul MUST fi același indiferent dacă adresa are cont. Linkul MUST expira după 1 oră și MUST putea fi folosit o singură dată. După resetare, toate sesiunile existente ale contului MUST fi revocate.

#### Scenario: Cerere de resetare
- **WHEN** o persoană cere resetarea parolei pentru o adresă
- **THEN** sistemul răspunde cu succes; dacă adresa are cont, trimite un link de resetare, altfel nu trimite nimic

#### Scenario: Resetare reușită
- **WHEN** o persoană trimite un link de resetare valid și o parolă nouă care respectă regulile
- **THEN** parola se schimbă, toate sesiunile existente sunt revocate, iar contul devine confirmat dacă nu era deja

#### Scenario: Link de resetare expirat
- **WHEN** o persoană folosește un link de resetare mai vechi de 1 oră sau deja folosit
- **THEN** sistemul refuză resetarea, iar parola rămâne neschimbată

### Requirement: Stocarea sigură a parolelor
Sistemul MUST NOT stoca sau înregistra în loguri parolele în clar. Parolele SHALL fi păstrate doar ca hash cu sare, cu un algoritm conceput pentru parole.

#### Scenario: Parola în baza de date
- **WHEN** se creează un cont sau se schimbă o parolă
- **THEN** în baza de date ajunge doar hash-ul parolei, iar parola nu apare în niciun log

### Requirement: Autentificare cu un cont Google
Sistemul SHALL deschide o sesiune pe baza unui ID token Google valid, cu aceleași token-uri și pe același canal ca la autentificarea cu parolă, după tipul declarat al clientului. Token-ul MUST fi semnat de Google, emis pentru una dintre aplicațiile Itinerar configurate și neexpirat, iar emailul din el MUST fi verificat de Google.

#### Scenario: Token Google valid, cont existent
- **WHEN** un client trimite un ID token Google valid, pentru o identitate Google deja legată de un cont
- **THEN** sistemul deschide o sesiune pentru acel cont și întoarce un token de acces și un refresh token, pe canalul tipului de client

#### Scenario: Token invalid
- **WHEN** un client trimite un ID token Google cu semnătura greșită, expirat, emis pentru altă aplicație sau modificat
- **THEN** sistemul refuză autentificarea cu un mesaj generic și nu creează și nu modifică niciun cont

#### Scenario: Email neverificat de Google
- **WHEN** un client trimite un ID token Google valid în care emailul nu e marcat ca verificat
- **THEN** sistemul refuză autentificarea, spune că emailul contului Google trebuie verificat și nu creează și nu leagă niciun cont

#### Scenario: Login cu Google neconfigurat
- **WHEN** nu e configurată nicio aplicație Google permisă și un client încearcă autentificarea cu Google
- **THEN** sistemul refuză cererea, iar autentificarea cu email și parolă funcționează în continuare

### Requirement: Cont nou creat prin Google
Dacă nici identitatea Google, nici emailul din token nu au cont, sistemul SHALL crea un cont cu acel email, cu emailul confirmat, cu numele afișat luat din contul Google și fără parolă, apoi SHALL deschide o sesiune pentru el.

#### Scenario: Prima autentificare cu Google
- **WHEN** o persoană fără cont Itinerar se autentifică cu un ID token Google valid
- **THEN** sistemul creează un cont confirmat cu emailul și numele din contul Google, îl leagă de identitatea Google și deschide o sesiune

#### Scenario: Cont Google fără nume
- **WHEN** ID token-ul Google valid nu conține un nume
- **THEN** sistemul folosește ca nume afișat partea din fața caracterului „@” a emailului

### Requirement: Legarea unui cont existent de Google
Dacă identitatea Google nu e legată de niciun cont, dar emailul verificat din token aparține unui cont existent, sistemul SHALL lega identitatea Google de acel cont și SHALL deschide o sesiune pentru el. O identitate Google MUST fi legată de cel mult un cont.

#### Scenario: Cont confirmat cu parolă
- **WHEN** o persoană cu cont confirmat cu parolă se autentifică cu Google pe același email
- **THEN** identitatea Google se leagă de contul existent, se deschide o sesiune, iar persoana poate intra în continuare și cu parola

#### Scenario: Cont neconfirmat cu parolă
- **WHEN** o persoană se autentifică cu Google pe un email care are un cont cu parolă încă neconfirmat
- **THEN** identitatea Google se leagă de cont, contul devine confirmat, parola lui se șterge și nu mai poate fi folosită pentru autentificare, iar sistemul deschide o sesiune

#### Scenario: Emailul contului Google s-a schimbat
- **WHEN** o identitate Google deja legată de un cont trimite un token cu alt email decât al contului
- **THEN** sistemul deschide o sesiune pentru contul legat, fără să-i schimbe emailul și fără să creeze alt cont

### Requirement: Cont fără parolă
Un cont fără parolă SHALL putea fi folosit doar prin Google până când persoana își setează o parolă prin fluxul de recuperare a parolei. Autentificarea cu parolă pe un astfel de cont MUST eșua la fel ca la o parolă greșită, fără să dezvăluie că acel cont nu are parolă.

#### Scenario: Încercare cu parolă pe un cont creat prin Google
- **WHEN** cineva încearcă autentificarea cu email și parolă pe un cont fără parolă
- **THEN** sistemul refuză autentificarea cu același mesaj generic ca la o parolă greșită

#### Scenario: Setarea primei parole
- **WHEN** o persoană cu cont creat prin Google cere resetarea parolei și folosește linkul primit pe email
- **THEN** contul primește parola aleasă, iar persoana poate intra de acum și cu email și parolă, și cu Google

### Requirement: Blocarea nu afectează autentificarea cu Google
Blocarea temporară după încercări eșuate cu parolă SHALL privi doar autentificarea cu parolă. Autentificarea cu un ID token Google valid MUST funcționa și pe un cont blocat temporar.

#### Scenario: Cont blocat, login cu Google
- **WHEN** un cont e blocat temporar după 5 parole greșite, iar proprietarul se autentifică cu un ID token Google valid
- **THEN** sistemul deschide o sesiune, iar autentificarea cu parolă rămâne blocată până la sfârșitul celor 15 minute
