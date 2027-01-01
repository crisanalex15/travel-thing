# web-conturi Specification

## Purpose

Descrie cum folosește o persoană contul Itinerar din aplicația web: își creează și confirmă contul, intră cu email și parolă sau cu Google, își recuperează parola, rămâne autentificată între vizite și se deconectează.

## Requirements

### Requirement: Înregistrare din aplicația web
Aplicația web SHALL oferi o pagină de înregistrare cu email, nume afișat și parolă. Aplicația MUST verifica înainte de trimitere că toate câmpurile sunt completate și că parola are cel puțin 10 caractere. După trimitere, MUST afișa același mesaj („verifică-ți emailul”), indiferent dacă adresa avea deja cont.

#### Scenario: Înregistrare trimisă
- **WHEN** o persoană completează corect formularul de înregistrare și îl trimite
- **THEN** aplicația afișează că a fost trimis un email de confirmare la adresa dată și nu o autentifică

#### Scenario: Parolă prea scurtă
- **WHEN** o persoană introduce o parolă cu mai puțin de 10 caractere
- **THEN** aplicația afișează eroarea lângă câmpul parolei și nu trimite formularul

#### Scenario: Eroare de validare de la server
- **WHEN** serverul refuză înregistrarea cu erori pe câmpuri
- **THEN** aplicația afișează fiecare eroare lângă câmpul ei

### Requirement: Confirmarea emailului din link
Aplicația web SHALL avea pagina `/confirmare`, care confirmă contul pe baza parametrilor `userId` și `token` din link, fără altă acțiune din partea persoanei.

#### Scenario: Link valid
- **WHEN** o persoană deschide un link de confirmare valid
- **THEN** aplicația confirmă contul și afișează că se poate autentifica, cu un link spre pagina de autentificare

#### Scenario: Link invalid sau expirat
- **WHEN** o persoană deschide un link de confirmare expirat, deja folosit sau incomplet
- **THEN** aplicația spune că linkul nu mai e valid și oferă retrimiterea emailului de confirmare

### Requirement: Retrimiterea emailului de confirmare
Aplicația web SHALL permite cererea unui nou email de confirmare pe baza adresei de email. Mesajul afișat după cerere MUST fi același, indiferent dacă adresa are cont.

#### Scenario: Cerere de retrimitere
- **WHEN** o persoană cere retrimiterea confirmării pentru o adresă
- **THEN** aplicația afișează că, dacă există un cont neconfirmat pe acea adresă, a fost trimis un email nou

### Requirement: Autentificare cu email și parolă din aplicația web
Aplicația web SHALL oferi autentificarea cu email și parolă, ca client de tip web. După o autentificare reușită, MUST duce persoana la pagina pe care voia s-o deschidă sau, dacă nu era una, la pagina de start.

#### Scenario: Autentificare reușită
- **WHEN** o persoană cu cont confirmat introduce emailul și parola corecte
- **THEN** aplicația o autentifică și o duce la pagina de start sau la pagina cerută înainte

#### Scenario: Date greșite
- **WHEN** o persoană introduce un email sau o parolă greșită
- **THEN** aplicația afișează un singur mesaj generic, fără să spună care dintre ele e greșit

#### Scenario: Email neconfirmat
- **WHEN** autentificarea e refuzată pentru că emailul nu e confirmat
- **THEN** aplicația spune că emailul trebuie confirmat și oferă retrimiterea emailului de confirmare

#### Scenario: Cont blocat temporar
- **WHEN** autentificarea e refuzată pentru prea multe încercări eșuate
- **THEN** aplicația spune cât timp mai trebuie așteptat, în minute, rotunjit în sus

### Requirement: Autentificare cu Google din aplicația web
Aplicația web SHALL afișa „Continuă cu Google” ca prima și cea mai vizibilă opțiune de autentificare, deasupra formularului cu email și parolă. Dacă aplicația nu are configurat un client ID Google, butonul MUST lipsi, iar formularul cu email și parolă MUST funcționa în continuare.

#### Scenario: Autentificare reușită cu Google
- **WHEN** o persoană apasă „Continuă cu Google” și alege un cont Google acceptat de server
- **THEN** aplicația o autentifică și o duce la pagina de start sau la pagina cerută înainte

#### Scenario: Google refuzat de server
- **WHEN** serverul refuză autentificarea cu Google (token invalid, email neverificat sau Google dezactivat)
- **THEN** aplicația afișează mesajul primit de la server și lasă disponibilă autentificarea cu email și parolă

#### Scenario: Fără client ID Google
- **WHEN** aplicația pornește fără client ID Google configurat
- **THEN** pagina de autentificare nu afișează butonul Google

