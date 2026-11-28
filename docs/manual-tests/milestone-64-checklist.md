# Milestone 64 — verschillende auteurs onthouden

Jira [KAN-158](https://hnsoftwaredevelopment.atlassian.net/browse/KAN-158).

Testbuild `Builds\Debug\Saga.exe`, versie **2026.11.28.7** van **28 november 2026 om 17:57:28** (Europe/Amsterdam). **1.264 tests en 35 WPF-proeven geslaagd**, 0 waarschuwingen en 0 fouten in de Debug-build. Het overzicht is bij minimale venstergrootte in beide thema’s gecontroleerd.

Gebruik een testpaar uit **Auteurs beheren → Duplicaten zoeken** dat je bewust als verschillende auteurs wilt behandelen.

- [x] Selecteer het paar en kies **Verschillende auteurs**. Het paar verdwijnt en Saga toont een bevestiging. Controleer de auteurs en hun boeken in het beheer.
- [x] Vernieuw de voorstellen, sluit het venster en open het opnieuw. Controleer dat het paar wegblijft. Herhaal na een herstart van Saga.
- [x] Vink **Genegeerde auteursparen tonen** aan. Controleer het opgeslagen paar en zoek op een van de namen.
- [x] Selecteer het paar en kies **Dit paar weer voorstellen**. Het verdwijnt uit dit overzicht. Schakel terug naar de voorstellen en controleer dat het paar daar weer kan verschijnen.
- [x] Markeer een paar opnieuw, hernoem één auteur en controleer de huidige naam bij de genegeerde paren. Herstel de keuze en controleer dat zoeken de bestaande herkenningsregels volgt.
- [x] Controleer dat **Vergelijken en samenvoegen** bij een normaal voorstel werkt zoals voorheen.
- [x] Test het overzicht in beide thema’s met het toetsenbord en bij de kleinste venstergrootte. Controleer dat de acties zichtbaar en bereikbaar zijn.

De geautomatiseerde opslagproeven gebruiken tijdelijke bibliotheken voor herhaald opslaan, bibliotheekscheiding, herstel en het opruimen van keuzes bij verwijderde auteurs.

De gebruiker heeft Milestone 64 op 28 november 2026 getest en geaccepteerd en toestemming gegeven om [PR #66](https://github.com/hnsoftwaredevelopment/saga/pull/66) te mergen. De acceptatie betreft build 2026.11.28.7.

Reviewcorrectie: na het markeren of herstellen van een auteursduo wordt een nog niet verwerkte zoektekst alsnog toegepast. Deze fout is eerst falend gereproduceerd in de echte WPF-proef en daarna met dezelfde proef gecontroleerd.

Na de reviewcorrectie: alle 35 WPF-proeven geslaagd. Debugbuild 2026.11.28.9 van 28 november 2026 om 18:11:36 (Europe/Amsterdam), zonder gemelde buildwaarschuwingen of fouten.
