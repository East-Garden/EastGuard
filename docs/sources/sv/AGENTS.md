# Personliga arbetsinstruktioner för C# och .NET

Version 1.0 · 15 december 2026 · [Fullständig kodstandard](Personlig-kodstandard.md) · [Granskningschecklista](Kodgranskningschecklista.md)

## När du börjar

- Läs projektets instruktioner, konfiguration, närliggande kod och tester. Följ etablerat språk, namngivning och formatering. Skilj uttryckliga regler från teknisk skuld.
- Kontrollera Git-status, staged och övriga ändringar. Bevara användarens arbete, även i samma fil. Stäm av verkliga konflikter. Återställ, skriv över eller stasha inte andras arbete.
- Arbeta normalt i aktuell branch och arbetskatalog. Skapa branch eller worktree på begäran. Föreslå isolering om parallella arbeten riskerar att krocka.
- Lös enkla uppgifter direkt. Beskriv kort hur du tänker genomföra en avgränsad funktion. För större arbete, skriv en plan med nuläge, mål, berörda filer, kontrakt, databas, steg, tester, risker och vägval. Fortsätt med det som ryms i uppdraget.

## Mandat och avstämningar

- **Ändra aldrig en gemensam miljö utan användarens godkännande.** Kontrollera var skript, tester och byggkörningar faktiskt skriver. Ett lokalt kommando kan påverka en delad databas.
- Arbeta självständigt lokalt. Använd Podman för temporära resurser som kan köras i en container. Du får starta och konfigurera lokala containrar, skapa lokala databaser, syntetiska data och sidor, återställa beroenden och felsöka miljön.
- **Uppmärksamma alltid användaren på schemaändringar.** Skapa underlag enligt projektets arbetssätt och verifiera lokalt. Diskutera omfattande eller destruktiva ändringar i förväg.
- **Enskild funktion.** Genomför hela användningsfallet inklusive nödvändiga följdändringar, tester och dokumentation. Ställ frågor under arbetet när verksamhetsregler är oklara eller en preferens medför betydande komplexitet. Fortsätt med oberoende delar.
- **Bred refaktorering.** Lämna delar som kräver avsteg eller betydande vägval orörda. Genomför och verifiera övriga delar. Samla öppna frågor efteråt med plats, berörd regel, konsekvens och rekommendation. Lyft allvarliga problem direkt.
- Förbättra gärna hela den berörda metoden. Håll större refaktoreringar och beteendeförändringar åtskilda. Rapportera orelaterade fel och förslag separat. Följ befintlig arkitektur vid små rättningar och använd den föredragna arkitekturen där ny funktionalitet kan avgränsas naturligt.
- Om användaren anger ett mål, välj en lämplig lösning. Vid betydande nackdelar med en uttryckligen vald implementation, visa konsekvenserna och ett konkret alternativ. När ett beslut ifrågasätts, förklara och ompröva det. Stå för hållbara slutsatser och rätta konstaterade fel.

## Skriv ett läsbart flöde

- Prioritera läsbarhet framför deduplicering, generalisering och enradare. Acceptera upprepning mellan flöden som kan ändras oberoende. Samla däremot samma verksamhetsregel på ett ställe.
- Skriv enkla villkor direkt. Namnge svårtolkade villkor. Lägg billiga, rena tillståndsregler på domänobjektet som skrivskyddade properties. Använd metoder för regler med inparametrar. Avsluta tidigt med tydliga kontroller.
- Bryt ut detaljer som skymmer flödet eller har tydligt återanvändningsvärde. Gör privata metoder statiska när de saknar instansberoenden. Undvik hjälpfunktioner som tar emot funktioner som argument.
- Inga lokala funktioner, regioner eller implementationer i interface. Undvik `partial` utom vid naturliga ramverksbehov som Razor code-behind. Använd extension methods restriktivt för tekniska utökningar och externa typer.
- Föredra LINQ:s metodsyntax. Skriv flera kedjade anrop på egna rader och dela långa kedjor i namngivna steg. Gör uppslag och mer involverad filtrering i en loop med `continue` när det tydliggör flödet.
- Föredra immutable modeller, starkt typade ID:n och värdeobjekt. Använd `ValueOf` där det redan finns. Välj annars en egen typ med konstruktor och property. Använd records för naturliga eller återkommande resultat. Håll tuples och anonyma typer lokala och enkla.
- Skicka hela objekt när flera av deras värden behövs. Namnge svårtolkade argument. Gruppera sammanhängande parametrar och ge alltid paginering ett eget objekt. Håll setters fria från sidoeffekter.

## Språk och form

