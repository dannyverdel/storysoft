# PROTOTYPE: storysoft-werkruimte (UI). Wegwerpcode

**Vraag:** hoe moet de werkruimte van storysoft eruitzien, voor filmmakers (klanten → projecten → storyboards → delen met de klant) én content creators (eigen content → storyboards)? De UI-taal volgt de taal van het account.

## Starten

```powershell
dotnet run --project prototypes/workspace-ui
```

Opent `http://localhost:5252/prototype/workspace`. Onderin staat een donkere prototypebalk: wissel van gebruiker, open de shotbibliotheek, of zet alle data terug.

Het prototype draait volledig in de browser (Blazor WebAssembly), zodat het ook online kan op GitHub Pages; zie [Online demo](#online-demo-github-pages). `dotnet run` start alleen een kleine ontwikkelserver die de bestanden levert.

| Gebruiker | Taal | Organisaties |
|-----------|------|--------------|
| `daan`    | NL   | Studio Noorderlicht (eigenaar) + eigen organisatie "Daan de Vries" (marathon, triatlon) |
| `sophie`  | EN   | Studio Noorderlicht |
| `lisa`    | NL   | Lisa on Location (eigenaar, content creator met één sponsorklant) |
| `tom`     | DE   | Studio Noorderlicht én Lisa on Location |

Alle data is nepdata (`Data/MockStore.cs`) en blijft in je eigen browser: in IndexedDB, ook je geüploade foto's en video's. Elke wijziging gaat meteen naar je andere tabbladen (`Data/StoreSync.cs` en `wwwroot/storysoft-sync.js`), zodat je in tab 1 de studio bent en in tab 2 de klant. Herladen houdt alles vast; **Data resetten** begint opnieuw, in alle tabbladen.

## Wat er nu in zit

- **Eén accounttype, meerdere organisaties.** Organisatiewisselaar linksboven, teampagina met leden en uitnodigingen. Iedereen heeft dezelfde rechten.
- **Klanten zijn optioneel.** De startpagina toont *Wacht op jou*, *Klanten* en *Eigen projecten*. Daans eigen organisatie heeft geen klanten; daar staan de eigen projecten bovenaan.
- **Klantpagina, uitgewerkt:** klant toevoegen en bewerken (inclusief standaardtaal voor deellinks), cijfers, projecten met een faseknop (idee → voorbereiding → opname → montage → klaar, zie *Projectfase*), nieuw project, nieuw storyboard (16:9 of 9:16), een overzicht van wat gedeeld is (bekeken? goedgekeurd?) en de laatste reacties van de klant.
- **Echte deellink** `/s/{code}`, zonder account. De taal kies je bij het delen en kun je daarna nog aanpassen. De klant kan per shot of algemeen reageren, goedkeuren of wijzigingen vragen (met toelichting). "Bekeken" wordt bijgehouden. Met *Voorbeeld* zie je de pagina zonder dat het als bekeken telt. Opmerkingen van het team zijn intern, tenzij je *Ook zichtbaar voor …* aanvinkt. Na gevraagde wijzigingen stuur je met *Opnieuw ter beoordeling* dezelfde link opnieuw. Alles werkt live door naar de studio.
- **Feedback als opgepakt markeren.** Bij elke opmerking van de klant staat *✓ Markeer als opgepakt*, in de opmerkingen van het storyboard en bij *Open feedback* op de klantpagina. Na het markeren:
  - Het opmerkingsicoon op het shot wordt een groen vinkje en de opmerking telt niet meer mee in *Wacht op jou*.
  - De klant ziet live "Opgepakt door Daan · zojuist" bij de opmerking, plus de regel "2 van je 3 opmerkingen zijn opgepakt".
  - Met *heropenen* zet je het terug, en opgepakte opmerkingen kun je verbergen.
- **Shots bewerken op het vel.** Klik een shot aan: het klapt open met snelkeuzes (drone volgt fietser, zwemmer onder water, schoen op asfalt, …), onderwerp, kader, standpunt, camera (met een aparte droneroep), tekst, geluid, duur, verplaatsen, dupliceren en verwijderen. Shots versleep je met de muis.
- **Automatische schets** uit bouwstenen: 8 onderwerpen (hardloper, fietser, zwemmer, persoon, groep, product, eten, locatie) × 7 tot 9 standpunten (o.a. kikvors, vogel, recht van boven, POV, onder water, half onder water, over de schouder) × 5 kaders × 11 camerabewegingen (waarvan 4 drone). Dat zijn 3300 combinaties; bekijk ze allemaal via **Shotbibliotheek** in de prototypebalk (`/prototype/shots`).
- **Eigen media:** sleep foto's of video's op een shot, of op *Shot toevoegen* (elk bestand wordt een nieuw shot). Je kunt ook plakken (Ctrl+V, ook een afbeeldings-URL), een link toevoegen, of *Foto's toevoegen* gebruiken. Met *Schets* haal je de media weer weg.
- **Beeld kadreren per shot.** Open een shot met een foto of video en kies:
  - **Vullen** (standaard): het beeld vult het kader. Sleep erin om het te verplaatsen; zoom met het schuifje (1–4×), Ctrl+scrollen of knijpen op een touchpad. *Terugzetten* centreert weer.
  - **Hele beeld**: alles blijft zichtbaar, met donkere balken waar de verhouding niet past. Je zoom- en sleepstand blijft bewaard voor als je terugwisselt.
  - De kadrering geldt overal: vel, tijdlijn, lichtbak, deellink en animatic. In de animatic beweegt een *Hele beeld*-shot alleen van iets kleiner naar 100%, zodat er nooit iets van wegvalt.
  - Slepen en zoomen gebeuren in JavaScript (`storysoft.js`, `initSheet`) en worden pas bij loslaten aan Blazor doorgegeven (`SheetBridge.Reframe`). Zo hapert het slepen niet.
- **Waarschuwing bij te weinig pixels.** Onder het beeld verschijnt bijvoorbeeld "320 × 240 px · lage resolutie …" als er minder dan Full HD-breedte (staand: 720) overblijft. Komt het tekort alleen door inzoomen, dan staat er "1600 × 1200 px → 1000 px · zo ver ingezoomd …".
- **AI-schets** per shot: de prompt wordt opgebouwd uit dezelfde shotkeuzes plus de beschrijving. Staat in deze versie uit (zie [AI-schets](#ai-schets-staat-uit)).
- **Projectfase** (11 december 2026). De vijf klikbare streepjes herkende niemand als knop. Nu:
  - Op de klantpagina staat per project een knop met de fase, een mini-voortgangsbalk en een pijltje. Die opent een lijst met alle fasen, elk met een korte uitleg (bijv. *Voorbereiding: storyboard, locaties en planning*). Esc of ernaast klikken sluit hem. (`PhasePicker.razor`)
  - Op de projectpagina staat de fase als stappenbalk met namen, uitleg bij de huidige fase en een knop *Naar opname →* voor de volgende stap. Elke stap is aanklikbaar. (`PhaseSteps.razor`)
  - Op de startpagina blijven de streepjes, alleen ter info. (`PhaseBar.razor`)
- **Ideeën en notities bij een project** (11 december 2026). De projectpagina heeft tabbladen *Storyboards* en *Ideeën en notities*. Daarin staat een teksteditor voor ideeën, research en afspraken. Alleen voor het team. Heeft een project notities, dan staat op de klantpagina een link *Ideeën en notities* bij het project (opent `?tab=notes`).
- **Concept bij een storyboard** (11 december 2026). Het storyboard heeft tabbladen *Shots* en *Concept*. In het concept schrijf je idee, toon en verhaallijn. Met *Tonen aan Marieke op de deellink* staat het concept ook boven de shots op de deellink, met een knop *Lees het concept* in de kop. Standaard staat dat uit.
- **De teksteditor** (`Components/Shared/NotesEditor.razor` + `wwwroot/storysoft-notes.js`):
  - Opmaak: kop, tussenkop, vet, cursief, opsomming, genummerde lijst, takenlijst (vakjes om af te vinken) en citaat. Via de werkbalk, of zoals in Notion met een teken en een spatie aan het begin van een regel: `#`, `##`, `-`, `1.`, `[]`, `>`.
  - Enter na een kop of citaat gaat verder met gewone tekst. Twee keer Enter in een lijst stopt de lijst. Backspace aan het begin van een kop maakt er weer gewone tekst van. Tab springt in. Ctrl+Enter vinkt een taak af.
  - Bewaart zichzelf: na 0,6 seconde stilte of als je het veld verlaat ("Bewaren…" → "Bewaard"). Wijzigingen verschijnen live in andere tabbladen, behalve in het tabblad waar je op dat moment typt.
  - Plakken neemt alleen de tekst over, geen opmaak of plaatjes.

### Vormgeving "lichtbak" (11 december 2026)

- **Animatic.** Met *Afspelen* op het storyboard, of *Bekijk als animatic* op de deellink, speel je het storyboard af als filmpje. Elk shot blijft zo lang in beeld als zijn duur, met een langzame camerabeweging en een crossfade. De geluidsregel verschijnt als ondertitel. Bedienen: spatie, ← → en Esc. Via de knop op een shot start je vanaf dat shot.
- **Storyboard op een lichtbak.** De shots liggen als afdrukken op een donkere tafel met filmperforatie. Boven het vel staat een tijdlijn waarin elk shot zo breed is als zijn duur; klik erop om naar het shot te springen. De shot-editor opent over de volle breedte.
- **Redactionele typografie.** Fraunces voor koppen, Geist voor de interface en Geist Mono voor shotcodes, timecodes en labels. De lettertypen komen van Google Fonts. Zonder internet valt het terug op Georgia en Segoe UI.
- **Rust en diepte.** Er is een zwevende navigatiebalk, een lichte filmkorrel over het papier en kaarten met een dubbele rand.
  - Op de startpagina staat een grote begroeting met een waaier van de laatst bewerkte storyboards. De klantenblokken hebben verschillende formaten; de klant met de meest recente activiteit is groot.
  - Voor de klant opent de deellink met een donkere filmische kop.
- **Beweging.** Pagina's komen getrapt binnen. Knoppen veren mee als je ze indrukt, en de dialogen en menu's schalen zacht open. Met "minder beweging" in het besturingssysteem blijven alleen de vervagingen over.
- **Iconen.** Eén set dunne lijniconen (`Components/Shared/Icon.razor`) vervangt de emoji.
- **Laadscherm.** Bij het eerste bezoek laadt de browser Blazor (ongeveer 3 MB, daarna uit de cache). Tot die tijd staat er een rustig laadscherm met het woordmerk en een voortgangsbalk (`index.html`). Er is geen voorgerenderde HTML, dus de binnenkomst-animaties spelen één keer.
- **Soepel houden (het haperen van de eerste versie).** De vormgeving moet blijven zoals hij is, maar met goedkope technieken. Regels:
  - Geen `background-attachment: fixed` en geen `mix-blend-mode`-laag over de pagina. Daardoor tekende de browser bij elke scrollstap alles opnieuw. Gloed en korrel staan nu op één vaste laag onder de inhoud (`body::before`).
  - Glasvervaging (`backdrop-filter`) alleen op vaste balken (het navigatie-eiland en de goedkeurbalk). Niet op labels of knoppen die met de inhoud meescrollen.
  - Binnenkomst alleen met verschuiving en doorzichtigheid, zonder `filter: blur`.
  - Hover-schaduwen op kaarten via een pseudo-element waarvan alleen de opacity verandert. Een `box-shadow` zelf animeren kost op grote vlakken te veel.
  - De pulserende stip gebruikt schaal en opacity, niet een schaduw.
  - Animatic: beide lagen komen uit één `@foreach` met een `@key` per shot. Zo blijft de uitgaande laag hetzelfde element en loopt zijn camerabeweging door. Twee losse `<div>`'s met dezelfde `@key` herkent Blazor niet als hetzelfde element. Pauze stopt alleen de camerabeweging, niet het invloeien.
  - De lettertypen worden in `wwwroot/index.html` meteen opgehaald, zodat koppen niet halverwege de animatie van lettertype wisselen. `scrollbar-gutter: stable` voorkomt dat de pagina verspringt als de animatic opent.

### Soepel typen en klikken (tweede ronde, 11 december 2026)

Gemeten op het storyboard *Hoofdfilm 60s* (8 shots), Release-build in de browser:

| Actie | Voor | Na |
|---|---|---|
| Typen in een reactieveld, per toets | 35 ms (pieken 80 ms) | 2 ms |
| Klik +1 seconde, daarna bewaren | 44 ms, plus 93–208 ms vastloper | 25–38 ms, geen vastloper |
| Shot openen / kader wijzigen / Klaar | 51 / 31 / 32 ms | 48 / 28 / 18 ms |

De oorzaken en de regels die daaruit volgen:

- **Elke toetsaanslag tekende de hele pagina opnieuw**, inclusief alle shotkaarten en hun SVG-schetsen. Invoervelden voor reacties zijn daarom een eigen component (`Components/Shared/CommentBox.razor`) die de tekst zelf vasthoudt. Alleen dat formulier tekent opnieuw. Nieuwe tekstvelden ook zo bouwen, of het veld in een eigen component zetten.
- **Kaarten die niet veranderen, slaan het opnieuw tekenen over.** `FrameThumb` en `FrameCard` maken van wat ze tonen een korte tekst ("handtekening") en tekenen alleen opnieuw als die anders is (`ShouldRender`). Toon je iets nieuws op een kaart, zet het dan in die handtekening, anders blijft de kaart oud.
- **Schetsen worden onthouden** (`Sketch.Svg`): dezelfde shotkeuzes geven meteen dezelfde SVG.
- **Bewaren kostte tot 200 ms** kort na elke klik, door JSON via reflectie in WebAssembly. Nu met source generation (`Data/StoreJson.cs`). Nieuwe modelklassen hoeven daar niet bij: alles onder `StoreSnapshot` gaat vanzelf mee.

### Hoe de teksteditor gebouwd is (en wat je in het echte product anders doet)

- Typen gebeurt helemaal in de browser. Blazor tekent de editor één keer en raakt de tekst daarna niet meer aan. Pas na een pauze gaat de opgeschoonde HTML naar Blazor (`NotesEditor.Changed`). Typen kost zo minder dan 1 ms per teken, ook in een lang document.
- Bewust zonder bibliotheek: `contenteditable` met `document.execCommand`. Dat heet "verouderd", maar werkt in alle browsers en geeft ongedaan maken (Ctrl+Z) gratis. Op een paar plekken doet Chrome iets vreemds (een lijst bínnen een lege alinea, Enter dat in een citaat blijft hangen); die gevallen regelt het script zelf. Na zo'n stap werkt Ctrl+Z niet altijd netjes. Voor het echte product: een editor als Tiptap of Lexical.
- **Opschonen.** Alles wat in de editor komt en eruit gaat, gaat door een filter met een vaste lijst toegestane opmaak (`clean` in `storysoft-notes.js`). Scripts, plaatjes, stijlen, iframes en `javascript:`-links gaan eruit. De deellink zet het concept ook via dat filter in de pagina, nooit als ruwe HTML. In het echte product moet dit opschonen óók op de server gebeuren, want de deellink toont tekst aan iemand anders.
- **Voorbeeldteksten** staan alleen in de seed (project *Merkfilm 2027*, storyboard *Hoofdfilm 60s*, project *Marathon Rotterdam 2027*). `DataVersion` is niet verhoogd, zodat bestaande demo's hun data houden. Wie de voorbeelden wil zien: *Data resetten* in de prototypebalk.
- `[SupplyParameterFromQuery]` alleen in de routeerbare pagina (`WorkspacePrototype.razor`) gebruiken. In `ProjectPage` gaf het een fout bij het wisselen van pagina (*InvalidOperation_EnumFailedVersion*).

### Waarom beelden in de animatic wazig werden

- De animatic toont een beeld schermvullend, vaak 1300–2600 pixels breed. Een plaatje via een link is vaak een miniatuur (Google Afbeeldingen geeft bijvoorbeeld ~300 px breed), en dat wordt dan 4–8× opgerekt. Getest met een beeld van 1600 × 1200: dat blijft in de animatic scherp, tot op lijnen van één pixel.
- De camerabeweging vergroot maximaal 1,11×; dat maakt een goed beeld niet merkbaar zachter.
- Daarom komt er geen technische truc maar een waarschuwing in de editor (zie *Waarschuwing bij te weinig pixels*), met het advies om het originele bestand of de link naar de grote versie te gebruiken.

## Online demo (GitHub Pages)

Gebouwd op 11 december 2026, om het prototype aan een filmmaker te laten zien zonder dat die iets hoeft te installeren.

- **Hoe:** `.github/workflows/prototype-pages.yml` bouwt bij elke push naar `main` die het prototype raakt (of met de hand via *Run workflow*) een Release-versie en zet die op Pages. Eenmalig: *Settings → Pages → Source: GitHub Actions*. Het adres wordt `https://<gebruiker>.github.io/<repository>/`.
- **Submap:** de site staat in `/<repository>/`. De workflow zet dat pad in `<base href>`; daarom zijn alle links in de app relatief (`prototype/workspace`, `s/{code}`, zonder `/` vooraan). Nieuwe links ook zo schrijven.
- **Directe links** (zoals een deellink `/<repository>/s/gg7k-merk`) bestaan niet als bestand. Pages geeft dan `404.html`, wat een kopie van `index.html` is: de app start gewoon en kiest zelf de pagina. De browser meldt daarbij een 404 in de console; dat is normaal.
- **Data per browser.** Er is geen server, dus iedere bezoeker krijgt zijn eigen kopie van de nepdata. Gevolgen voor een demo:
  - Studio en klant samen laten zien kan alleen in twee tabbladen van **dezelfde browser**. Dat is ook de bedoeling: speel beide rollen naast elkaar.
  - Een deellink die je zelf maakt en naar iemand anders stuurt, bestaat bij die ander niet (die ziet "niet gevonden"). De deellinks uit de nepdata (bijv. `s/gg7k-merk`) werken bij iedereen.
  - Bij gelijktijdig bewerken in twee tabbladen wint de laatste wijziging; er wordt niets samengevoegd.
  - Wijzigt de seed of de vorm van de data? Verhoog dan `DataVersion` in `MockStore.cs`, anders lezen bezoekers hun oude bewaarde data in.
- **Lokaal precies zo testen als op Pages:** `dotnet publish prototypes/workspace-ui -c Release -o <map>`, zet in `<map>/wwwroot/index.html` de base op `/storysoft/`, kopieer `index.html` naar `404.html` en serveer de map onder `/storysoft/` met een statische server die onbekende paden met `404.html` beantwoordt. Zo is het op 11 december 2026 getest: studio, deellink direct openen, opmerking heen en terug tussen tabbladen, foto slepen, herladen, animatic, Duitse datums, resetten.
- **Trimmen:** de Release-versie laat ongebruikte code weg. De data wordt bewaard met een `JsonSerializerContext` (`Data/StoreJson.cs`), dus het trimmen kan geen (de)serialisatiecode meer weghalen. Afgeleide eigenschappen (zonder setter) worden niet opgeslagen.
- **Nieuwe eigenschappen op een model** (zoals de kadrering op `Media`) hebben een standaardwaarde. Oude bewaarde data leest dan gewoon in, zonder `DataVersion` te verhogen.

### AI-schets staat uit

Zonder server is er geen veilige plek voor een API-sleutel: alles wat in de browser draait, kan een bezoeker lezen. Daarom krijgt `AiImageService` in `Program.cs` lege opties en staat de knop uit. De code staat er nog. Weer aanzetten kan alleen via een kleine eigen server of proxy (bijvoorbeeld een Azure Function) die de sleutel bewaart en het beeld teruggeeft; zet de sleutel nooit in `wwwroot` of in de repo. Een AI-beeld wordt nu als data-URL in het storyboard bewaard.

## Beslissingen (10 december 2026)

1. **Klanttoegang:** de klant bekijkt het storyboard via een deellink, zonder account.
2. **Taal voor de klant:** die kies je bij het delen. De taal van de klant is alleen de voorgestelde keuze.
3. **Accounttypes:** er is één accounttype. Filmmaker en creator zijn hetzelfde model: een organisatie met leden, waarbij klanten optioneel zijn.
4. **Meerdere organisaties:** een gebruiker kan lid zijn van meer dan één organisatie.
5. **Rechten:** er is geen verschil tussen een lid en een collaborator.
6. **Vertalen:** alleen de interface wordt vertaald, de inhoud niet.

### Zelf ingevuld bij deze ronde (prototypekeuzes, graag toetsen)

- **Eén statusmodel voor iedereen:** storyboardstatus (concept → interne review → gedeeld → wijzigingen gevraagd / goedgekeurd) plus een projectfase (idee → voorbereiding → opname → montage → klaar). De laatste drie statussen komen alleen uit de deellink; de eerste twee zet je zelf.
- **"Opgepakt" in plaats van "opgelost".** Markeren betekent "we zijn ermee bezig", niet "het zit al in het storyboard". Dat klopt beter met hoe het in de praktijk gaat (je pakt het op, de nieuwe versie volgt later), en de klant krijgt meteen een signaal. Alleen feedback van de klant kun je markeren; interne opmerkingen niet.
- **Opmerkingen zijn standaard intern.** De klant ziet alleen wat hij zelf schreef en wat het team bewust zichtbaar maakt.
- **De deellink blijft hetzelfde na wijzigingen.** De klant beoordeelt altijd de laatste versie; er is (nog) geen versiegeschiedenis.
- **Media vervangt de schets, maar de shotkeuzes blijven bewaard.** Haal je de media weg, dan is de schets er weer.
- **Varianten A en B zijn verwijderd.**
- **Notities en concept (11 december 2026):** notities horen bij het project en zijn altijd intern (research, afspraken, taken). Het concept hoort bij het storyboard en mag de klant zien, maar alleen als je dat aanzet. Eén tekst per project en per storyboard, zonder losse pagina's of mappen.

## Uitkomst

**Variant C (Doorklikken) is gekozen.** Waarom: het is het meest intuïtief (je klikt van klant naar project naar storyboard, zoals je erover denkt) en het storyboardvel is visueel het sterkst: grote beelden, zoals een echt contactvel.

Nog te toetsen met dit prototype:

- Werkt bewerken op het vel goed genoeg, of is een apart detailpaneel beter bij veel shots?
- Zijn de snelkeuzes en de schetsen bruikbaar voor jouw sporten? Welke onderwerpen of standpunten missen er?
- Moet de klant oude versies kunnen terugzien?
- Is één notitie per project genoeg, of wil je losse pagina's (bijv. research, draaiboek, interviewvragen)? Moet de klant ook kunnen reageren op het concept?

## Bewust niet gebouwd

Echte login en uitnodigings-e-mails, gedeelde opslag (alles blijft in je eigen browser), versiegeschiedenis, samen tegelijk in één notitie typen, plaatjes en links in notities, geluid onder de animatic, tekenen in de app, export naar PDF, en mobiele lay-out (die is alleen globaal gestapeld).

## Opruimen

Als de vragen beantwoord zijn: zet de beslissingen in een ADR of issue en verwijder `prototypes/workspace-ui/`, `.github/workflows/prototype-pages.yml` en `.claude/launch.json` (die bestaat alleen voor de preview), en zet GitHub Pages weer uit. Bouw het opnieuw en netjes in de echte app; promoveer deze code niet zomaar.
