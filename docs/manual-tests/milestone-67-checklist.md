# Milestone 67 — boeken onder gekoppelde namen

[KAN-278](https://hnsoftwaredevelopment.atlassian.net/browse/KAN-278) · Debug 2026.12.30.4 · Gebruikersacceptatie staat open.

Gebruik een testbibliotheek met twee profielen A en B, elk met een eigen boek en één gezamenlijk boek.

- [ ] Open A in Auteurs beheren. Met alleen een losse alias zie je twee boeken en geen schakelaar.
- [ ] Koppel B als pseudoniem. De eigen lijst blijft zichtbaar. Schakel **Ook boeken van gekoppelde auteurs tonen** in met de spatiebalk. Je ziet drie boeken en beide profielaantallen blijven twee.
- [ ] Controleer de oorspronkelijke auteursvolgorde en eventuele andere medeauteurs. Twee edities met dezelfde titel blijven afzonderlijk zichtbaar.
- [ ] Typ een biografie. Schakel de lijst uit en weer in. De concepttekst blijft behouden. Annuleer de profielwijziging.
- [ ] Open B. De eigen lijst is weer actief. Inschakelen levert dezelfde drie boeken op. Koppel vanuit A nog een profiel en controleer alle drie de profielen.
- [ ] Hernoem een auteur, ontkoppel daarna de profielen en controleer de namen en aantallen. De laatste ontkoppeling verbergt de schakelaar. Een gelijknamige import bij een losse naam telt niet mee.
- [ ] Test Meer laden bij meer dan 200 boeken, de titelvolgorde en het ontbreken van dubbele rijen. Controleer Tab en spatie, licht en donker en NL, EN, DE, FR, ES en IT.

Technische controle op 30 december 2026. 1.276 geautomatiseerde tests en 37 WPF-controles geslaagd.
