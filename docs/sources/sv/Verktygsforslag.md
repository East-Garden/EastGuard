# Roslyn för EastGarden Readable Code Standard – verktygsförslag

Förslag 2026-12-15 · [Regelmatris](Regelmatris.md) · [Kodstandard](https://github.com/East-Garden/ReadableCodeStandard/blob/main/sv/Standard.md)

Projektanknutna exempel har anonymiserats. Kommandona beskriver förslaget. Se [README](../../../README.md) för aktuella kommandon.

## Beslut att ta ställning till

Börja med ett lokalt .NET-verktyg som läser lösningen och rapporterar med stabila regel-ID:n, fil, rad och förklaring. Återanvänd samma C#-analyser i IDE och byggsteg om projekten senare vill använda dem. Ingen förändring av projektreferenser, CI eller standarden behövs för att prova en lokal analys.

Det viktigaste måttet är hur ofta en rapporterad avvikelse faktiskt kräver ändring. En snabb körning som driver felaktiga omskrivningar skapar merarbete.

## Vad kan kontrolleras?

Jag har bedömt de 262 regelrubrikerna i aktiv version 1.0 och räknat varje ID en gång. Kapitel 38 används som tolkningsstöd. Klassningen avser regelns avgränsade kontrollerbara del i handskriven C# och relevanta projektdata. Resultaten är en konstruktionsbedömning. Ingen prototyp eller uppmätt precision finns ännu.

| Nivå | ID:n | Praktisk användning |
|---|---:|---|
| A · direkt | 15 | Ett observerbart kodmönster har ett entydigt utfall inom angiven avgränsning. |
| P · projektstyrd | 22 | Kräver känd roll, typ, konvention eller projektinställning. Saknad konfiguration ska synas. |
| S · signal | 134 | Visa en kandidat och en fråga. Ingen automatisk underkänning. |
| M · bedömning | 100 | Verksamhetskrav, läsbarhet, beteendetester, användarbeslut eller annan verifiering. |

### Direkta kandidater

- VAR-01, VAR-02, FL-02, LINQ-05 och ASYNC-01 för deklarationer, kontrollblock, anropskedjor och vidarebefordrande metoder.
- DOK-07, FMT-01, FMT-08, FMT-09, STR-01, STR-03, STR-04 och STR-05 för direktiv, C#-formatering och ordning.
- CS-06 och CS-08 för lokala funktioner och implementationer i interface.

### Projektstyrda kandidater

- NAM-05, NAM-08, BLZ-06, FMT-02, STR-08 och STR-10 behöver namnkonventioner, roller och mappundantag.
- DB-02, LINQ-06, DOM-05, TYP-02, TYP-04, TYP-05, DI-01, DI-06, DI-07, FEL-06, ARK-02 och API-03 behöver kontrakts- och lagerkarta.
- NULL-04, TEST-08, TEST-09 och TEST-10 behöver projektets utgångsläge och testkonventioner.

## Så arbetar agenten

Föreslagen kommandoyta. Kommandona är illustrativa.

```powershell
kodstandard analyze --solution Example.sln --profile roles.json --summary
kodstandard show --run senaste --rule CS-06 --limit 10
kodstandard show --run senaste --file ÄrendeService.cs --context 3
kodstandard analyze --solution Example.sln --changed --since HEAD
kodstandard fix --run senaste --rule FL-02 --dry-run
```

Exempel på sammanfattning med fiktiva siffror.

```text
Körning 42    12 projekt laddade av 12    663 C#-filer
CS-06     3 avvikelser    lokala funktioner
FMT-03   37 signaler      kontrollera läsbarhet
ARK-02    ej bedömd       presentationens projektroll saknas
```

Agenten hämtar bara relevanta rader. Visa regel, observation, kodplats, varför den är relevant och eventuellt undantag. Ge fullständiga sökvägar i maskinresultatet så filer med samma namn kan särskiljas. Räkna inte regelträffar som antal unika fel när flera regler avser samma kodställe.

## Teknisk utformning

1. **Regelkatalog.** Versionsbind varje kontroll till regel-ID, originalrubrik, omfattning, möjliga undantag och testfall. Behåll standarden som källa. Knyt flera tekniska kontroller till samma regel vid behov. Flagga ändrad källtext för ny sakgranskning. Se [verifieringen](../README.md).
2. **Befintligt stöd.** Läs projektets effektiva inställningar. Återanvänd befintlig diagnostik när den överensstämmer med regeln. Mappa IDE0011 till FL-02 och IDE0161 till STR-03 där de gäller. Undvik dubbelrapportering. Att tysta IDE0039 förbjuder inte lokala funktioner. CS-06 behöver en egen kontroll. CA2016 ger underlag för ASYNC-02 men avgör inte verksamhetskravet i ASYNC-05.
3. **Egna analyser.** Registrera syntaxkontroller för lokala funktioner, regiondirektiv och interfacekroppar. Använd symboler för typidentitet, synlighet och implementerade interface, operationer för metodanrop och argument. Låt CLI:t läsa projektgrafen via MSBuildWorkspace och komplettera med utvärderade projektinställningar. Kontrollera alla valda målramverk. Håll projektspecifik logik utanför generella regler.
4. **Projektprofil.** Ange projektroller, tillåtna beroenden, registrerade domäntyper, undantag och testkonventioner. Exempelvis får Web registrera Persistence medan Presentation ska sakna åtkomst även via transitiva referenser. Markera saknade roller, olösta symboler, ej laddade projekt och okända villkor som ej bedömda. Håll genererad kod utanför stilkontroller men använd dess symboler när de behövs. Visa Razor-markup och CSS som separat täckning. Förväxla inte genererad C# med användarens markup.
5. **Återanvänd resultat.** Dela en inläst lösning mellan kontrollerna. Lagra lokalt ett körnings-ID och strukturerade resultat med regelversion, projekt, målramverk, indatafingeravtryck, diagnostik och täckning. Spara normalt inga kodutdrag. Återanvänd syntaxresultat per oförändrad fil med samma tolkningsinställningar. Förnya semantiska resultat vid ändrade beroenden, globala importer, genererad kod, referenser, projektprofil eller analysregler. Hantera tillagda, flyttade och raderade filer. Vid osäkerhet kör om berörda projekt. Jämför periodiskt mot full körning. Redovisa när ett tidigare resultat blivit inaktuellt.
6. **Utdata.** Kort text till agenten. JSON för urval och vid behov SARIF till byggmiljön. Visa antal kontrollerade och uteblivna projekt. Skilj nya avvikelser från befintlig baslinje och ofullständig analys. Endast överenskomna, verifierade kontroller ska senare kunna stoppa ett bygge.

## Tre fall som avgör kvaliteten

| Regel | Ska rapporteras | Ska inte ge samma besked |
|---|---|---|
| CS-06 | Verklig lokal funktion även när static | Privat metod, lambda eller text i kommentar/sträng |
| CS-08 | Metodkropp, uttryckskropp eller implementerad accessor i interface | Signatur med valfri parameter utan kropp eller vanlig implementerande klass |
| FMT-03 | Visa lång rad som granskningssignal med fil och rad | Automatisk omskrivning av text, URL, råsträng eller läsbar längre signatur |

Testa även samma symbolnamn i olika namnrymder, CRLF och LF, villkorskompilering, ofullständigt projekt, flyttade filer och ändrat kontrakt i beroendeprojekt. Validera A och P med positiva och negativa exempel. Jämför mot manuellt granskade urval, redovisa falska larm, missade fall och ej bedömda delar per kontroll. Mät även svarsstorlek och tid vid första och upprepad körning.

## Föreslagen första leverans

Börja läsande med CS-06, CS-08, DOK-07, FL-02, STR-03 och FMT-03. Prova på ett avgränsat urval i en referenslösning. Nästa steg är LINQ-05, FMT-08/09 och ett enda lagerfall för ARK-02. Utvärdera om profilerna är värda underhållet innan fler arkitekturregler införs.

Separera kontroll och rättning. Börja med förhandsvisning av klamrar för enkla fall utan kommentarer eller direktiv vid brytpunkten. Kontrollera att underlaget är oförändrat, visa diff, bygg, kör tester och verifiera att andra körningen inte gör fler ändringar. Att flytta en lokal funktion, ändra async eller bryta en lång sträng kräver separat bedömning.

## Tekniska källor

Microsoft beskriver [analyser och kodrättningar](https://learn.microsoft.com/en-us/dotnet/csharp/roslyn-sdk/tutorials/how-to-write-csharp-analyzer-code-fix) som separata delar. För befintliga kontroller se [IDE0011](https://learn.microsoft.com/en-us/dotnet/fundamentals/code-analysis/style-rules/ide0011), [IDE0161](https://learn.microsoft.com/en-us/dotnet/fundamentals/code-analysis/style-rules/ide0160-ide0161), [IDE0039](https://learn.microsoft.com/en-us/dotnet/fundamentals/code-analysis/style-rules/ide0039) och [CA2016](https://learn.microsoft.com/en-us/dotnet/fundamentals/code-analysis/quality-rules/ca2016).
