# Saga als openbare testversie

[KAN-292](https://hnsoftwaredevelopment.atlassian.net/browse/KAN-292) volgt de distributie. De eerste kandidaat is gebaseerd op de geaccepteerde functionaliteit tot en met M66 (e406e28). De gezamenlijke boekenlijst uit M67 hoort hier nog niet bij.

## Voorbereiden

1. Controleer de geaccepteerde wijzigingen, openstaande reviews, afhankelijkheden en rechten voor distributie. Vergelijk de bron met de geaccepteerde revisie. Houd niet-geaccepteerde functies buiten de release. Vraag vooraf toestemming voor commits, pushes, PR’s, merges en publicatie.
2. Haal alle tags op met `git fetch origin --tags`. Bereken in PowerShell 7 met `./build/Get-TestVersion.ps1` het eerstvolgende nummer voor de Nederlandse datum. Het formaat is `yyyy.M.d.n`. De telling begint bij 1 en gebruikt alle bestaande v-tags van die dag. Reserveer de versie ook in de teksten. Ververs versienummer en goedkeuring bij een conflict.
3. Controleer in de private websiterepository de procedures in Releasenotes en Website. Maak op een eigen branch vanaf main de drie teksten in `Releasenotes/bronnen/saga/<versie>/{nl,en,de}.md`. Controleer de projectpagina in alle talen. Behoud `in-ontwikkeling` en de GitHub-repository als bron. Zet geen concrete download of versie in de project-JSON.
4. Laat de teksten goedkeuren. Gebruik daarna op Windows met Word in PowerShell 7 `./Releasenotes/Maak-Releasenotes.ps1 -Project saga -Versie <versie>`. Controleer inhoud en lay-out van de drie PDF’s. Spiegel gewijzigde Markdown naar Obsidian.
5. Gebruik het versleutelde repositorysecret `SYNCFUSION_LICENSE_KEY` voor de passende WPF-versie. De client bevat de registratie en kan deze niet geheim houden. Gebruik geen privésleutels of toegangsgegevens voor andere diensten. Bewaar geen sleutelbestand in Git, buildlogs of bijlagen.

## Bouwen en beoordelen

Start **Saga Windows test release** via Actions op main. Geef de volledige goedgekeurde commit-SHA op. Standaard staat publicatie uit. Zonder versienummer bepaalt de proefrun het nummer automatisch. Voor publicatie is het goedgekeurde nummer verplicht. De workflow controleert het nummer aan de hand van de datum in de goedgekeurde versie en de tags. Een nieuwere main vraagt een nieuwe beoordeling.

De workflow voert Release-tests en de WPF-smoketests uit. Daarna publiceert het script alleen het app-project als zelfstandige win-x64-executable met native bibliotheken, zonder trimming of losse debugbestanden. Het controleert de uitvoermap, versie en ontwikkelpaden en maakt een SHA-256-bestand. De pakkettest start de echte executable met een leeg profiel, laat een tijdelijke bibliotheek initialiseren en controleert het opnieuw openen en de uitgepakte SQLite-bibliotheek. Bij fouten stopt publicatie. Er is geen trigger op push, PR of tag en geen stabiele publicatiestand.

Lokale controle vanuit een schone checkout met .NET 10 SDK en het secret uitsluitend in de procesomgeving:

```powershell
$v = ./build/Get-TestVersion.ps1
dotnet test EbookManager.sln -c Release "-p:SagaDailyBuildVersion=$v"
dotnet build tests/EbookManager.WpfSmokeTests -c Release "-p:SagaDailyBuildVersion=$v"
& .build/artifacts/bin/EbookManager.WpfSmokeTests/release/EbookManager.WpfSmokeTests.exe
./build/Publish-Test.ps1 -Version $v
./build/Test-Package.ps1 -Exe "Builds/Publish/$v/Saga-Test-$v-win-x64.exe"
```

Controleer elke afsluitcode. Gebruik een lege uitvoermap. De controle op een ontwikkelcomputer vervangt de proef op een schone Windows x64-machine zonder SDK, .NET Desktop Runtime, Syncfusion of vooraf geïnstalleerde SQLite niet. Kopieer alleen de exe en het controlebestand. Controleer de hash, open als gewone gebruiker, maak een lege bibliotheek, importeer een proefboek, sluit af en heropen. Controleer dat metadata en bestanden blijven bestaan. Controleer ook een kopie uit een vorige versie voordat je gebruikers een update aanbiedt.

## Gegevens en terugkeer

De testversie gebruikt `%LOCALAPPDATA%\Saga-Test`. Er is geen automatische import van reguliere Saga-instellingen. Zonder bibliotheek verschijnt het hoofdvenster. Bij aanmaken of openen ontstaat `library.db` in de bibliotheekmap. De laatst gekozen testbibliotheek kan bij de volgende start vanzelf worden geopend. EF Core en de opslagmigratie kunnen database en bestanden wijzigen. Een andere instellingenmap beschermt een handmatig geopende originele bibliotheek niet.

Sluit Saga, maak een volledige back-up inclusief verborgen bestanden en gebruik een afzonderlijke kopie voor tests. Bewaar de executable buiten de bibliotheek. Vervang bij updates alleen de executable. Herstel bij problemen de volledige oorspronkelijke map met de bijbehorende oude versie. Gebruik geen oude executable op een al gemigreerde bibliotheek.

## Publiceren en verifiëren

1. Vraag expliciet akkoord voor de exacte versie, commits, pre-release, uploads en websitepublicatie. Controleer dat de proefrun groen is. Voer de workflow opnieuw uit met dezelfde SHA, versie en publicatie ingeschakeld. GitHub krijgt uitsluitend de exe en het controlebestand met `--prerelease --latest=false`. Een bestaande tag wordt niet overschreven.
2. Controleer met `gh release view v<versie> --json isPrerelease,isDraft,assets,targetCommitish` de status, commit en bestanden. Upload de drie goedgekeurde PDF’s vanuit de website met `./Releasenotes/Maak-Releasenotes.ps1 -Project saga -Versie <versie> -Publiceer`. Het script kan bestaande PDF’s vervangen. Controleer de tag vooraf.
3. Publiceer na toestemming de gemergede website met `./Server/Publiceer-Website.ps1`. De site leest releases ieder uur en toont een testversie zolang er geen stabiele versie is. Controleer op de live projectpagina in alle talen de status, testmarkering, vertaalde tekst, PDF en directe download. Gebruik geen releases/latest voor een pre-release.
4. Download de exe via de werkelijke websitelink en de SHA-256 via de release in een schone map. Vergelijk beide met de GitHub-assetdigest. Gebruik `Test-Package.ps1` op de download en herhaal de schone Windows-proef. Noteer URL, SHA, controles en eventuele beperkingen in Jira. Behandel een mislukte controle als blokkade en vraag toestemming voor intrekking of vervanging. Promoveer nooit automatisch naar stabiel.
