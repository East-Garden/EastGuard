# Kodgranskningschecklista för C# och .NET

Version 1.0 · 15 december 2026 · [Personlig kodstandard](Personlig-kodstandard.md) · [Agentinstruktion](AGENTS.md)

Välj de avsnitt som berör ändringen. Följ ett verkligt användningsfall från indata till sparat eller visat resultat. Börja med sådant som kan ge felaktiga beslut, förlorade data eller brutna kontrakt. Referenserna inom parentes går att söka upp i kodstandarden.

## Snabbgranskning av varje ändring

- [ ] Jag kan beskriva det ändrade beteendet, vem som berörs och vad som ska fungera precis som tidigare.
- [ ] Ändringen följer projektets uttryckliga regler. Andras pågående arbete är bevarat och orelaterade ändringar har hållits utanför. (ARB-01, ARB-03, ARB-17)
- [ ] Den som läser anropet kan följa villkor, fel, sidoeffekter och sparning i ordning. (KF-03, MET-04)
- [ ] Metodresultat har beskrivande namn före andra anrop och konstruktorer, även vid await. Kontrollera typ och överlagring för enkla tekniska värden, standardkonverteringar och testavläsningar direkt i assertions. De saknar sidoeffekter, verksamhetslogik, ytterligare anrop, await, villkorsuttryck och tilldelningar. Testobjektet anropas separat. Deklarativa undantag följer verifierade ramverkskrav. (MET-04)
- [ ] Föreslagna abstraktioner har ett konkret syfte. Regler som måste ge samma beslut delas på ett ställe. (KF-04 till KF-06, DRY-01)
- [ ] Testerna skulle upptäcka den mest sannolika regressionen. Det framgår vilka kontroller som körts och vad som återstår. (TEST-01, TEST-44, TEST-50)

## Ansvar och läsbarhet

- [ ] Enkla villkor står där de används. Svåra villkor har begripliga namn. Delregler med verksamhetsbetydelse hör hemma hos den typ som äger informationen. (KF-01, KF-07)
- [ ] Tidsberoenden är explicita. Getters och setters har inga dolda anrop eller sidoeffekter. (KF-09, KF-13, TEST-21)
- [ ] Metoder med många argument har granskats. Paginering har en egen typ. Svårtolkade literaler har namngivna argument. (MET-05, CS-09)
- [ ] Domänens ID:n och viktiga värden har lämpliga typer. Lokala tuples och anonyma typer förblir enkla. (DOM-05, DOM-06, CS-02, CS-05)
- [ ] LINQ använder metodsyntax och läsbara steg. Uppslag eller komplicerade villkor i loopar är lätta att följa. (LINQ-02, LINQ-04, LINQ-05)
- [ ] Kod som flyttats till en hjälpmetod eller klass har ett tydligt ansvar. Ingen ny lokal funktion, region, implementation i interface eller generell hjälpfunktion med funktionsargument har smugit sig in. (CS-06, CS-08, DOK-07)

## Lager och persistens

- [ ] Projektberoenden och synlighet hindrar presentationen från att gå direkt till repositories. Applikationslagret kan använda kontrakten utan att känna till EF. (ARK-02, ARK-03, DB-02)
- [ ] Domänmodeller och databasentiteter är separata. Inga spårade entiteter eller `IQueryable` lämnar repositoryt. (DB-01, EF-04)
- [ ] Läsningar har lämplig projektion och spårning. Uppslag, sortering och paginering hanterar noll, en eller flera träffar enligt kontraktet. (DB-08, EF-02, EF-06)
- [ ] Arbetsenheten är tydlig. Skrivande metoder sparar själva. Ändringar som måste höra ihop kan inte lämnas halvfärdiga. (DB-05)
- [ ] Grundmodellens uppdatering kan inte skriva över självständigt redigerade relationer. När en hel samling ska ersättas hanteras även borttagningar och tomma urval. (DOM-02, EF-08)
- [ ] Ändrade frågor undviker onödiga anrop och bevarar hanteringen av dubbletter och saknade värden. (ARB-10)
- [ ] Användaren har uppmärksammats på schemaändringar. Migrering och uppgradering av befintliga data har verifierats när det är relevant. Delade miljöer kräver godkännande. (ARB-13, TEST-24, TEST-51)