### Requirement: Recuperarea parolei din aplicația web
Aplicația web SHALL avea pagina `/parola-uitata`, unde persoana cere un link de resetare, și pagina `/resetare`, unde setează parola nouă pe baza parametrilor `userId` și `token` din link. Mesajul după cererea linkului MUST fi același, indiferent dacă adresa are cont.

#### Scenario: Cerere de link
- **WHEN** o persoană cere resetarea parolei pentru o adresă
- **THEN** aplicația afișează că, dacă adresa are cont, a fost trimis un link de resetare

#### Scenario: Parolă nouă setată
- **WHEN** o persoană deschide un link de resetare valid și introduce o parolă nouă de cel puțin 10 caractere
- **THEN** aplicația confirmă schimbarea, spune că toate sesiunile au fost închise și oferă un link spre autentificare

#### Scenario: Link de resetare invalid
- **WHEN** link-ul de resetare e expirat, deja folosit sau incomplet
- **THEN** aplicația spune că linkul nu mai e valid și oferă cererea unui link nou

### Requirement: Păstrarea sesiunii între vizite
Aplicația web SHALL ține token-ul de acces doar în memoria paginii. MUST NOT îl salva în localStorage, sessionStorage sau într-un cookie accesibil scripturilor. La deschiderea sau reîncărcarea aplicației, MUST relua sesiunea pe baza cookie-ului de refresh, dacă acesta e încă valid.

#### Scenario: Reîncărcarea paginii
- **WHEN** o persoană autentificată reîncarcă aplicația înainte să-i expire sesiunea
- **THEN** aplicația o recunoaște ca autentificată, fără să-i ceară din nou datele

#### Scenario: Sesiune expirată sau revocată
- **WHEN** aplicația pornește, iar cookie-ul de refresh lipsește, a expirat sau a fost revocat
- **THEN** aplicația tratează persoana ca neautentificată

### Requirement: Reînnoirea transparentă a token-ului de acces
Când serverul respinge o cerere pentru că token-ul de acces a expirat, aplicația SHALL reînnoi sesiunea o singură dată și SHALL repeta cererea. Mai multe cereri respinse în același timp, inclusiv din tab-uri diferite ale aceluiași browser, MUST duce la reînnoiri care se fac pe rând, niciodată simultan cu același refresh token.

#### Scenario: Token de acces expirat
- **WHEN** o cerere a unei persoane autentificate e respinsă pentru că token-ul de acces a expirat, iar sesiunea e încă validă
- **THEN** aplicația obține un token nou, repetă cererea, iar persoana nu observă nimic

#### Scenario: Mai multe cereri respinse simultan
- **WHEN** mai multe cereri sunt respinse în același timp din cauza token-ului expirat
- **THEN** aplicația face o singură reînnoire și repetă toate cererile cu noul token

#### Scenario: Două tab-uri deschise
- **WHEN** două tab-uri ale aplicației au nevoie în același timp de o reînnoire
- **THEN** reînnoirile se fac pe rând, iar sesiunea rămâne validă în ambele tab-uri

#### Scenario: Reînnoire refuzată
- **WHEN** reînnoirea sesiunii e refuzată
- **THEN** aplicația tratează persoana ca neautentificată și o duce la pagina de autentificare

### Requirement: Pagini care cer autentificare
Paginile care țin de contul persoanei SHALL fi accesibile doar după autentificare. Pagina de start `/` e planificarea și nu cere autentificare, iar datele contului stau pe pagina `/cont`. O persoană neautentificată care deschide o pagină protejată MUST ajunge la pagina de autentificare, iar după autentificare MUST fi dusă înapoi la pagina cerută.

#### Scenario: Pagină protejată fără autentificare
- **WHEN** o persoană neautentificată deschide `/cont`
- **THEN** aplicația o duce la autentificare și, după ce se autentifică, înapoi la `/cont`

#### Scenario: Pagina contului
- **WHEN** o persoană autentificată deschide `/cont`
- **THEN** aplicația îi afișează numele și emailul contului, plus deconectarea și deconectarea de pe toate dispozitivele

#### Scenario: Pagina de start
- **WHEN** o persoană neautentificată deschide `/`
- **THEN** aplicația îi afișează planificarea, fără s-o trimită la autentificare

### Requirement: Deconectare din aplicația web
Aplicația web SHALL permite deconectarea de pe dispozitivul curent și deconectarea de pe toate dispozitivele. După oricare dintre ele, aplicația MUST uita token-ul de acces și MUST duce persoana la pagina de autentificare.

#### Scenario: Deconectare
- **WHEN** o persoană autentificată alege deconectarea
- **THEN** sesiunea curentă se închide, iar o reîncărcare a aplicației o găsește neautentificată

#### Scenario: Deconectare de pe toate dispozitivele
- **WHEN** o persoană autentificată alege deconectarea de pe toate dispozitivele
- **THEN** toate sesiunile contului se închid, iar persoana ajunge la pagina de autentificare
