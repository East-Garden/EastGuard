# Regelmatris för Roslyn och EastGarden Readable Code Standard 1.0

[Verktygsförslag](Verktygsforslag.md) · [Kodstandard](https://github.com/East-Garden/ReadableCodeStandard/blob/main/sv/Standard.md) · [Granskningschecklista](https://github.com/East-Garden/ReadableCodeStandard/blob/main/sv/Kodgranskningschecklista.md)

Bedömning av möjlig funktionalitet 2026-12-15. **A** direkt kontroll i C#, **P** kontroll med deklarerade projektregler, **S** signal för granskning, **M** manuell bedömning eller annan verifiering. Kolumnen Kontroll avgränsar exakt vad verktyget tänks pröva. Varken A eller P innebär att en automatisk rättning är säker.

Varje rad motsvarar en originalrubrik. Grupperade ID:n bedöms tillsammans eftersom originalet inte anger exakt vilket delbeslut som tillhör varje ID. Siffrorna räknar alla ID:n inom gruppen. 262 grupper innehåller 271 unika ID:n. Sök på exempelvis CS-06 eller rubrikord. Fördelning i ordning A, P, S, M är 15, 22, 134, 100.

## 1. Kodflöde och villkor

| Regel | Nivå | Originalrubrik | Kontroll eller bedömning |
|---|---|---|---|
| KF-01, KF-02 | M | Namnge det som behöver förklaras | Läslighet och behov av namn kräver sammanhang. |
| KF-03, KF-11 | S | Behåll ett sammanhängande flöde | Hitta egna hjälpare med delegatparametrar. Bedöm syfte och centrala domänbegrepp. |
| KF-04, KF-05, KF-06 | M | Skilj på samma uttryck och samma beslut | Samma uttryck kan representera olika verksamhetsbeslut. |

## 2. Beräknade properties på domänmodeller

| Regel | Nivå | Originalrubrik | Kontroll eller bedömning |
|---|---|---|---|
| KF-07, KF-08 | S | Uttryck tillstånd med en property | Hitta getters med skrivningar eller anrop och kontrollera radbrytning. Kostnad kräver bedömning. |
| KF-09, KF-10 | S | Välj mellan metod och delregel | Flagga t.ex. klocka eller I/O i getter. Bedöm delregelns betydelse. |

## 3. Muterbarhet och tilldelningar

| Regel | Nivå | Originalrubrik | Kontroll eller bedömning |
|---|---|---|---|
| KF-12 | S | Föredra oföränderliga objekt | Lista muterbara domänproperties, undanta entiteter. Bedöm behovet. |
| KF-13 | S | Gör tilldelningar förutsägbara | Hitta setters som skriver andra fält och rena tilldelningsmetoder. Indirekta effekter kan döljas. |

## 4. Gränsen mot databasen

| Regel | Nivå | Originalrubrik | Kontroll eller bedömning |
|---|---|---|---|
| DB-01 | S | Separera alltid modellerna | Matcha EF-entiteter mot domäntyper och hitta beräknade properties. Logikens betydelse kräver bedömning. |
| DB-02 | P | Kapsla in EF helt bakom repositoryt | Förbjud EF-symboler och lagringstyper utanför utpekad persistensyta. Kontrollera även generiska returtyper. |
| DB-03 | S | Avgränsa varje arbetsenhet | Lokalisera spridda sparanrop. Transaktionens avsikt kräver granskning. |
| DB-04 | M | Kombinera vanliga och specifika repositorymetoder | Bedöm vilka operationer modellen behöver. |
| DB-05 | S | Låt skrivande repositorymetoder slutföra sin arbetsenhet | Följ kända skriv- och sparanrop. Atomisk effekt verifieras i integrationstest. |
| DB-06 | S | Uppdatera hela modellen som standard | Jämför fält och tilldelningar mot tillåten uppdateringsmodell. Verifiera faktiskt sparande. |
| DB-07 | M | Låt den senaste sparningen vinna som standard | Samtidighetsbehov avgörs av verksamheten. |
| DB-08 | S | Låt Get och Find ange vad som händer om objektet saknas | Kontrollera nullbarhet, synliga returer och undantag mot Get/Find. Testa felvägar. |
| DB-09 | S | Namnge repositorymetoder så att uppgiften framgår | Sök saknad ById och överlagrade uppslag. Bedöm andra söknycklar. |

## 5. Metoder och ansvar

| Regel | Nivå | Originalrubrik | Kontroll eller bedömning |
|---|---|---|---|
| MET-01 | M | Låt kontrollflödet styra vad som hör ihop | Avgör om en detalj skymmer flödet. |
| MET-02 | S | Välj argument utifrån vad metoden behöver från varje objekt | Spåra flera argument från samma objekt. Bedöm mottagarens behov. |
| MET-03 | S | Markera privata metoder som static när det är möjligt | Kontrollera privata metoders instansberoenden. Undanta t.ex. nödvändig instansbindning. |
| MET-04 | S | Visa kontrollflödet och namnge mellanresultat | Ursprunglig nivå S. Från 2026-12-18 gäller P i EastGuard. Namnge metodresultat före anrop och konstruktorer. Verifiera undantag för tekniska värden, konverteringar, testavläsningar och ramverksuttryck. Granska osäkra fall. |
| MET-05 | S | Gruppera parametrar efter betydelse | Kräv känd pagineringstyp. Visa 4–5 parametrar som signal utan fast max. |

## 6. Namngivning

| Regel | Nivå | Originalrubrik | Kontroll eller bedömning |
|---|---|---|---|
| NAM-01 | M | Följ kodbasens språk | Domänspråk och etablerade konventioner behöver tolkas. |
| NAM-02 | M | Förtydliga när flera objekt behöver särskiljas | Bedöm när korta namn behöver förtydligas. |
| NAM-03 | S | Använd förkortningar selektivt | Kontrollera angivna förkortningar som ordsegment enligt projektets ordlista. |
| NAM-04 | S | Anpassa lambdaparametrar efter uttryckets komplexitet | Visa kortnamn i nästlade lambdor. Komplexitet är en bedömning. |
| NAM-05 | P | Kombinera engelska prefix med svenska verksamhetsbegrepp | Kontrollera prefix för bool-properties mot godkända prefix och undantag. |
| NAM-06 | M | Välj verb efter operationens innebörd | Avgör om verbet beskriver teknik eller verksamhet. |
| NAM-07 | S | Välj konstruktor och fält efter klassens behov | Kontrollera privata fältnamn och explicit muterbart tillstånd. Antal beroenden är inget tröskelvärde. |
| NAM-08 | P | Skriv förkortningar som ord i sammansatta namn | Kontrollera kända förkortningars skiftläge enligt ordlista. |
| NAM-09 | S | Använd plural och särskilj samlingen från ett enskilt objekt | Känn igen samling och element i samma scope. Svensk böjning kräver ordlista eller granskning. |

## 7. Variabler, typer och mellanresultat

| Regel | Nivå | Originalrubrik | Kontroll eller bedömning |
|---|---|---|---|
| VAR-01 | A | Använd var för lokala variabler | Kontrollera typ som kan ersättas med var med bibehållen bindning. Hantera target-typed new. |
| VAR-02 | A | Låt den deklarerade typen styra syntaxen för samlingar | Kontrollera lokala samlingar och typade initialiseringar där samlingsuttryck stöds. |
| VAR-03 | M | Returnera enkla uttryck direkt | Bedöm om direkt retur eller namngivna steg är tydligast. |
| VAR-04 | M | Placera konstanter efter sammanhang | Avgör om ett värde är en konstant och var det hör hemma. |
| VAR-05 | M | Behåll självförklarande jämförelser i villkoret | Bedöm självförklarande engångsjämförelser. |

## 8. Villkor och kontrollflöde

| Regel | Nivå | Originalrubrik | Kontroll eller bedömning |
|---|---|---|---|
| FL-01 | M | Avsluta tidigt när en förutsättning saknas | Bedöm när tidiga returer och gemensamma villkor förenklar. |
| FL-02 | A | Använd alltid klammerparenteser | Kontrollera klamrar för villkor och loopar, inklusive en sats. Hantera else if som sammanhållen gren. |
| FL-03 | S | Använd villkorsoperatorn för enkla val | Hitta nästlade villkorsoperatorer och else efter retur. Bedöm komplexitet. |
| FL-04 | S | Föredra switch-uttryck när en nyckel avgör värdet | Identifiera alternativ som jämför samma värde och ger resultat. Bedöm sidoeffekter. |
| FL-05 | S | Välj jämförelsesyntax efter vad som kontrolleras | Hitta jämförelseformer och nullkontrollens ordning. Kontrollera överlagrade operatorer före ändring. |

## 9. LINQ, iterationer och samlingar

| Regel | Nivå | Originalrubrik | Kontroll eller bedömning |
|---|---|---|---|
| LINQ-01 | S | Gruppera villkor efter betydelse | Hitta frågesyntax och sammansatta filter. Bedöm om villkor hör samman. |
| LINQ-02 | S | Dela kedjan när uppgiften ändras | Visa operationer och materialiseringar. Avgör var uppgiften ändras. |
| LINQ-03 | S | Välj mellan foreach och en separat metod | Identifiera flersatslambdor i Select. Välj loop eller metod efter sammanhang. |
| LINQ-04 | S | Filtrera enkla villkor före loopen och gör uppslag i loopen | Hitta uppslag i filter. Bedöm om undantag ska hoppas över och om källan är i minnet. |
| LINQ-05 | A | Bryt raden när flera metoder kedjas | Kontrollera rad för varje kedjat LINQ-anrop inklusive ToList. |
| LINQ-06 | P | Exponera färdiga listor från repositories som IReadOnlyList | Kontrollera färdiga listor mot Task<IReadOnlyList<T>> i markerade repositorykontrakt. |

## 10. Domänmodeller och verksamhetsregler

| Regel | Nivå | Originalrubrik | Kontroll eller bedömning |
|---|---|---|---|
| DOM-01 | M | Samla regler och handlingar som hör till samma uppgift | Ansvar för bedömning och utförande är verksamhetsberoende. |
| DOM-02 | M | Skilj på livscykel och uppdateringsansvar | Bedöm livscykel, ägarskap och vilka relationer som ska ersättas helt. |
| DOM-03 | M | Samla en återkommande verksamhetsoperation i en applikationstjänst | Identifiera samma verksamhetsoperation över användningsfall. |
| DOM-04 | S | Låt värdeobjekt ansvara för sina egna giltighetsregler | Hitta skapande som kringgår validering. Kraven på tillåtna värden behöver fastställas. |
| DOM-05 | P | Använd starkt typade identifierare | Kräv rätt ID-typ i registrerade positioner i domän och kontrakt. Undanta lagring och externa DTO:er. |
| DOM-06 | M | Bedöm behovet av värdeobjekt utifrån betydelse, regler och förväxlingsrisk | Avgör betydelse, förväxlingsrisk och särskilda regler. |

## 11. Records, värdeobjekt och API-kontrakt

| Regel | Nivå | Originalrubrik | Kontroll eller bedömning |
|---|---|---|---|
| TYP-01 | M | Välj form efter modellens storlek | Storlek och tydlighet avgör record-form. Inget generellt sealed-krav. |
| TYP-02 | P | Kräv att anroparen anger obligatoriska värden | Kontrollera required för uttryckligen obligatoriska properties, även bool, enum och samling. |
| TYP-03 | S | Representera ID:n utan extra paket | Hitta default för validerad struct. Bedöm ID-regler och typval. |
| TYP-04 | P | Följ projektets val av ValueOf | Kontrollera ValueOf-mönster eller konstruktor/property för utpekade typer per projekt. |
| TYP-05 | P | Håll API-kontrakten fristående från domänen | Förbjud domänreferenser i kontraktsprojekt och kontrollera DTO- och enumägarskap. |

## 12. Interface, beroenden och registrering

| Regel | Nivå | Originalrubrik | Kontroll eller bedömning |
|---|---|---|---|
| DI-01 | P | Ge varje tjänst ett interface | Kräv interface och interfaceinjektion för markerade tjänster, även vid en implementation. |
| DI-02 | S | Börja med ett sammanhängande repositoryinterface | Identifiera delade läs- och skrivinterface. Bedöm behovet. |
| DI-03 | M | Placera enkla beräkningar där de hör hemma | Beräkningens naturliga hemvist avgör. |
| DI-04 | S | Bedöm många beroenden utifrån hur tjänsten använder dem | Visa vilka metoder som använder vilka beroenden. Ingen antalsgräns. |
| DI-05 | S | Registrera beroenden per verksamhetsmodul | Kartlägg registreringsanrop och moduler. Dynamiska registreringar kräver verifiering. |
| DI-06 | P | Placera interfacet i det lager som äger kontraktet | Kontrollera kontraktens placering och tillåtna projektreferenser med rollkarta. |
| DI-07 | P | Använd publika interface och interna implementationer | Kontrollera public/internal samt känd explicit registrering per projekt. |
| DI-08 | M | Organisera efter verksamhetsområde och dela upp när det behövs | Bedöm när verksamhetsmapp behöver underkategorier. |

## 13. Duplicering, återanvändning och generisk kod

| Regel | Nivå | Originalrubrik | Kontroll eller bedömning |
|---|---|---|---|
| DRY-01 | M | Behåll skilda verksamhetsflöden när likheten är strukturell | Strukturlikhet räcker inte för delat flöde. |
| DRY-02 | S | Låt anroparen kombinera självständiga operationer | Hitta styrflaggor. Bedöm om operationerna är självständiga. |
| DRY-03 | S | Återanvänd en gemensam resultatmodell när formen är densamma | Hitta likformiga resultattyper. Bedöm om kontrakten bör delas. |
| DRY-04 | S | Behåll enkel infrastrukturkod där den används | Visa vidarebefordrande basklasser. Bedöm syftet. |
| DRY-05 | M | Placera formatering utifrån vem som bestämmer formatet | Avgör vem som äger formatet. |
| DRY-06 | S | Håll tekniska sidouppgifter isär från API-operationen | Hitta gemensamma SendAsync-hjälpare och klientbasklasser. Bedöm oberoende teknik. |
| DRY-07 | S | Föredra komposition framför implementationsarv | Lista arv och beroenden. Bedöm naturlig specialisering. |
| DRY-08 | M | Ge hjälparklasser ett avgränsat ansvar | Bedöm hjälparklassens sammanhållning. |
| DRY-09 | M | Motivera egna abstraktioner över ramverksklasser | Bedöm konkret testbehov och värde av ramverksabstraktion. |

## 14. Felhantering och validering

| Regel | Nivå | Originalrubrik | Kontroll eller bedömning |
|---|---|---|---|
| FEL-01 | S | Låt undantagstypen styra hanteringen | Hitta grenval via Message, felkod och detaljer även i catch-filter. Skilj teknisk översättning. |
| FEL-02 | S | Skilj på detaljer om felet och texten som användaren ser | Hitta direkt visad Message och val av åtgärd via properties. Bedöm presentation kontra beslut. |
| FEL-03 | S | Hantera undantag centralt om ingen lokal åtgärd behövs | Hitta logga-och-kasta och tappad inner exception. Bedöm lokal åtgärd. |
| FEL-04 | S | Validera vid relevanta gränser och skriv ut kontrollen | Hitta återkommande kontroller och alternativa kastformer. Bedöm behovet. |
| FEL-05 | S | Fånga indatafel tidigt och avbryt vid första verksamhetshindret | Kartlägg kontroller och avbrott. Testa hindersordning och ändrat tillstånd. |
| FEL-06 | P | Håll verksamhetshinder och saknade resurser i separata hierarkier | Verifiera deklarerade undantagshierarkier, abstrakt bas och egna properties. |
| FEL-07 | S | Översätt tekniska fel vid en entydig gräns | Hitta breda catch-filter och InnerException i beslutslogik. Verifiera exakt teknisk orsak. |
| FEL-08 | S | Placera användarvänliga feltexter efter användning | Lokalisera strängar och ägande lager. Bedöm användning och språkkrav. |

## 15. Nullhantering och kompilatorvarningar

| Regel | Nivå | Originalrubrik | Kontroll eller bedömning |
|---|---|---|---|
| NULL-01 | S | Använd ?. och ?? för valfria värden | Föreslå nulloperatorer vid samma reservvärde. Bedöm särskilda åtgärder. |
| NULL-02 | S | Undvik null-forgiving-operatorn i vanlig applikationskod | Lokalisera null-forgiving och valfria projektioner. Granska ramverksgarantier. |
| NULL-03 | S | Representera en tom samling med en tom samling | Kontrollera nullable samlingar och kända nullreturer. Testa genvägar och dynamiska källor. |
| NULL-04 | P | Behandla nullable-varningar som fel i nya projekt | Läs utvärderade nullable- och varningsinställningar för nya projekt. Jämför varningar med baslinje i befintliga. |

## 16. Asynkron kod, parallellisering och avbrott

| Regel | Nivå | Originalrubrik | Kontroll eller bedömning |
|---|---|---|---|
| ASYNC-01 | A | Skriv ut async och await | Hitta rena Task-vidarebefordringar utan async/await i tillämpliga konkreta metoder. Ingen mekanisk omskrivning. |
| ASYNC-02 | S | Gör cancellationToken obligatorisk internt | Kontrollera tokenplacering, default och vidarebefordran med rollkarta. Bedöm verklig avbrottsgräns. |
| ASYNC-03 | S | Börja sekventiellt och välj parallellisering vid konstaterat behov | Visa parallella anrop och loopar. Kontrollera behov och integrationens gränser. |
| ASYNC-04 | S | Kontrollera avbrott där arbetet annars fortsätter | Hitta långa loopar utan observerad tokenkontroll. Bedöm lämpliga punkter. |
| ASYNC-05 | M | Bestäm när anroparens avbrott ska sluta gälla | Verksamhetskravet avgör fortsatt token, frikoppling eller beständig leverans. |

## 17. Entity Framework Core och databasåtkomst

| Regel | Nivå | Originalrubrik | Kontroll eller bedömning |
|---|---|---|---|
| EF-01 | S | Anpassa kontextens livslängd till användningsfallet | Spåra skapande och frigörande av kontext. Bedöm arbetsenhetens livstid. |
| EF-02 | S | Markera läsfrågor med AsNoTracking | Identifiera läskedjor utan AsNoTracking. Skilj från uppdatering och beakta konfiguration. |
| EF-03 | S | Mappa fullständiga modeller med en separat statisk klass | Identifiera mappning före materialisering eller utanför persistens. Bedöm full modell. |
| EF-04 | S | Projektera direkt när läsmodellen behöver ett urval av fälten | Hitta läckande IQueryable och bred hämtning. Bedöm önskat innehåll. |
| EF-05 | S | Bygg dynamiska sökfrågor stegvis | Hitta sammansatta dynamiska filter. Bedöm om privat metod behövs. |
| EF-06 | S | Låt frågans innebörd avgöra hur en träff väljs | Hitta First utan synlig sortering. Entydighet och dubblettkrav kräver kontext. |
| EF-07 | S | Uppdatera med en komplett mappad entitet | Identifiera omläsning, Update och mappning. Kontrollera spårning och komplett uppdatering i test. |
| EF-08 | S | Gör uppdateringens omfattning tydlig i kontraktet | Kontrollera typgräns mellan bas och detaljer. Testa tillägg, borttagning och tomt urval. |
| EF-09 | S | Kombinera attribut och Fluent API | Jämför konfigurationsklasser med registrering och attribut. Bedöm komplexitet. |
| EF-10 | S | Använd direkt SQL vid konstaterade prestandaproblem | Lokalisera direkt SQL och lager. Prestandavinsten kräver mätning. |

## 18. Arkitektur, lager och projektstruktur

| Regel | Nivå | Originalrubrik | Kontroll eller bedömning |
|---|---|---|---|
| ARK-01 | S | Börja med lager och inför projektgränser när de fyller ett syfte | Jämför projektgraf och namn med konfiguration. Bedöm behov av nya gränser. |
| ARK-02 | P | Låt presentationen gå genom applikationstjänsterna | Kontrollera förbjuden åtkomst från presentation även transitivt. Skilj uppstart från komponenter. |
| ARK-03 | S | Upprätthåll gränser med projektberoenden och åtkomstmodifierare | Kontrollera synlighet och referenser. Bedöm exponering och avsikt. |
| ARK-04 | S | Håll anrop mellan applikationstjänster få och riktade | Upptäck kända cykler och kedjor. Bedöm ägarskap. |
| ARK-05 | M | Placera gemensamma typer hos den som äger begreppet | Begreppsägare och återbruksbehov kräver verksamhetskunskap. |

## 19. Designmönster

| Regel | Nivå | Originalrubrik | Kontroll eller bedömning |
|---|---|---|---|
| MÖN-01 | M | Börja enkelt och överväg mönster när de löser ett problem | Väg strukturkostnad mot faktisk nytta. |
| MÖN-02 | M | Samla läsning och skrivning tills de behöver skiljas åt | Bedöm behov av separata läs- och skrivflöden. |
| MÖN-03 | S | Anropa tjänster direkt | Hitta mediatoranrop och indirekta tjänsteanrop. Bedöm motivering. |
| MÖN-04 | M | Välj strategi efter variationens komplexitet | Välj strategi efter variation och beroenden. |
| MÖN-05 | M | Låt leveranskraven styra hur efterföljande arbete utförs | Bedöm leveransgarantier. Inget generellt val av förmedlare. |
| MÖN-06 | M | Skapa objekt direkt tills skapandet har ett eget ansvar | Bedöm självständigt ansvar vid skapande. |

## 20. API-design och kontrakt

| Regel | Nivå | Originalrubrik | Kontroll eller bedömning |
|---|---|---|---|
| API-01 | S | Använd tunna controllers | Kontrollera ApiController och direkta beroenden. Bedöm verksamhetslogik. |
| API-02 | M | Utgå från resurser och motivera särskilda operationer | Resursval och särskild operation är kontraktsbeslut. |
| API-03 | P | Ge indata och svar separata kontrakt | Jämför request- och response-symboler för kända operationer. Kräv skilda typer. |
| API-04 | S | Gruppera kontrakt efter verksamhetsområde | Jämför mappar med områdeskarta. Bedöm navigerbarhet. |
| API-05 | S | Returnera resultatet direkt | Identifiera svarshöljen. Bedöm metadata. |
| API-06 | S | Översätt ProblemDetails till specifika undantag i klienten | Hitta typjämförelser, feltexttolkning och beroenden. Testa olika problemtyper med samma status. |
| API-07 | S | Skriv typade klienter med HttpClient | Kontrollera injicerad HttpClient och kända klientmönster. Bedöm tydlighet. |
| API-08 | M | Anpassa distributionen till konsumentens behov | Paketform beror på konsumenternas behov. |
| API-09 | S | Börja med explicit felhantering per operation | Granska EnsureSuccessStatusCode före felläsning. Testa Get och Find. |
| API-10 | S | Bevara information om okända problemtyper | Identifiera okänd gren och diagnostik. Verifiera status och problemtyp i test. |
| API-11 | S | Håll API-klienten fristående och låt anroparen mappa i båda riktningarna | Kontrollera kontrakt, referenser och typgränser. Bedöm båda mappningarna. |

## 21. Blazor och Razor-komponenter

| Regel | Nivå | Originalrubrik | Kontroll eller bedömning |
|---|---|---|---|
| BLZ-01 | S | Anpassa filindelningen efter komponentens storlek | Koppla komponent och code-behind. Bedöm storlek, livslängd och jämförbara komponenter. |
| BLZ-02 | M | Dela upp när en del får ett tydligt ansvar | Bedöm komponentansvar och överblick. |
| BLZ-03 | S | Låt komponentens ansvar styra vem som hämtar data | Visa upprepade dataanrop i barn och förälder. Bedöm självständighet. |
| BLZ-04 | M | Välj parametrar utifrån informationsbehovet | Bedöm komponentens informationsbehov. |
| BLZ-05 | S | Skilj på att välja och att genomföra | Kartlägg callbacks och tjänsteanrop. Kontrollera samordnad visning i test. |
| BLZ-06 | P | Ange komponentens roll med ett engelskt suffix | Matcha klassnamn mot registrerad komponentroll och tillåtna suffix. |
| BLZ-07 | S | Börja med en passiv ViewModel | Identifiera skrivningar till delat tillstånd och dubbla ägare. Bedöm modellansvar. |
| BLZ-08 | S | Låt komponentlokalt tillstånd följa komponentens livstid | Spåra Scoped och Transient samt frigörande. Kontrollera instansisolering. |
| BLZ-09 | S | Härled enkla laddningstillstånd | Hitta parallella flaggor och enum. Testa visningsordning. |
| BLZ-10 | S | Ladda om när relevanta indata ändras | Visa parameterberoende laddningar i livscykeln. Bedöm omladdning och återställning. |
| BLZ-11 | S | Skydda vyn mot inaktuella svar | Hitta tillståndsskrivning efter await. Testa sena svar, fel och samma ID igen. |

## 22. Formulär, validering och sparning i Blazor

| Regel | Nivå | Originalrubrik | Kontroll eller bedömning |
|---|---|---|---|
| FORM-01 | S | Ge formuläret en egen muterbar modell | Koppla EditForm till modelltyper med Razor-stöd. Testa att original lämnas orört. |
| FORM-02 | S | Mappa vid redigeringens början och vid sparning | Visa återinitiering och mappning. Testa omrendering. |
| FORM-03 | S | Välj bindning efter vad en ändring ska göra | Inspektera bindningsattribut med Razor-stöd. Bedöm för- och efterarbete. |
| FORM-04 | S | Följ projektets valideringsmönster | Identifiera valideringsbibliotek. Kontrollera samband och servervalidering med test. |
| FORM-05 | M | Visa felet där användaren kan rätta det | Placering och användbarhet kräver granskning av vyn. |
| FORM-06 | M | Anpassa valideringen till användarens arbete | Testa fältbyte, fältberoenden och sparförsök. |
| FORM-07 | S | Låt användaren försöka spara och visa vad som behöver rättas | Inspektera disabled-villkor. Testa ogiltiga värden och behörigheter. |
| FORM-08 | S | Upptäck osparade ändringar med EditContext | Hitta IsModified och värdejämförelser. Testa återställda och nästlade värden. |
| FORM-09 | M | Skydda osparat arbete även vid navigering | Testa avbryt, navigering, återgång och förkastande. |
| FORM-10 | S | Skydda sparningen mot upprepade anrop | Hitta skydd före await och återställning i finally. Testa dubbletter även på server. |
| FORM-11 | M | Skilj på att spara och att uppdatera vyn | Testa avvisad, bekräftad och oklar skrivning samt omläsningsfel med nyare ändringar. |
| FORM-12 | M | Välj dialog efter innehållet | Innehållet avgör dialogval. |
| FORM-13 | M | Anpassa återkopplingen till vad användaren behöver se | Återkopplingens synlighet och varaktighet kräver UX-bedömning. |

## 23. Razor-markup, CSS och återanvändbara komponenter

| Regel | Nivå | Originalrubrik | Kontroll eller bedömning |
|---|---|---|---|
| UI-01 | S | Formatera parametrar konsekvent | Razor-parser för indrag och avslut. Bedöm när flerradigt krävs. |
| UI-02 | M | Kombinera semantisk HTML med projektets komponentbibliotek | Semantik, biblioteksval och tillgänglighet kräver granskning. |
| UI-03 | M | Placera CSS där den hör hemma | CSS-placering och behov kräver annat underlag. |
| UI-04 | M | Behåll tabellens innehåll synligt i vyn | Bedöm tabellens ansvar, upprepning och läsbarhet. |
| UI-05 | S | Samla återkommande ansvar för formulärfält | Razor- och DOM-kontroller av kopplingar. Bedöm fältordning och specialfall. |
| UI-06 | S | Hantera variation med komposition och specialisering | Visa antal booleska parametrar. Bedöm variation innan utökning. |

## 24. Teststrategi och ambitionsnivå

| Regel | Nivå | Originalrubrik | Kontroll eller bedömning |
|---|---|---|---|
| TEST-01 | M | Utgå från verksamhetsbeteenden och komplettera efter risk | Risk, tidigare fel och verksamhetskrav avgör scenarier. |
| TEST-02 | M | Låt enkla vidarebefordrande metoder täckas av sitt sammanhang | Bedöm om vidarebefordran redan täcks. |
| TEST-03 | M | Isolera det som stör scenariot | Testgräns och val av dubbel kräver scenarioförståelse. |
| TEST-04 | S | Verifiera det observerbara resultatet | Hitta strikta anropsverifieringar. Avgör vad kravet omfattar. |
| TEST-05 | S | Testa privata metoder genom det publika beteendet | Hitta reflection och ändrad synlighet. Bedöm testmotivet. |
| TEST-06 | M | Använd kodtäckning för att hitta förbisedda scenarier | Täckningsdata från testverktyg, bedöm upptäcktsförmåga. |
| TEST-07 | M | Ta ansvar för tester när du ändrar kod | Jämför ändrat beteende, tester och faktiskt körda kontroller. |

## 25. Teststruktur, namngivning och läsbarhet

| Regel | Nivå | Originalrubrik | Kontroll eller bedömning |
|---|---|---|---|
| TEST-08 | P | Välj xUnit för nya projekt | Kontrollera val av testramverk mot projekttyp och baslinje. |
| TEST-09 | P | Följ projektets val av assertions | Matcha assertions och paket mot projektets befintliga val. |
| TEST-10 | P | Namnge testet efter metod, scenario och förväntat resultat | Matcha namnmönster och Async mot känd målmetod och namnkonvention. |
| TEST-11 | S | Separera förberedelse, anrop och kontroll med tomrader | Hitta fasetiketter och uteblivna tomrader där faser kan särskiljas. |
| TEST-12 | S | Namnge objektet som testas efter dess roll | Hitta sut. Bedöm om rollnamn behövs. |
| TEST-13 | S | Börja med en testklass per produktionsklass | Hitta partial-testklasser och fördelning. Bedöm uppdelning. |
| TEST-14 | S | Gör testets förutsättningar synliga | Hitta delad uppsättning och basklasser. Bedöm oberoende. |
| TEST-15 | M | Verifiera ett sammanhängande beteende per test | Bedöm sammanhängande utfall och lämplig likhet. |

## 26. Testdubblar, testdata och parametriserade tester

| Regel | Nivå | Originalrubrik | Kontroll eller bedömning |
|---|---|---|---|
| TEST-16 | M | Välj testdubbel efter vilket beteende som behöver simuleras | Bedöm simulering och sammanhängande tillstånd. |
| TEST-17 | S | Verifiera viktiga anrop och välj strikthet efter risk | Hitta implicita standardsvar och strikt konfiguration. Bedöm risk. |
| TEST-18 | M | Visa vad som gör testdatan relevant | Kontrollera datakonsistens mot scenario. |
| TEST-19 | S | Använd förutsägbara värden | Hitta slump och klockberoende. Bedöm reproducerbarhet och avsikt. |
| TEST-20 | S | Parametrisera variationer av samma regel | Jämför likartade Fact och många boolvärden. Bedöm om samma regel testas. |
| TEST-21 | S | Fastställ tid i applikationstjänsten och skicka den till regeln | Hitta systemklocka och tidsomvandling. Kalendergränser kräver test. |
| TEST-22 | S | Kontrollera undantagets betydelse och uteblivna sidoeffekter | Hitta breda undantagskontroller och textjämförelser. Bedöm kontrakt och uteblivna effekter. |

## 27. Integrationstester och databastester

| Regel | Nivå | Originalrubrik | Kontroll eller bedömning |
|---|---|---|---|
| TEST-23 | S | Testa persistens med projektets databasmotor | Jämför känd provider och testkonfiguration. Verifiera faktiskt mål separat. |
| TEST-24 | S | Skapa och uppgradera schemat på projektets vanliga sätt | Hitta EnsureCreated. Bedöm distributionsmekanism och testa uppgradering. |
| TEST-25 | S | Isolera testdata utan rollback | Flagga rollback i teststädning. Skilj från test av transaktioner och verifiera isolering. |
| TEST-26 | M | Skapa förutsättningarna oberoende av det som testas | Testets syfte avgör hur data skapas. |
| TEST-27 | S | Välj verifiering utifrån frågan testet ska besvara | Hitta spårad återläsning. Bedöm vilken representation testet gäller. |
| TEST-28 | M | Välj minsta testomfattning som prövar beteendet | Välj lägsta tillräckliga testnivå. |
| TEST-29 | M | Visa hela förloppet när ordningen mellan skrivningar är viktig | Bedöm ordning och kontroller i scenario med flera skrivningar. |

## 28. API-tester och externa integrationer

| Regel | Nivå | Originalrubrik | Kontroll eller bedömning |
|---|---|---|---|
| TEST-30 | S | Testa egna API:er genom HTTP | Hitta HTTP- respektive direkta controllertester. Bedöm lämplig nivå. |
| TEST-31 | S | Återanvänd applikationens registreringar | Identifiera testgrenar och dubbla registreringar. Bedöm konfiguration. |
| TEST-32 | S | Verifiera det kontrakt som konsumenten ser | Identifiera delade DTO:er i kontraktstester. Kontrollera JSON mot krav. |
| TEST-33 | M | Ersätt det externa beroendet på rätt nivå | Testnivå och simuleringsbehov avgör. |
| TEST-34 | S | Håll testets JSON oberoende av klientens DTO | Upptäck svar byggda från klient-DTO. Bedöm om representation är testmålet. |
| TEST-35 | M | Välj felscenarier efter kontrakt och risk | Fastställ risk och pröva relevanta felsvar. |
| TEST-36 | M | Avgränsa ansvaret för verkliga externa system | Teamansvar, utanför kodanalysen. |

## 29. Blazor-tester och verifiering av gränssnitt

| Regel | Nivå | Originalrubrik | Kontroll eller bedömning |
|---|---|---|---|
| TEST-37 | M | Testa på den nivå där felet går att upptäcka | Bedöm lämplig UI-testnivå. |
| TEST-38 | S | Kontrollera det användaren ser och kan göra | Hitta markup- och intern tillståndskoppling. Bedöm användarens utfall. |
| TEST-39 | S | Hitta element genom roll, namn och etikett | Hitta positions- och CSS-selektorer. Bedöm semantiska alternativ. |
| TEST-40 | M | Håll användarflödet synligt i testet | Bedöm om handlingar och kontroller är lätta att följa. |
| TEST-41 | M | Skapa förutsättningarna separat från användarens handling | Bedöm vad som tillhör testets flöde. |
| TEST-42 | M | Underhåll befintliga webbläsartester och komplettera efter risk | Risk och tidigare fel styr svitens innehåll. |
| TEST-43 | M | Kontrollera ändringen i det körande gränssnittet | Kräver verifiering i körande gränssnitt. |

## 30. Regressionstester, verifiering och kodagentens handlingsutrymme

| Regel | Nivå | Originalrubrik | Kontroll eller bedömning |
|---|---|---|---|
| TEST-44 | M | Reproducera buggen före rättningen när det är praktiskt möjligt | Jämför körningar och orsak före respektive efter rättning. |
| TEST-45 | M | Välj arbetsordning fritt vid nyutveckling | Ingen föreskriven arbetsordning vid nyutveckling. |
| TEST-46 | M | Fastställ utgångsläget vid befintliga testfel | Kontrollera testidentiteter och historiska resultat. |
| TEST-47 | M | Bevara testets avsedda garantier när ett krav ändras | Jämför krav och skyddade beteenden. |
| TEST-48 | M | Utred varierande testresultat | Utred varierande körningar, orsak och reproducerbarhet. |
| TEST-49 | M | Utöka testkörningen stegvis efter risk | Planera och kör tester efter faktisk ändringsrisk. |
| TEST-50 | M | Redovisa verifieringen i proportion till uppgiften | Granska rapport mot kördata och kvarstående risker. |
| TEST-51 | M | Arbeta självständigt lokalt och inhämta godkännande för gemensamma miljöer | Kräver uttryckligt mandat och kontroll av faktisk miljö före skrivning. |

## 31. Kommentarer och dokumentation i koden

| Regel | Nivå | Originalrubrik | Kontroll eller bedömning |
|---|---|---|---|
| DOK-01 | M | Förklara varför ett beslut har fattats | Bedöm kommentarens informationsvärde. |
| DOK-02 | S | Gruppera ett sammanhängande flöde med tomrader | Hitta fasrubriker. Bedöm flödet. |
| DOK-03 | M | Dokumentera vad anroparen behöver veta | Bedöm anroparens informationsbehov. |
| DOK-04 | S | Placera kontraktets dokumentation på interfacet | Jämför XML på interface och implementation, beakta lokal konvention. |
| DOK-05 | S | Dokumentera undantag som styr anroparens hantering | Jämför synliga kast mot exception-taggar. Bedöm vilka som ingår i kontraktet. |
| DOK-06 | S | Använd TODO för en känd teknisk begränsning | Hitta TODO. Bedöm skäl, borttagning och tillgänglig referens. |
| DOK-07 | A | Undvik regioner helt | Identifiera regiondirektiv även i testkod. |
| DOK-08 | M | Följ kodbasens dokumentationsspråk | Bedöm språk och etablerad terminologi. |

## 32. Kodformatering

| Regel | Nivå | Originalrubrik | Kontroll eller bedömning |
|---|---|---|---|
| FMT-01 | A | Placera klammerparenteser enligt Allman med undantag för JavaScript | Kontrollera blockklamrars placering i C#. JavaScript kräver separat verktyg. |
| FMT-02 | P | Använd fyra mellanslag som standard | Kontrollera indrag mot lokal konvention eller fyra mellanslag i C#. Övriga språk separat. |
| FMT-03 | S | Använd 120 tecken som riktvärde | Mät radlängd, visa över 120 som signal, tillåt motiverade avvikelser. |
| FMT-04 | S | Bryt metodsignaturer efter längd och komplexitet | Kontrollera redan brutna signaturers radform. Bedöm när brytning behövs. |
| FMT-05 | S | Låt argumentens komplexitet styra metodanrop | Visa flerradiga anrop och komplexa argument. Bedöm läsbarhet. |
| FMT-06, FMT-07 | S | Formatera objekt och samlingar utan avslutande kommatecken | Kontrollera en tilldelning per rad vid flera properties och slutkomma. Bedöm kort enskild initiering. |
| FMT-08, FMT-09 | A | Avgränsa kontrollstrukturer och return med en tomrad | Kontrollera tomrader runt kontrollstrukturer och före return med hänsyn till block och sammanhållna grenar. |
| FMT-10 | S | Håll enkla klasser kompakta | Kontrollera attributens placering och enkla medlemmar. Bedöm gruppering. |

## 33. Klassstruktur, namnrymder och filer

| Regel | Nivå | Originalrubrik | Kontroll eller bedömning |
|---|---|---|---|
| STR-01 | A | Gruppera klassens medlemmar efter typ | Kontrollera angiven medlemsordning för de listade kategorierna. Hoppa över okategoriserade medlemmar. |
| STR-02 | S | Samla de publika metoderna före hjälpmetoderna | Publika före privata kan kontrolleras. Första användningsordning är frivillig. |
| STR-03 | A | Använd filomfattande namnrymder | Kontrollera filomfattande namnrymd och antal där namnrymd är aktuell. |
| STR-04, STR-05 | A | Placera using-direktiv före namnrymden med System först | Kontrollera using-placering, sortering, gruppering och tomrad före namespace. |
| STR-06 | S | Använd implicit usings och välj egna global usings sparsamt | Läs implicit usings och mät användning av globala importer. Bedöm motivering. |
| STR-07 | S | Utgå från en typ per fil | Hitta flera typer per fil. Beakta små sammanhörande modeller och DTO:er. |
| STR-08 | P | Låt filen heta som typen | Jämför fil- och typnamn med undantag för kända filroller och tillåten samlokalisering. |
| STR-09 | S | Ordna properties efter betydelse | Kontrollera identifierare först och beräknade sist. Bedöm verksamhetsordning. |
| STR-10 | P | Låt namnrymden följa mappstrukturen som utgångspunkt | Jämför rotnamnrymd och mappar med konfigurerade undantag för sorteringsmappar. |

## 34. Typkontroller, returvärden och hjälpmetoder i C#

| Regel | Nivå | Originalrubrik | Kontroll eller bedömning |
|---|---|---|---|
| CS-01 | S | Kombinera typkontroll och tilldelning | Hitta separata typkontroller och cast. Bedöm kontrollflöde. |
| CS-02 | S | Ge naturliga och återkommande resultat en egen typ | Hitta publika tuples och upprepade resultat. Bedöm naturligt begrepp. |
| CS-03 | S | Begränsa out till etablerade Try-mönster | Hitta out utanför Try-mönster. Bedöm tekniska normalfall. |
| CS-04 | S | Använd extension methods restriktivt | Lista extension methods och ägarskap. Bedöm teknisk motivering. |
| CS-05 | S | Begränsa anonyma typer till enkla lokala behov | Visa anonyma projektioner över flera steg. Tillåt lokala grupperingsnycklar och SQL-parametrar. |
| CS-06 | A | Undvik lokala funktioner helt | Hitta alla lokala funktioner, även static. |
| CS-07 | S | Nästla bara små privata datastrukturer | Hitta nästlade typer med beteende eller otillåten synlighet. Bedöm storlek separat. |
| CS-08 | A | Håll interface fria från implementationer | Hitta kroppar i interface, även expression bodies och accessorer. Tillåt defaultvärde utan kropp. |
| CS-09 | S | Namnge argument vars betydelse är svår att utläsa | Hitta onamngivna booleska literaler och återkommande kombinationer. Bedöm betydelse. |

## 35. Arbetssätt i befintliga kodbaser

| Regel | Nivå | Originalrubrik | Kontroll eller bedömning |
|---|---|---|---|
| ARB-01 | M | Skilj projektets regler från enskilda kodexempel | Fastställ projektkrav och etablerad stil. |
| ARB-02 | M | Anpassa arkitekturvalet till förändringens omfattning | Bedöm ändringens omfattning och konkurrerande mönster. |
| ARB-03 | M | Granska hela den berörda metoden | Granska helheten i berörd metod. |
| ARB-04 | M | Hantera upptäckta fel efter deras koppling till uppgiften | Avgör samband, allvar och omfattning. |
| ARB-05 | M | Anpassa refaktoreringen till risken | Bedöm risk och skilj refaktorering från ändrat beteende. |
| ARB-06 | M | Skilj önskat resultat från ett uttryckligt val av implementation | Tolka användarens val och mål. |
| ARB-07 | M | Välj tidpunkt för avstämning efter uppgiftens omfattning | Stäm av enligt uppdrag och konsekvens. |

## 36. Beroenden, kompatibilitet och tekniska beslut

| Regel | Nivå | Originalrubrik | Kontroll eller bedömning |
|---|---|---|---|
| ARB-08 | M | Var restriktiv med nya NuGet-paket | Paketnytta, licens och mandat kräver särskild bedömning. |
| ARB-09 | M | Uppgradera bara paket som uppgiften kräver | Paketdiff kan listas externt. Bedöm nödvändighet. |
| ARB-10 | M | Bedöm kostnaden där arbetet utförs | Mät verklig prestanda och kontrollera beteende. |
| ARB-11 | M | Uppdatera interna kontrakt och deras konsumenter tillsammans | Fastställ samtliga konsumenter och gemensam leverans. |
| ARB-12 | M | Välj övergång för externa kontrakt efter konsumenternas förutsättningar | Verifiera externa konsumenter och driftsättning. |
| ARB-13 | M | Uppmärksamma alltid användaren på schemaändringar | Kräver dialog, datakontroll och migrationsprov. |
| ARB-14 | M | Utgå från dagens behov | Bedöm nuvarande och beslutade behov. |
| ARB-15 | M | Genomför nödvändiga följdändringar och håll fristående förslag separata | Avgör nödvändiga följdändringar. |

## 37. Git, genomförande och samarbete

| Regel | Nivå | Originalrubrik | Kontroll eller bedömning |
|---|---|---|---|
| ARB-16 | M | Gör commits på uttrycklig begäran | Kontrollera explicit beställning och commitinnehåll. |
| ARB-17 | M | Bevara pågående arbete | Kontrollera Git-status, avsikt och konflikter. |
| ARB-18 | M | Följ projektets arbetsflöde | Följ mandat för branch, push och publicering. |
| ARB-19 | M | Anpassa planeringen till arbetets storlek | Bedöm behov av plan och omfattning. |
| ARB-20 | M | Genomför hela användningsfallet | Följ användningsfallet till verifierat resultat. |
| ARB-21 | M | Förklara tekniska vägval i proportion till konsekvensen | Granska motivering och konsekvenser. |
| ARB-22 | M | Behandla frågor som en anledning att pröva resonemanget | Ompröva beslut med användaren. |
| ARB-23 | M | Rapportera resultatet och det som återstår | Granska leveransrapport och testutfall. |
| ARB-24 | M | Ändra standarden först efter uttryckligt godkännande | Permanent standardändring kräver uttryckligt godkännande. |

## 38. Tillämpning och gränsfall

Vägledning utan egna ID:n. Använd särskilt de fem gränsfallen som testfall för regelkombinationer. Kontrollera grundmodell kontra relationer, muterbarhet per lager, API-mappning kontra felöversättning, schemaändring kontra miljömandat och projektavsteg kontra permanent standardändring. Se [kapitel 38](https://github.com/East-Garden/ReadableCodeStandard/blob/main/sv/Standard.md#38-tillämpning-och-gränsfall).
