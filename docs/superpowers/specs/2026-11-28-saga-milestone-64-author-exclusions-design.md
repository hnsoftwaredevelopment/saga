# Milestone 64 — verschillende auteurs onthouden

Jira [KAN-158](https://hnsoftwaredevelopment.atlassian.net/browse/KAN-158). Goedgekeurd op 28 november 2026, aansluitend op roadmap-item P20.

## Bediening

Open **Auteurs beheren** en **Duplicaten zoeken**. Selecteer een voorstel en kies **Verschillende auteurs**. Het paar verdwijnt uit de voorstellen. Met **Genegeerde auteursparen tonen** kun je de opgeslagen keuzes bekijken en doorzoeken. **Dit paar weer voorstellen** verwijdert de keuze. Het paar verschijnt bij een volgende zoekactie als het aan de herkenningsregels voldoet.

## Opslag

De actieve bibliotheek bewaart de twee auteur-ID’s in een eigen tabel. De volgorde van het paar is vast, zodat dezelfde keuze veilig opnieuw kan worden opgeslagen. Een gewijzigde auteursnaam behoudt zijn identiteit en keuze. Bij het verwijderen of samenvoegen van een auteur vervallen de bijbehorende keuzes via de bestaande relaties. Het filteren van genegeerde paren gebeurt vóór de begrenzing van duplicaatvoorstellen.

De standaard bibliotheekmigratie voegt de tabel toe bij het openen. Opslagfouten geven een melding en het overzicht wordt na een geslaagde wijziging opnieuw geladen.
