# Milestone 66 — Aliassen en pseudoniemen

[KAN-276](https://hnsoftwaredevelopment.atlassian.net/browse/KAN-276) · P17 · 22 december 2026 · Debug **2026.12.22.11** · geaccepteerd op 30 december 2026. [PR #69](https://github.com/hnsoftwaredevelopment/saga/pull/69) is gemerged.

Start `Builds\Debug\Saga.exe`. Gebruik voor hernoemen, importeren en samenvoegen een testbibliotheek. Kies twee auteurs met eigen boeken, bijvoorbeeld Alex Winter en Robin North. Noteer de boekaantallen en profielgegevens. Gebruik een derde auteur voor conflicten.

## Beide manieren van toevoegen

- [ ] Open **Auteurs beheren**, kies Alex Winter en ga naar **Aliassen en pseudoniemen → Toevoegen**. Kies **Bestaande auteur koppelen**, zoek Robin North en kies **Pseudoniem**. Annuleer met Esc. Er is niets opgeslagen en de focus keert terug.
- [ ] Herhaal en sla op. Robin verschijnt bij Alex. Open Robin via **Profiel openen**. Bij Robin staat **Pseudoniem van** met Alex. Open Alex weer. Beide profielen behouden hun eigen foto, website, biografie, boeken en aantallen.
- [ ] Kies bij Alex **Nieuwe naam registreren**. Sla ‘Winter A.’ op als **Alternatieve schrijfwijze**. De naam heeft geen eigen profiel. **Profiel openen** is voor deze rij uitgeschakeld.
- [ ] Zoek op ‘Robin North’. Robin en Alex verschijnen afzonderlijk, bij Alex staat **Gevonden via Robin North**. Zoek op ‘Winter A.’ en controleer de verwijzing naar Alex.
- [ ] Wijzig de losse naam en het relatietype. Wijzig bij Robin het type van de bestaande koppeling. Sluit Saga en open de bibliotheek opnieuw. Controleer beide wijzigingen en open ook een andere bibliotheek om de scheiding te controleren.

## Veiligheid

- [ ] Probeer een lege naam, de eigen naam, een bestaande naam en een dubbele losse naam met andere hoofdletters en spaties. Opslaan blijft uitgeschakeld of Saga legt het conflict uit.
- [ ] Probeer Robin aan een derde auteur te koppelen. Dit wordt geweigerd. Robin kan zelf geen nieuwe aliassen krijgen.
- [ ] Markeer een ander voorgesteld paar als verschillende auteurs. Een koppeling wordt geblokkeerd totdat je het paar via **Duplicaten zoeken → Genegeerde auteursparen tonen** herstelt.
- [ ] Hernoem Robin en controleer de nieuwe naam op beide profielen. Probeer een samenvoeging waarbij het gekoppelde profiel verdwijnt. Saga blokkeert die en behoudt de relaties en boeken.
- [ ] Importeer een boek met de losse naam. Het boek krijgt een afzonderlijke auteur. De losse naam blijft los. Om alsnog te koppelen, ontkoppel je eerst de losse naam en kies je daarna de bestaande auteur.
- [ ] Annuleer een ontkoppeling en controleer dat alles behouden blijft. Bevestig daarna. Beide profielen met hun boeken blijven bestaan, de verwijzing verdwijnt aan beide kanten.
- [ ] Controleer een nog niet opgeslagen profielwijziging bij het openen van een alias. Annuleren bewaart het concept. Test Tab, Shift+Tab, pijltjes, Enter en Esc, beide thema’s en de teksten in NL, EN, DE, FR, ES en IT.

Gezamenlijke boekenlijsten volgen apart in [KAN-278](https://hnsoftwaredevelopment.atlassian.net/browse/KAN-278).

## Technische controle

De Debug-build en het WPF-testproject zijn zonder waarschuwingen of fouten gebouwd. Alle 1.273 geautomatiseerde tests en 36 WPF-smoketests zijn geslaagd. De migratietest controleert bestaande uitsluitingen. De WPF-test gebruikt een tijdelijke SQLite-bibliotheek.
