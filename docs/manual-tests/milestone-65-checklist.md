# Milestone 65 — auteurs vergelijken zoals boeken

[Saga P16 / KAN-274](https://hnsoftwaredevelopment.atlassian.net/browse/KAN-274) · Debug 2026.12.22.6 · 22 december 2026

## Herhaalbare controles voor regressietests

Start `Builds/Debug/Saga.exe`. Gebruik voor de laatste stap een testbibliotheek met drie vermeldingen van dezelfde auteur, verschillende websites en foto’s, een lange biografie en een boek met een mede-auteur.

- [ ] Open **Auteurs beheren → Duplicaten zoeken** en vergelijk een paar. Links zie je het resultaat, rechts de oorspronkelijke namen, boekaantallen en profielgegevens. Vergelijk de pijlen en veldindeling met die bij dubbele boeken.
- [ ] Kies de te behouden auteur. Bij verschillende profielwaarden blijft bevestigen uitgeschakeld tot ieder conflict is opgelost. Wijs een pijl aan en controleer de actie en de auteursnaam.
- [ ] Neem foto, website en biografie uit verschillende kolommen over. Alleen de gekozen rij verandert. Probeer ook **Leeg laten** en kies daarna opnieuw een waarde.
- [ ] Verklein het venster en lees de volledige biografie. De naam boven de tekst blijft zichtbaar. Controleer het lichte en donkere thema en wissel naar een andere taal.
- [ ] Gebruik Tab, Shift+Tab en spatie voor de pijlen en keuzelijsten. Annuleer met Esc en daarna met **Annuleren**. Controleer dat de oorspronkelijke gegevens en boeken ongewijzigd zijn.
- [ ] Selecteer in Auteurs beheren drie auteurs en kies samenvoegen. Schuif horizontaal naar de derde auteur en neem diens biografie over. De andere keuzes blijven staan.
- [ ] Bevestig alleen in de testbibliotheek. Open de bibliotheek opnieuw. Controleer de behouden naam, foto, website en biografie, alle unieke boeken en de mede-auteur.

De gebruiker heeft Milestone 65 op 22 december 2026 getest, bevestigd dat alles naar behoren werkt en toestemming gegeven voor de merge. [PR #68](https://github.com/hnsoftwaredevelopment/saga/pull/68) is die dag gemerged.
