# preturi-carburant Specification

## Purpose

Descrie cum obține Itinerar prețul de azi al carburanților în România: îl preia periodic de pe peco-online.ro, pe țară și pe județe, și îl oferă ca preț mediu pe țară, cu intervalul de variație, pentru estimarea costului unui drum.

## Requirements

### Requirement: Prețul zilnic pe țară
Sistemul SHALL prelua o dată pe zi, din pagina de statistici a peco-online.ro, prețul pe țară al benzinei și al motorinei, cu data la care e publicat. Preluarea MUST rula la pornire, dacă ultimul preț preluat are peste 24 de ore, și apoi zilnic. O preluare care eșuează MUST NOT șterge sau altera prețurile existente.

#### Scenario: Preluare reușită
- **WHEN** pagina de statistici are o valoare nouă pentru benzină și motorină
- **THEN** sistemul salvează cele două prețuri, cu data lor

#### Scenario: Pagina indisponibilă sau schimbată
- **WHEN** pagina de statistici nu răspunde sau nu mai are formatul așteptat
- **THEN** rămân prețurile de la ultima preluare reușită, iar eșecul apare în log

### Requirement: Prețurile pe județe
Sistemul SHALL căuta, o dată pe zi, prețurile din benzinăriile fiecărui județ și ale Bucureștiului, pentru benzină, motorină, GPL, benzină premium și motorină premium. Căutările MUST fi trimise pe rând, la cel puțin un minut una de alta, ca să respecte limitele site-ului. Un tip de carburant MUST fi înlocuit doar când runda are prețuri pentru cel puțin jumătate din județe.

#### Scenario: Rundă reușită
- **WHEN** runda zilnică obține prețuri pentru majoritatea județelor la un tip de carburant
- **THEN** prețurile județene ale acelui tip se înlocuiesc cu cele noi

#### Scenario: Site-ul limitează căutările
- **WHEN** peco-online răspunde că s-au făcut prea multe căutări
- **THEN** runda se oprește, prețurile existente rămân, iar runda se reia a doua zi

#### Scenario: Prea puține județe
- **WHEN** runda obține prețuri pentru mai puțin de jumătate din județe la un tip de carburant
- **THEN** pentru acel tip rămân prețurile județene de la ultima rundă reușită

### Requirement: Prețul de referință al unui județ
Prețul de referință al unui județ SHALL fi mediana prețurilor din benzinăriile lui. Prețurile sub 3 lei sau peste 20 de lei pe litru MUST fi ignorate.

#### Scenario: Benzinărie cu preț greșit
- **WHEN** un județ are benzinării la 8,90, 8,92 și 8,95 lei și una listată la 0,89 lei
- **THEN** prețul de referință al județului e 8,92 lei

### Requirement: Prețul mediu pe țară
Sistemul SHALL oferi public, fără autentificare, pentru fiecare tip de carburant: prețul pe țară, cel mai mic și cel mai mare preț județean, numărul de județe cu preț și data prețului. Pentru benzină și motorină, prețul pe țară MUST fi cel din statistici. Dacă lipsește, sau pentru celelalte tipuri, MUST fi mediana prețurilor de referință ale județelor. Prețurile MUST fi în lei pe litru, cu două zecimale.

#### Scenario: Prețuri disponibile
- **WHEN** cineva cere prețurile carburanților
- **THEN** primește, pentru fiecare tip cu date, prețul pe țară, intervalul județean (dacă există) și data prețului

#### Scenario: Prețuri vechi
- **WHEN** prețul unui tip de carburant are mai mult de 3 zile
- **THEN** răspunsul marchează prețul acelui tip ca învechit

#### Scenario: Fără prețuri
- **WHEN** pentru un tip de carburant nu există nici preț din statistici, nici prețuri județene
- **THEN** răspunsul spune că prețul acelui tip lipsește, fără să inventeze o valoare
