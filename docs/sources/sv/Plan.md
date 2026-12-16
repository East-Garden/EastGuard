# Genomförandeplan för EastGuard · 0.2.0

Svensk ögonblicksbild den 16 december 2026. Följ [den aktuella planen](../../Plan.md) för fortsatt arbete.
[Arkitekturen](../../Architecture.md) beskriver vägvalen och [utvärderingen](../../Evaluation.md) innehåller
mätningar och begränsningar. Projektet har inga databasberoenden eller schemaändringar.

## Genomfört

| Etapp | Resultat | Verifiering |
|---|---|---|
| 0.1 · Regelkatalog och analys | Sex syntaxregler och en semantisk del av LINQ-05. | Syntax, bindning och undantag. |
| 0.1 · Projekt och kommandorad | Enskilda filer, projekt, sln och slnx. Täckning, förklaringar och besked om ofullständig analys. | Flera målramverk, ändrade beroenden, utebliven återställning och saknade projekt. |
| 0.1 · Historik och paket | Versionshanterad JSON, urval, jämförelse av antal, aktualitet och lokal installation. | Frågor utan MSBuild, tillagda och borttagna filer, skadad historik och jämförelse med full körning. |
| 0.2 · Engelska | Kod, kommandon, katalog, tester, instruktioner och dokumentation på engelska. | Kontrollsumma och alla 271 regel-ID:n. |
| 0.2 · Kalibrering | Hel lösning, stöd för källkodsgeneratorer och projektets diagnostikundantag, stabilare nycklar för återanvändning. | Upprepade körningar, manuell granskning, oberoende kontroller, syntetiska exempel och installerat verktyg. |
| 0.2 · Nya kontroller | FMT-07, FMT-09 och valbar ARK-02 med projektroller. Undantag för parade migreringsfiler. | Separata ID:n, switch-grenar, undantag, beroendevägar och saknade roller. |

## Fortsättning

1. Mät fullständiga och upprepade körningar på fler lösningar och SDK-versioner. Redovisa kompilering,
   generering och sparade frågor var för sig. Använd sparade resultat vid upprepade frågor om samma körning.
2. Märk fler exempel och motexempel för hand. Bedöm nyttan av FMT-03. Undersök direktiv, delvis genererade
   filer, rollkartor och fler former av LINQ-kedjor.
3. Jämför enskilda fynd efter flytt, radförskjutning, tillägg och borttagning. Jämför med full körning efter
   ändrade beroenden och projektinställningar före Git-baserat urval.
4. Prioritera agentens arbetsflöde. Utvärdera JSONL och SARIF. Kräv belagd precision och hantering av
   ofullständig analys före en byggspärr. Verifiera IDE-kompatibilitet separat. Väg eventuell tidsvinst
   med en långlivad tjänst mot kostnaden för isolering och aktualitetskontroll.
5. Börja senare med förhandsvisning av klamrar för enkla fall. Kräv oförändrat underlag, läsbar diff,
   bevarade kommentarer och direktiv, lyckade byggen och tester samt tom diff vid andra körningen.

## Verifiering

Kontrollera standarden, bygg och testa i Release, paketera och kör paketprovet. Analysera verktygets
egen lösning. Använd en isolerad kopia vid referensprov. Kontrollera originalets Git-status och
kontrollsummor. Behåll endast anonyma sammanställningar och ta bort kopian. Kontrollera länkar och
uppdatera den privata sammanfattningen. Publicering, ändring av standarden och commits kräver godkännande.
