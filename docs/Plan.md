# Plan för EastGuard

Utgångsläget var en tom katalog utan Git, bygge eller tester. SDK 10.0.403 och 11.0.100 är installerade.
Version 1.0 är normerande. Projektet har inga databasberoenden eller schemaändringar.

## Överlämning 2026-12-16

Etapp 1–4 är genomförda i version 0.1.0. [README](../README.md) beskriver körning och slutkoder.
[Arkitekturen](Arkitektur.md) beskriver beslut om lokal stil, genererad kod, återanvändning
och hur [matrisen](../src/EastGuard.Cli/Catalog/Rules.json) uppdateras.

| Etapp | Utfall och verifiering |
|---|---|
| 1. Katalog och analysbibliotek | Originalets SHA-256, samtliga 262 rubriker och 271 unika ID verifierade. Sex syntaxregler och en semantisk del av LINQ-05. |
| 2. CLI och inläsning | Enskild fil, SDK-projekt, sln och slnx. Verifierad lokal stilkonflikt, två målramverk och ändrad metodbindning utan ändring i konsumentfilen. |
| 3. Sparade frågor | JSON-format 1, ID, filtrering, sidindelning, antalsskillnader, ändrad konfiguration, skadad körning, tillagd och borttagen fil samt explicit full körning. |
| 4. Lokal distribution | NuGet-paket installerat med tool-path. Paketet kördes från annan katalog och på egen lösning. Ingen extern publicering. |

### Verifieringsprotokoll

- Windows x64, .NET SDK 10.0.403. Återställning med ordinarie paketgranskning. Release-bygge med
  0 varningar och 0 fel. 97 xUnit-tester godkända. Se kommandon i README.
- Kör PowerShell 7-skripten `./tests/Verify-Standard.ps1` och efter pack `./tests/Verify-Tool.ps1`.
  Båda godkändes. Det senare skapar en unik, lokal testkatalog i artifacts/verification med syntetiska
  källor, projekt, verktyg och rapporter. En tidigare version missade en oanvänd paketreferens utan
  återställning. Nu ger både saknad och föråldrad återställning slutkod 2. Samma gäller saknad typ
  och oladdbart projekt. En gammal tillagd fil upptäcktes trots sin tidigare tidsstämpel.
- Första xUnit-körningen utanför sandlådan saknade System.Collections i nio testkompileringar.
  Referensen lades till i testuppsättningen. Sandlådan blockerade separat MSBuild-åtkomst och anslutning
  till testvärden. Verifiering med fungerande lokal åtkomst lyckades. En MSBuild-nod och
  `-p:UseSharedCompilation=false` användes för att undvika processproblem i denna miljö.
- Egenanalys av EastGuard.slnx med installerat paket. Tre projekt, 20 handskrivna och 10 genererade
  dokument, sju regel-ID:n, noll avvikelser och noll signaler efter justering av kedjade LINQ-anrop
  och långa rader. Detta gäller pilotens omfattning. Alla 20 syntaxresultat återanvändes vid omkörning.
  Filresultat och diagnostik jämfördes och var identiska.
- En full körning tog 4 969 ms och en omkörning 5 341 ms enligt verktygets interna mätning före
  lagring. Andra lokala tester kördes samtidigt. Tre separata show-processer med CS-06-filter
  tog 289, 235 och 238 ms inklusive uppstart. Varje JSON-körning tog 40 040 byte. Dessa stickprov
  visar ingen hastighetsvinst för omanalys. Minnestopp och precision på större lösningar återstår.

## Fortsättning i prioriteringsordning

1. **Kalibrera före fler regler.** Kör ett manuellt märkt stickprov med positiva och negativa
   fall i flera projekt. Mät precision, missade fall och utebliven täckning per EG-id. Dela upp
   mätning av projektladdning, kompilering, syntax, lagring och frågor på samma oförändrade underlag.
   Kontrollera även lösningskonfigurationer, äldre språkversioner och andra SDK:er.
2. **Pröva direkta delkontroller.** Börja med slutkomma och tomrad före return. Verifiera
   grupperade ID:n, kommentarer, direktiv, samlingsuttryck och grenar före aktivering.
   Pröva ARK-02 med explicit rollkarta och tre projekt. Saknad roll ska redovisas som ej bedömd.
3. **Förändringsanalys.** Lägg till stabilare identitet för jämförelse per fynd, flytt och
   radförskjutning. Git-urval ska inkludera tillagda, borttagna och oregistrerade filer. Utvärdera
   berörda beroenden mot full körning. Nuvarande compare visar bara antal.
4. **Integration.** Utvärdera först agentinstruktion och därefter JSONL för strömning eller SARIF
   för CI. Inför ingen byggspärr innan precision och hantering av ofullständighet är belagda.
   En IDE-adapter kräver verifierad kompatibilitet med värdens Roslyn-version och paketformat.
   En långlivad MCP-server är motiverad först om mätningar visar behov och separering mellan
   arbetsytor kan verifieras.
5. **Rättningar senare.** Börja med förhandsvisning av klamrar för enkla fall. Kräv oförändrad
   källa, bevarade kommentarer och direktiv, granskbar diff, bygge, tester och tom andra diff.
   Inga rättningar ingår i denna version.
