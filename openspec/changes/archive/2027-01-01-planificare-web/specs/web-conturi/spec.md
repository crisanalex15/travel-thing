# Spec Delta

## MODIFIED Requirements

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
