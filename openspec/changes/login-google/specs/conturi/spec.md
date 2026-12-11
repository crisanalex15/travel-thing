# Spec Delta

## ADDED Requirements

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