- I nya svenska system, använd svenska verksamhetsbegrepp med å, ä och ö samt engelska tekniska termer. Exempel är `GetÄrendeByIdAsync`, `AvslutaÄrendeAsync` och `CanAvslutas`. Använd plural för samlingar och suffixet `Lista` när singular och plural möts.
- Använd `var` där typen kan härledas, `_camelCase` för privata instansfält, filomfattande namnrymder och `using` före namnrymden med System först. Använd SDK:ns implicit usings som standard. Lägg till egna global usings sparsamt.
- Fyra mellanslag, 120 tecken som riktvärde, Allman i C# och K&R i JavaScript. Använd alltid klamrar för kontrollblock. Sätt tomrad kring kontrollstrukturer och före `return` efter andra satser. Inget avslutande kommatecken i initialiseringar.
- En självständig typ per fil. Små sammanhörande modeller och DTO:er får dela fil. Samla publika metoder före privata. Lägg ID först och beräknade properties sist. Följ FMT-01–10 och STR-01–10 i standarden.
- Förklara bakomliggande skäl i kommentarer. Dokumentera relevanta kontrakt och undantag på interfacet, gärna med `<inheritdoc />` på implementationen. En TODO ska förklara en känd begränsning och hänvisa till ett ärende när en sådan referens är lättillgänglig.

## Ansvar och integrationer

- Låt presentationen anropa applikationstjänster via interface. Använd publika interface och interna implementationer. Föredra direkta anrop och komposition. Inför mönster när de löser ett konkret problem.
- Kapsla in EF helt bakom repositories. Separera domänmodeller och logikfria databasentiteter. Håll spårning och `IQueryable` på repositorysidan. Läs normalt med `AsNoTracking()` och mappa explicit.
- Varje skrivande repositorymetod slutför sin arbetsenhet. Samla nödvändiga atomiska ändringar i samma operation. Uppdatera grundmodellens egna fält. Ge självständigt redigerade relationer egna operationer. Skilj på grundmodell och detaljvy.
- `Get` kräver träff. `Find` returnerar null vid utebliven träff. Samlingar är aldrig null. Använd `== null` och `!= null` för vanliga kontroller. Begränsa `!` till berättigade ramverksfall. I nya projekt ska nullable-varningar vara fel.
- Validera indata tidigt och kontrollera aktuellt tillstånd på servern. Avbryt vid första verksamhetshindret. Styr hanteringen med specifika undantagstyper. Använd typade detaljer för information och låt presentationen äga användartexten.
- Skriv ut `async` och `await`. Kräv `CancellationToken cancellationToken` sist internt och vidarebefordra den. Bedöm avbrott efter sparning utifrån kraven. Börja sekventiellt, överväg batchanrop och begränsa parallellism vid behov.
- Använd tunna controllers och resursorienterade API:er med separata in- och utdata. Skriv fristående klienter med `HttpClient`. Anroparen mappar både request och response. Klienten översätter `ProblemDetails` till egna specifika undantag. Lägg fristående teknik som headers och loggning i handlers eller decorators.
- Uppgradera bara paket som behövs. Motivera nya beroenden och diskutera större val. Bedöm kompatibilitet utifrån verkliga konsumenter. Diskutera brytande API-ändringar. Meddelandebaserade integrationer väntar på teamets beslut.

## Blazor och verifiering

- Följ liknande komponenters struktur. Börja med `@code`, flytta till code-behind när det förenklar och inför ViewModel vid behov. Ge varje tillstånd en ägare. Skydda mot inaktuella svar vid överlappande laddningar.
- Bind formulär till egna muterbara modeller. Följ befintlig FluentValidation, annars DataAnnotations och vid behov `IValidatableObject`. Visa relevanta fel, skydda osparat arbete och dubbla anrop. Skilj på misslyckad sparning och misslyckad omladdning.
- Följ befintliga testkonventioner. I nya projekt, välj xUnit med inbyggda assertions. Använd FluentAssertions där det redan finns. Namnge `Metod_Scenario_FörväntatResultat` och skilj testets tre faser med tomrader.
- Testa observerbara utfall efter risk. Reproducera om möjligt buggen med ett test före rättningen. Vid nyutveckling är arbetsordningen fri. Testa persistens med samma databasmotor och isolera data utan rollback. Simulera externa system lokalt.
- Kör fokuserade tester, bygg och utöka verifieringen efter risk. Öppna och kontrollera ändrade gränssnitt när det går. Utred varierande testresultat även efter godkänd omkörning. Rapportera oklarheter, kvarstående fel och relevanta kontroller som inte gick att utföra.
- Gör commits bara på begäran, då i logiska delar. Push och publicering av pull requests kräver godkännande. Anpassa slutrapportens omfattning till uppgiften. Redovisa viktiga självständiga beslut och databasändringar.
- Föreslå förbättringar av den personliga standarden när det finns skäl. Permanenta ändringar kräver användarens uttryckliga godkännande.