**Kontrollfall för relationer.** Läs ärendet, spara en anteckning i en separat arbetsenhet och ändra därefter status med det äldre underlaget. Kontrollera både status och anteckning i en ny kontext. (TEST-29)

## Fel, API:er och asynkron kod

- [ ] Obligatoriska och frivilliga uppslag hanteras olika. En tom samling går att iterera. Tekniska fel kan inte feltolkas som uteblivna träffar. (DB-08, NULL-03)
- [ ] Servern kontrollerar aktuellt tillstånd. Undantagstypen styr åtgärden och presentationen formulerar användartexten. (FEL-01, FEL-02, FEL-05)
- [ ] Avbrott skickas vidare fram till en medvetet vald gräns. Det är klart vad som händer vid avbrott efter sparning. (ASYNC-02, ASYNC-05)
- [ ] API-kontraktet skiljer skrivbara fält från svar. Externa konsumenter och kompatibilitet har bedömts innan kontraktet ändras. (API-03, ARB-12)
- [ ] API-klienten kan användas utan applikationskod. Anroparen mappar till request och från response. Klienten översätter kända och okända fel enligt kontraktet. (API-06, API-10, API-11)

**Kontrollfall för fel.** Skicka två svar med HTTP 409, ett med en känd problemtyp och ett med en okänd. Kontrollera undantagstypen och att relevanta detaljer bevaras även om feltexten ändras. (TEST-35)

## Blazor och användarflöden

- [ ] Varje tillstånd har en ägare och rätt livslängd. Två instanser av samma komponent kan användas utan att påverka varandra. (BLZ-07, BLZ-08)
- [ ] Ett gammalt svar kan varken ersätta aktuella data, visa fel i fel vy eller släcka pågående laddning. (BLZ-11)
- [ ] Redigering sker i egen modell. Valideringsfel visas vid rätt fält och osparade ändringar skyddas vid avbrytande och navigering. (FORM-01, FORM-05, FORM-09)
- [ ] Upprepade klick kan inte orsaka oönskade dubbla operationer. Ett nytt läsförsök efter bekräftad sparning upprepar bara läsningen. (FORM-10, FORM-11)
- [ ] Berörda vyer har öppnats när det är möjligt. Granska relevanta skärmstorlekar, etiketter, tangentbord, fokus, felåterkoppling och konsol. (UI-05, TEST-43)

**Kontrollfall för laddning.** Växla snabbt från 123 till 456 och tillbaka till 123. Låt det första anropet komma sist. Kontrollera att den senaste laddningen vinner även när första och sista ID:t är identiska. (BLZ-11)

## Tester, stil och leverans

- [ ] Tester verifierar ett sammanhängande utfall och relevanta uteblivna sidoeffekter. En intern omstrukturering med samma beteende ska normalt inte kräva omskrivna tester. (TEST-04, TEST-15, TEST-22)
- [ ] Fasta scenarier kan återskapas. Databastester isolerar data utan rollback. Risken för påverkan mellan körningar är bedömd. (TEST-19, TEST-25)
- [ ] Vid buggfix finns om möjligt ett test som fallerade av rätt anledning före ändringen. Varierande resultat är utredda eller öppet redovisade. (TEST-44, TEST-48)
- [ ] Namn, filstruktur, tomrader och radbrytningar följer konventionerna. Kommentarer förklarar skäl. Kontraktets relevanta undantag är dokumenterade. (NAM-01, DOK-01, DOK-05, FMT-08, STR-01)
- [ ] Nya paket har motiverats och versionsändringar begränsats till uppgiften. Git-åtgärder och miljöändringar ryms i användarens mandat. (ARB-08, ARB-09, ARB-16, TEST-51)

## Formulera ett fynd

Ange fil och rad, vilket scenario som utlöser felet, observerbar konsekvens, rekommenderad åtgärd och hur den kan verifieras. Skilj på bekräftade fel, risker och stilförslag. Samla uppskjutna vägval enligt ARB-07.

**Exempel** · `ÄrendedetaljerPage.razor.cs`, metoden `SparaAsync`. Om omladdningen misslyckas efter bekräftad skrivning erbjuds användaren att spara igen. Det kan registrera åtgärden två gånger. Visa att sparningen lyckades och erbjud ett nytt läsförsök. Simulera ett läsfel och verifiera att endast en skrivning sker. (FORM-11)
