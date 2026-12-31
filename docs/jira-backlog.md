# Saga — Jira-backlog

Stand 30 december 2026. De 37 oorspronkelijke Todo-slices uit het bestaande Excel-overzicht zijn één-op-één geregistreerd onder [Saga (KAN-157)](https://hnsoftwaredevelopment.atlassian.net/browse/KAN-157). De registratie zelf wordt gevolgd in [KAN-261](https://hnsoftwaredevelopment.atlassian.net/browse/KAN-261).

P18 staat op Ready to test. De overige 34 stories staan op **Nog doen**, met team **DevTeam**, label `saga`, `saga-backlog`, een onderwerp-label en hun stabiele roadmap-ID. `later` en `op-verzoek` behouden het onderscheid uit de roadmap. De criteria zijn voorlopig: vóór de bouw stemmen we de concrete slice af. Subtaken volgen wanneer die afbakening helder is. Er zijn geen deadlines of nieuwe uitvoeringsbesluiten toegevoegd.

Het bestaande Excel-overzicht blijft staan in `artifacts/outputs/saga-roadmap-20261103/Saga-voortgang.xlsx`. De bronkolom van alle Todo-rijen verwijst nu naar de bijbehorende Jira-story. [De lokale registratie](../tasks/jira-backlog.json) bewaart daarnaast de oorspronkelijke bron, scope, criteria, afhankelijkheden en Jira-sleutel. Bij vervolgwerk eerst op die sleutel of het `saga-pXX`-label controleren; niet opnieuw aanmaken.

## Openstaande slices

| Roadmap | Onderwerp | Story | Fase |
| --- | --- | --- | --- |
| P01 | Import en Calibre | [KAN-262 — Regels voor koppelen van Calibre custom columns](https://hnsoftwaredevelopment.atlassian.net/browse/KAN-262) | Later |
| P02 | Import en Calibre | [KAN-263 — Custom metadata aanvullen bij mogelijke duplicaten](https://hnsoftwaredevelopment.atlassian.net/browse/KAN-263) | Later |
| P03 | Import en Calibre | [KAN-265 — Calibre composite-kolommen onderzoeken en ondersteunen](https://hnsoftwaredevelopment.atlassian.net/browse/KAN-265) | Later |
| P04 | Import en Calibre | [KAN-264 — Uitleg bij importfasen in de app](https://hnsoftwaredevelopment.atlassian.net/browse/KAN-264) | Op verzoek |
| P05 | Weergaven en filters | [KAN-267 — Eigen weergave op basis van de boekenplank](https://hnsoftwaredevelopment.atlassian.net/browse/KAN-267) | Later |
| P06 | Weergaven en filters | [KAN-266 — Uitgebreider beheer van eigen weergaven](https://hnsoftwaredevelopment.atlassian.net/browse/KAN-266) | Op verzoek |
| P07 | Metadatavelden en bulk | [KAN-268 — Getalinstellingen voor eigen metadatavelden](https://hnsoftwaredevelopment.atlassian.net/browse/KAN-268) | Later |
| P08 | Metadatavelden en bulk | [KAN-271 — Getal- en datumwaarden via filters opschonen](https://hnsoftwaredevelopment.atlassian.net/browse/KAN-271) | Later |
| P09 | Metadatavelden en bulk | [KAN-273 — Geschiedenis van metadata-opruimacties vastleggen](https://hnsoftwaredevelopment.atlassian.net/browse/KAN-273) | Later |
| P10 | Metadatavelden en bulk | [KAN-272 — Opruimactie bekijken en bewust ongedaan maken](https://hnsoftwaredevelopment.atlassian.net/browse/KAN-272) | Later |
| P11 | Omslagen en metadata zoeken | [KAN-269 — Nederlandse omslag- en metadatabron onderzoeken](https://hnsoftwaredevelopment.atlassian.net/browse/KAN-269) | Later |
| P12 | Omslagen en metadata zoeken | [KAN-270 — Een bruikbare Nederlandse bron aansluiten](https://hnsoftwaredevelopment.atlassian.net/browse/KAN-270) | Later |
| P13 | Omslagen en metadata zoeken | [KAN-279 — Metadata voor één boek zoeken](https://hnsoftwaredevelopment.atlassian.net/browse/KAN-279) | Later |
| P14 | Omslagen en metadata zoeken | [KAN-275 — Gevonden metadata vergelijken en overnemen](https://hnsoftwaredevelopment.atlassian.net/browse/KAN-275) | Later |
| P15 | Omslagen en metadata zoeken | [KAN-277 — CBR-omslag uit eerste archiefafbeelding kiezen](https://hnsoftwaredevelopment.atlassian.net/browse/KAN-277) | Later |
| P18 | Auteursbeheer | [KAN-278 — Boeken onder gekoppelde auteursnamen gezamenlijk tonen](https://hnsoftwaredevelopment.atlassian.net/browse/KAN-278) | [Te testen](manual-tests/milestone-67-checklist.md) |
| P19 | Auteursbeheer | [KAN-280 — Geboorte- en overlijdensdatum bij auteurs](https://hnsoftwaredevelopment.atlassian.net/browse/KAN-280) | Later |
| P21 | Auteursbeheer | [KAN-281 — Meer afwijkende auteursnaamvarianten herkennen](https://hnsoftwaredevelopment.atlassian.net/browse/KAN-281) | Later |
| P25 | Seriesbeheer | [KAN-283 — Ontbrekende delen en leesvolgorde onderzoeken](https://hnsoftwaredevelopment.atlassian.net/browse/KAN-283) | Later |
| P27 | Opslag en prestaties | [KAN-284 — Cloudbestanden optioneel lokaal beschikbaar maken](https://hnsoftwaredevelopment.atlassian.net/browse/KAN-284) | Later |
| P28 | Export en e-reader | [KAN-282 — Aangesloten e-reader herkennen](https://hnsoftwaredevelopment.atlassian.net/browse/KAN-282) | Later |
| P29 | Export en e-reader | [KAN-285 — Gekozen boeken naar een e-reader kopiëren](https://hnsoftwaredevelopment.atlassian.net/browse/KAN-285) | Later |
| P30 | Export en e-reader | [KAN-286 — Overdrachtsstatus en synchronisatie overzichtelijk maken](https://hnsoftwaredevelopment.atlassian.net/browse/KAN-286) | Later |
| P31 | E-bookconversie | [KAN-287 — Eén boek naar een ander formaat converteren](https://hnsoftwaredevelopment.atlassian.net/browse/KAN-287) | Later |
| P32 | E-bookconversie | [KAN-288 — Conversie van meerdere boeken met voortgang](https://hnsoftwaredevelopment.atlassian.net/browse/KAN-288) | Later |
| P33 | Zoeken in boekinhoud | [KAN-289 — Boekinhoud indexeren voor zoeken](https://hnsoftwaredevelopment.atlassian.net/browse/KAN-289) | Later |
| P34 | Zoeken in boekinhoud | [KAN-290 — Zoekresultaten uit boekinhoud tonen](https://hnsoftwaredevelopment.atlassian.net/browse/KAN-290) | Later |
| P35 | Installatie en distributie | [KAN-292 — Publicatiepakket voor verspreiding samenstellen](https://hnsoftwaredevelopment.atlassian.net/browse/KAN-292) | Later |
| P36 | Installatie en distributie | [KAN-291 — Installer inclusief installatie- en upgradecontrole](https://hnsoftwaredevelopment.atlassian.net/browse/KAN-291) | Later |
| P37 | Onderhoud en meldingen | [KAN-293 — Bugmelding of wens vanuit Saga voorbereiden](https://hnsoftwaredevelopment.atlassian.net/browse/KAN-293) | Later |
| P38 | Metadatavelden en bulk | [KAN-294 — Metadata rechtstreeks in EPUB-bestanden schrijven](https://hnsoftwaredevelopment.atlassian.net/browse/KAN-294) | Later |
| P39 | Metadatavelden en bulk | [KAN-297 — Metadata schrijven voor aanvullende ebookformaten onderzoeken](https://hnsoftwaredevelopment.atlassian.net/browse/KAN-297) | Later |
| P40 | Metadatavelden en bulk | [KAN-296 — Voorbeeld van grote metadatawijzigingen tonen](https://hnsoftwaredevelopment.atlassian.net/browse/KAN-296) | Later |
| P41 | Auteursbeheer | [KAN-295 — Een nieuwe auteursnaam kiezen bij samenvoegen](https://hnsoftwaredevelopment.atlassian.net/browse/KAN-295) | Later |
| P42 | Kwaliteitscontrole | [KAN-298 — Knop Dit is correct met een passend icoon uitvoeren](https://hnsoftwaredevelopment.atlassian.net/browse/KAN-298) | Later |

## Afgeronde slices

P17 is uitgevoerd als **M66** en op 30 december 2026 geaccepteerd. [PR #69](https://github.com/hnsoftwaredevelopment/saga/pull/69) is gemerged. [KAN-276](https://hnsoftwaredevelopment.atlassian.net/browse/KAN-276), KAN-459, KAN-460 en KAN-461 zijn afgerond.

P16 is uitgevoerd als **M65**. De gebruiker heeft de auteursvergelijking op 22 december 2026 geaccepteerd. [PR #68](https://github.com/hnsoftwaredevelopment/saga/pull/68) is gemerged. [KAN-274](https://hnsoftwaredevelopment.atlassian.net/browse/KAN-274), KAN-441 en KAN-442 staan op Gereed.

## Voortgang en onderhoud

Milestone 64 is door de gebruiker getest en geaccepteerd; [PR #66](https://github.com/hnsoftwaredevelopment/saga/pull/66) is gemerged. [KAN-158](https://hnsoftwaredevelopment.atlassian.net/browse/KAN-158) en de drie subtaken staan op Gereed. Na M66 telt het overzicht **68 Done en 35 Todo** van 103 functionele slices, afgerond **66% en 34%**. De administratieve registratiestory telt niet als extra functionele slice.

Tien afhankelijkheden tussen bestaande pipeline-items zijn als Jira Blocks-koppelingen vastgelegd. Externe voorwaarden, zoals een bruikbare Nederlandse metadata-API, blijven in de beschrijving staan. De ingetrokken proef Tag splitsen is niet opgenomen. Afgeronde functionaliteit is niet opnieuw als Todo aangemaakt.

Bij een volgende gekozen slice werken we de bestaande Story bij en voegen zo nodig concrete subtaken toe. We volgen de fasen Actief, Ready to test, Merge, Production en Gereed voor zover die op dat werk van toepassing zijn. Werkelijke commits en PR-links komen op de Story. De Markdown-documentatie blijft gespiegeld naar Obsidian.
