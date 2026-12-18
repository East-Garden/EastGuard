# Personlig kodstandard för C# och .NET

**Version 1.0 · 15 december 2026** · Intervjusvar till och med 20.24

Gör det lätt att följa ett användningsfall uppifrån och ned. Använd typer och synlighetsgränser för att styra vad koden får ändra och var en ändring får sparas.

Det här är en personlig standard för utveckling och kodgranskning. I ett befintligt projekt börjar arbetet med projektets instruktioner och koden som berörs. Vid enskilda funktioner diskuteras betydande vägval under arbetet. Vid breda refaktoreringar genomförs de oberoende ändringarna först och återstående vägval samlas för gemensam genomgång.

**Välj ingång.** Läs [agentinstruktionen](AGENTS.md) inför implementation och använd [kodgranskningschecklistan](Kodgranskningschecklista.md) vid granskning. [EditorConfig-mallen](.editorconfig) är avsedd för nya projekt. Avsnitt 38 beskriver hur filerna används. Ändringar av standarden kräver uttryckligt godkännande enligt ARB-24.

| Jag vill hitta | Avsnitt |
|---|---|
| Kodflöde, domänregler, muterbarhet och persistens | [1–5](#1-kodflöde-och-villkor) |
| Namngivning, uttryck, villkor och LINQ | [6–9](#6-namngivning) |
| Domänmodeller, värdeobjekt, tjänster och återanvändning | [10–13](#10-domänmodeller-och-verksamhetsregler) |
| Undantag, validering, null och asynkron kod | [14–16](#14-felhantering-och-validering) |
| EF Core, projektgränser, designmönster och API:er | [17–20](#17-entity-framework-core-och-databasåtkomst) |
| Blazor, formulär, sparning och komponenter | [21–23](#21-blazor-och-razor-komponenter) |
| Teststrategi, testkod, integrationer och verifiering | [24–30](#24-teststrategi-och-ambitionsnivå) |
| Kommentarer, formatering, filstruktur och C#-konstruktioner | [31–34](#31-kommentarer-och-dokumentation-i-koden) |
| Arbete i befintliga projekt, tekniska vägval, Git och samarbete | [35–37](#35-arbetssätt-i-befintliga-kodbaser) |
| Tillämpning, verktyg och gränsfall | [38](#38-tillämpning-och-gränsfall) |

Regelkoder som `DB-05` och `ARB-07` fungerar som sökord. Intervjufrågorna listas under [Underlag](#underlag). Kodutdragen illustrerar enskilda beslut. Samma typnamn kan förekomma i olika förenklade varianter. Det separata [API-klientexemplet](ApiKlientExempel.cs) kan köras lokalt.

**Avgränsning.** Val av meddelandeförmedlare och utformning av meddelandebaserade integrationer är öppna frågor tills teamet har diskuterat dem. Versionsbundna miljöuppgifter, exempelvis om byggservern och integrationstestarens ansvar, gäller det team som beskrivs i intervjun.

## 1. Kodflöde och villkor

### KF-01 och KF-02 · Namnge det som behöver förklaras

Skriv enkla, självförklarande villkor där de används. Om ett villkor är svårt att tolka, ge de relevanta delarna namn som förklarar deras betydelse. Låt övriga uttryck vara kvar i villkoret.

```csharp
var meetsCancellationDeadline =
    booking.StartsAt - now >= TimeSpan.FromHours(24);

if (booking.Status == BookingStatus.Confirmed &&
    !booking.IsLocked &&
    (meetsCancellationDeadline || booking.HasFlexibleCancellation))
{
    actions.Add(BookingAction.Cancel);
}
```

Här förklarar namnet vad tidsgränsen avser. En separat variabel för exempelvis `!booking.IsLocked` skulle upprepa vad uttrycket redan säger.

### KF-03 och KF-11 · Behåll ett sammanhängande flöde

Undvik privata metoder för enskilda villkor. Ett centralt domänbegrepp kan motivera en egen metod. Bryt ut en hjälpmetod när detaljer skymmer kontrollflödet, när metoden blivit lång och svår att läsa eller när flera metoder har ett tydligt gemensamt behov. Metodens längd i sig avgör inte.

Undvik hjälpfunktioner som tar emot metoder eller andra funktioner som argument. Föredra LINQ:s metodsyntax och dela upp långa kedjor i namngivna steg när det gör flödet lättare att läsa.

### KF-04 till KF-06 · Skilj på samma uttryck och samma beslut

Acceptera att ett enkelt uttryck upprepas när det används för olika beslut som kan utvecklas oberoende av varandra. Om flera anropare ska fatta exakt samma verksamhetsbeslut ska regeln ha en gemensam definition, även när uttrycket är enkelt. Placera en sådan regel på domänobjektet när all information den behöver hör till objektet.

## 2. Beräknade properties på domänmodeller

### KF-07 och KF-08 · Uttryck tillstånd med en property

Föredra en beräknad, skrivskyddad property för en billig, sidoeffektsfri regel som enbart beror på objektets befintliga tillstånd. Använd ett kort uttryck på en rad. Bryt längre villkor efter `=>` och lägg delvillkoren på egna rader.

```csharp
public bool HasOutstandingPayment => PaidAmount < TotalAmount;

public bool CanBeCancelled =>
    Status == BookingStatus.Confirmed &&
    !IsLocked &&
    !HasOutstandingPayment;
```

### KF-09 och KF-10 · Välj mellan metod och delregel

Använd en metod när beräkningen behöver lokala variabler. Om ett delvillkor har en självständig verksamhetsmässig betydelse kan det i stället få en egen property, som `HasOutstandingPayment` ovan. Undvik att skapa properties enbart för att korta ett uttryck.

Använd en metod när beslutet behöver inparametrar. Gör exempelvis ett tidsberoende synligt genom att skicka in tidpunkten. Håll externa anrop och omfattande beräkningar utanför getters.

## 3. Muterbarhet och tilldelningar

### KF-12 · Föredra oföränderliga objekt

Gör så mycket som möjligt immutable. Vid en vanlig uppdatering av en oföränderlig domänmodell, skapa en ny version med `with` och skicka den till repositoryt. Databasentiteter får ha publika setters.

### KF-13 · Gör tilldelningar förutsägbara

En setter ska bara tilldela det avsedda värdet. Den ska inte ändra andra fält eller utlösa andra operationer. Undvik metoder vars enda uppgift är att tilldela ett fält. I repositoryts implementation är en direkt tilldelning lätt att följa.

```csharp
entity.Status = BookingStatus.Confirmed;
entity.ConfirmedAt = confirmedAt;
```

Detta exempel gäller en muterbar databasentitet inne i repositoryt. Applikationskoden ska aldrig få tillgång till den instansen.

## 4. Gränsen mot databasen

### DB-01 · Separera alltid modellerna

Domänmodeller och databasentiteter ska vara separata typer även när de har samma fält. Databasentiteterna representerar lagringen och hör hemma på repositorysidan. Håll dem helt fria från verksamhetslogik och beräknade properties. Det gäller även sammanfogade namn, enkla beräkningar och namngivna statuskontroller.

Följande exempel illustrerar gränsen i ett projekt utan ValueOf. Repositoryt ansvarar för mappningen mellan databasens och domänens typer.

**På repositorysidan**

```csharp
internal sealed class BookingEntity
{
    public int Id { get; set; }
    public BookingStatus Status { get; set; }
    public bool IsLocked { get; set; }
    public decimal PaidAmount { get; set; }
    public decimal TotalAmount { get; set; }
}
```

**På domänsidan**

```csharp
public sealed record BookingId(int Value);

public sealed record Booking
{
    public required BookingId Id { get; init; }
    public required BookingStatus Status { get; init; }
    public required bool IsLocked { get; init; }
    public required decimal PaidAmount { get; init; }
    public required decimal TotalAmount { get; init; }

    public bool HasOutstandingPayment => PaidAmount < TotalAmount;

    public bool CanBeCancelled =>
        Status == BookingStatus.Confirmed &&
        !IsLocked &&
        !HasOutstandingPayment;
}
```

### DB-02 · Kapsla in EF helt bakom repositoryt

Håll EF, spårade entiteter, mappning och persistens på repositorysidan. Utforma kontrakten så att applikationskoden kan utföra sina uppgifter utan kännedom om databastekniken. Ett byte från exempelvis EF till Dapper ska kunna hanteras bakom samma gräns.

### DB-03 · Avgränsa varje arbetsenhet

Samla ansvaret för att spara ändringar. Undvik utspridda sparanrop i applikationskoden. Det ska gå att avgöra vilka ändringar som hör till en arbetsenhet och vilka som kommer att sparas tillsammans.

**Motivering.** När en spårad entitet kan ändras var som helst i applikationen kan en senare sparning få med en oavsiktlig ändring. Låt kodens struktur begränsa vilka ändringar som är möjliga även för den som ännu inte känner till alla konventioner.

### DB-04 · Kombinera vanliga och specifika repositorymetoder

Använd ett repository med metoder för den aktuella domänmodellen. Använd vanliga operationer för hämtning och uppdatering där de passar. Lägg till specifika metoder när det finns ett konkret behov.

I det här exemplet har applikationen redan hämtat bokningen och räknat fram ett nytt totalbelopp.

```csharp
var updatedBooking = booking with
{
    TotalAmount = newTotalAmount
};

await _bookingRepository.UpdateBookingAsync(updatedBooking, cancellationToken);
```

### DB-05 · Låt skrivande repositorymetoder slutföra sin arbetsenhet

Varje skrivande repositorymetod ska som huvudregel utgöra en avgränsad Unit of Work. När anropet har lyckats ska ändringarna vara sparade. Applikationslagret ska inte behöva anropa `SaveChangesAsync` eller känna till den underliggande persistensmekanismen.

Om flera ändringar måste lyckas eller misslyckas tillsammans, samla dem i första hand i en specifik repositorymetod.

```csharp
await _bookingRepository.ConfirmBookingAndCreateInvoiceAsync(
    updatedBooking,
    invoice,
    cancellationToken);
```

I exemplet ansvarar repositoryt för att båda ändringarna sparas i samma transaktion. Två fristående skrivande anrop skulle kunna lämna bokningen bekräftad utan att fakturan skapats.

Inför en generell mekanism för att samordna transaktioner först när återkommande behov motiverar komplexiteten.

### DB-06 · Uppdatera hela modellen som standard

Vid en vanlig uppdatering ska repositoryt ta emot den nya versionen av domänmodellen och skriva samtliga uppdateringsbara fält. I exemplet under DB-04 visar `with` att anroparen har ändrat totalbeloppet. Repositoryt får ändå hela modellen och behöver inte jämföra den med en tidigare kopia för att välja vilka fält som ska skrivas.

Låt metodnamn och parametertyper visa vilka förändringar som sparas. Undvik att ta emot en modell med ändringar som implementationen avsiktligt ignorerar. Håll underordnade objekt med egna förändringsoperationer utanför den vanliga uppdateringen enligt DOM-02 och EF-08.

### DB-07 · Låt den senaste sparningen vinna som standard

Inför ingen generell versionskontroll eller redigeringslåsning utan ett konkret behov. Om två personer utgår från samma version av en bokning kan den som sparar sist skriva över den andras ändringar, även när de redigerat olika fält.

**Bakgrund till beslutet.** I den nuvarande arbetsmiljön finns historik för de flesta typer av ändringar. Historiken kan hjälpa till att upptäcka överskrivningar i efterhand, men den förhindrar dem inte.

Om behovet av samtidighetskontroll uppstår, diskutera lösningen då. Ett explicit redigeringslås när någon öppnar objektet är ett tänkbart alternativ. Valet är fortfarande öppet. Skydd mot dubbelklick i FORM-10 och mot föråldrade svar i BLZ-11 löser andra problem.

### DB-08 · Låt Get och Find ange vad som händer om objektet saknas

Välj verb utifrån vad anroparen kan förvänta sig. Implementera varje metod först när det finns ett konkret behov av dess kontrakt.

| Verb | Returtyp i exemplet | Om bokningen saknas |
|---|---|---|
| `Get` | `Task<Booking>` | Repositoryt kastar ett undantag. |
| `Find` | `Task<Booking?>` | Repositoryt returnerar `null`. Anroparen hanterar fallet explicit. |

Samma princip gäller oavsett om uppslaget görs med ett ID eller en annan nyckel. Ett tekniskt fel vid hämtningen ska inte tolkas som en utebliven träff.

### DB-09 · Namnge repositorymetoder så att uppgiften framgår

Föredra beskrivande namn som anger vad metoden arbetar med, exempelvis `SearchBookingsAsync`. Ange söknyckeln uttryckligen även vid ID-uppslag. Använd `ById` respektive `ByReferenceNumber` så att läsaren kan se skillnaden direkt vid anropet. Undvik att enbart skilja dessa uppslag åt med överlagring.

I en svensk domän ger kombinationen av verb, objekt och söknyckel följande namn. Signaturerna visar alternativen och införs efter behov.

```csharp
public interface IÄrendeRepository
{
    Task<Ärende> GetÄrendeByIdAsync(ÄrendeId id, CancellationToken cancellationToken);
    Task<Ärende?> FindÄrendeByIdAsync(ÄrendeId id, CancellationToken cancellationToken);

    Task<Ärende> GetÄrendeByDiarienummerAsync(
        Diarienummer diarienummer,
        CancellationToken cancellationToken);

    Task<Ärende?> FindÄrendeByDiarienummerAsync(
        Diarienummer diarienummer,
        CancellationToken cancellationToken);
}
```

## 5. Metoder och ansvar

### MET-01 · Låt kontrollflödet styra vad som hör ihop

Behåll de steg som läsaren behöver för att förstå vad som sker och vilka beslut som fattas. Flytta en avgränsad detalj som skymmer flödet till en privat metod även om metoden bara anropas en gång.

När en bokningsbekräftelse skickas kan läsaren följa hur ämnesraden skapas, hur meddelandet tas fram och vem som får det. Exakt hur meddelandets rader formateras hör hemma i hjälpmetoden.

```csharp
var subject = $"Bokningsbekräftelse {booking.ReferenceNumber}";
var message = CreateConfirmationMessage(booking, customer.FirstName);

await _emailService.SendAsync(customer.Email, subject, message, cancellationToken);
```

Om klassen blir stor eller hanterar flera slags meddelanden, samla de relaterade formateringsmetoderna i en separat statisk klass, exempelvis `BookingMessageFormatter`.

### MET-02 · Välj argument utifrån vad metoden behöver från varje objekt

Skicka hela objektet när metoden behöver flera värden från det. Om bara ett värde behövs kan det skickas direkt. Båda valen kan förekomma i samma anrop. Formateraren nedan använder tre värden från bokningen och bara förnamnet från kunden.

```csharp
private static string CreateConfirmationMessage(
    Booking booking,
    string firstName)
{
    var message = new StringBuilder();

    message.AppendLine($"Hej {firstName}!");
    message.AppendLine();
    message.AppendLine("Din bokning är nu bekräftad.");
    message.AppendLine($"Bokningsnummer: {booking.ReferenceNumber}");
    message.AppendLine($"Datum: {booking.StartsAt:yyyy-MM-dd}");
    message.AppendLine($"Tid: {booking.StartsAt:HH:mm}");

    if (!string.IsNullOrWhiteSpace(booking.AdditionalInformation))
    {
        message.AppendLine();
        message.AppendLine(booking.AdditionalInformation);
    }

    return message.ToString();
}
```

Valet att skicka ett enskilt värde avgör inte om värdet ska representeras av en primitiv typ eller en egen domäntyp.

### MET-03 · Markera privata metoder som static när det är möjligt

Använd `private static` när metoden inte behöver någon instansmedlem. En privat metod som använder ett injicerat repository via ett instansfält förblir en instansmetod.

### MET-04 · Visa kontrollflödet och namnge mellanresultat

Föredra ett explicit kontrollflöde. När anroparen behöver hantera en utebliven träff från en `Find`-metod, skriv gärna ut kontrollen med `if`. Efter ett lyckat `Get`-anrop kan anroparen använda objektet direkt.

Ge resultatet av ett metodanrop ett beskrivande namn innan det skickas som argument till ett annat metodanrop eller en konstruktor. Varje steg i en verksamhetsoperation ska kunna läsas och förstås separat. Detta gäller även asynkrona metodanrop. En självförklarande property får skickas direkt.

```csharp
var kund = HämtaKund(kundId);
var faktura = SkapaFaktura(kund);

await SkickaFakturaAsync(faktura, cancellationToken);
```

Både `SkapaFaktura(HämtaKund(kundId))` och `SkickaFakturaAsync(await SkapaFakturaAsync(kundId), cancellationToken)` bryter mot regeln. Vanlig metodkedjning på mottagaren är ingen argumentnästling.

**Undantag**

1. En enkel fabrik för ett tekniskt värde får användas direkt när metodnamnet förklarar värdet och eventuell enhet, till exempel `TimeSpan.FromSeconds(10)`, `TimeSpan.FromMinutes(5)` och `DateOnly.FromDateTime(DateTime.Today)`.
2. En verifierad standardkonvertering som `id.ToString()` för ett heltal får användas direkt. Namnet räcker inte. Undantaget omfattar varken egna mappningar, parsning eller verksamhetslogik.
3. En enkel avläsning eller verifiering av ett testresultat får stå direkt i en assertion, till exempel `Assert.Equal(id, Assert.Single(resultat))`, `Assert.Empty(Fake.GetCalls(repository))` och `Assert.NotNull(Assert.IsType<Kund>(resultat))`. Anropa metoden som testas separat, till exempel `var kanRedigera = service.KanRedigera(ärende);` följt av `Assert.True(kanRedigera);`.
4. Tillåt den struktur som ett verifierat ramverk kräver eller bygger sitt deklarativa uttryck på, till exempel `A.CallTo(() => repository.SparaAsync(A<Kund>.That.Matches(kund => kund.Id == id), A<CancellationToken>._))`. Bedöm uttrycket enligt ramverkets regler. Ett lambda- eller uttrycksträd ger inget generellt undantag.

För undantag 1–3 ska det inre anropet sakna identifierbara sidoeffekter och verksamhetslogik. Det får inte innehålla ytterligare metodanrop, `await`, villkorsuttryck eller tilldelningar. Kontrollera typ, överlagring och metodkontrakt. Vid osäkerhet krävs granskning. Varken testkod eller externa bibliotek har ett generellt undantag.

### MET-05 · Gruppera parametrar efter betydelse

Använd positionella argument vid ett fåtal självförklarande värden. Namnge svårtolkade argument enligt CS-09. Samla värden som hör ihop i ett eget objekt. Paginering ska alltid ha ett eget objekt, även när sökningen bara har ett enda filtervillkor.

```csharp
var filter = new BookingSearchFilter
{
    From = from,
    To = to,
    CustomerId = customerId,
    IncludeCancelled = false
};

var pagination = new Pagination
{
    Page = 1,
    PageSize = 50
};

var bookings = await _bookingRepository.SearchBookingsAsync(
    filter,
    pagination,
    cancellationToken);
```

Fyra till fem parametrar är en signal att granska metodens ansvar och vilka värden som hör ihop. Det finns ingen fast maxgräns. Undvik att samla orelaterade värden i en klass enbart för att få färre parametrar.

## 6. Namngivning

### NAM-01 · Följ kodbasens språk

Följ befintliga språkkonventioner i ett etablerat projekt. I ett nytt projekt med svensk verksamhetsterminologi, använd svenska verksamhetsbegrepp och engelska tekniska termer. Behåll å, ä och ö i svenska identifierare, exempelvis `Ärende`, `Handläggare`, `ÄrendeStatus` och `IÄrendeRepository`. De engelska bokningsexemplen ovan illustrerar en kodbas med engelska domännamn.

### NAM-02 · Förtydliga när flera objekt behöver särskiljas

Börja med ett kort, tydligt namn som `booking`. När det finns två versioner av bokningen, kalla den nya `updatedBooking` så att läsaren kan skilja dem åt. Undvik att rutinmässigt lägga till ord som `existing` när namnet redan är entydigt.

### NAM-03 · Använd förkortningar selektivt

Av de förkortningar som diskuterats gäller följande för egna identifierare.

| Godtagna förkortningar | Skriv ut i övriga fall |
|---|---|
| `config`, `args`, `min`, `max`, `temp`, `dto` | `cancellationToken`, `database`, `context`, `repository`, `exception` |

### NAM-04 · Anpassa lambdaparametrar efter uttryckets komplexitet

En kort parameter som motsvarar objektets begynnelsebokstav fungerar i ett enkelt LINQ-uttryck.

```csharp
var confirmedBookings = bookings
    .Where(b => b.Status == BookingStatus.Confirmed)
    .ToList();
```

Använd fullständiga namn när uttrycket blir mer komplext, särskilt när flera objekt förekommer på olika nivåer.

```csharp
var customersWithConfirmedBookings = customers
    .Where(customer => customer.Bookings
        .Any(booking => booking.Status == BookingStatus.Confirmed))
    .ToList();
```

### NAM-05 · Kombinera engelska prefix med svenska verksamhetsbegrepp

Använd engelska prefix som `Is` och `Can` för booleska properties. Behåll den svenska verksamhetstermen efter prefixet.

```csharp
public bool IsAvslutat => Status == ÄrendeStatus.Avslutat;

public bool CanAvslutas =>
    Status == ÄrendeStatus.Pågående &&
    AnsvarigHandläggareId != null;
```

### NAM-06 · Välj verb efter operationens innebörd

Använd engelska verb för tekniska operationer och svenska verb för verksamhetens handlingar. Samma flöde kan därför innehålla båda språken.

| Typ av operation | Exempel |
|---|---|
| Teknisk | `GetÄrendeByIdAsync`, `CreateÄrendeAsync`, `UpdateÄrendeAsync` |
| Verksamhet | `AvslutaÄrendeAsync`, `TilldelaHandläggareAsync`, `SkickaBekräftelseAsync` |

### NAM-07 · Välj konstruktor och fält efter klassens behov

Vid ett fåtal injicerade beroenden går det bra att använda en primär konstruktor och referera direkt till parametrarna. Vid många beroenden, föredra en vanlig konstruktor med explicita privata `readonly`-fält.

Använd `_camelCase` för privata fält. För muterbart internt tillstånd ska det alltid finnas ett explicit fält med understreck, även i en klass med primär konstruktor.

```csharp
private readonly IÄrendeRepository _ärendeRepository;
private int _antalFörsök;
```

### NAM-08 · Skriv förkortningar som ord i sammansatta namn

Använd `Id`, `ÄrendeId`, `ApiUrl` och `PdfUrl`. I lokala variabler används exempelvis `ärendeId` och `pdfUrl`.

### NAM-09 · Använd plural och särskilj samlingen från ett enskilt objekt

Använd plural för samlingar, exempelvis `ärenden` och `handläggare`. När samlingen och ett enskilt objekt förekommer i samma sammanhang, lägg till suffixet `Lista` på samlingen. Det gör skillnaden synlig även när singular och plural har samma form.

```csharp
var handläggarLista = await _handläggareRepository.GetHandläggareAsync(cancellationToken);

foreach (var handläggare in handläggarLista)
{
    await SkickaBekräftelseAsync(handläggare, cancellationToken);
}
```

## 7. Variabler, typer och mellanresultat

### VAR-01 · Använd var för lokala variabler

Använd `var` när kompilatorn kan härleda typen. Det gäller även primitiva värden och resultat från metodanrop. Vid instansiering står typen på höger sida efter `new`.

```csharp
var ärendeId = new ÄrendeId(123);
var ärende = await _ärendeRepository.GetÄrendeByIdAsync(ärendeId, cancellationToken);

var filter = new ÄrendeFilter { HandläggareId = ärende.AnsvarigHandläggareId };
```

### VAR-02 · Låt den deklarerade typen styra syntaxen för samlingar

För en lokal variabel, använd `var` och ange samlingstypen i högerledet.

```csharp
var ärenden = new List<Ärende>();
```

När typen redan är deklarerad, exempelvis på en property, använd ett samlingsuttryck.

```csharp
public IReadOnlyList<Ärende> Ärenden { get; init; } = [];

public IReadOnlyList<ÄrendeStatus> Statusar { get; init; } =
[
    ÄrendeStatus.Pågående,
    ÄrendeStatus.Registrerat
];
```

### VAR-03 · Returnera enkla uttryck direkt

Returnera resultatet direkt när bearbetningen är lätt att överblicka. En enkel filtrering och sortering kan läsas som ett sammanhängande uttryck.

```csharp
return ärenden
    .Where(ä => ä.Status == ÄrendeStatus.Pågående)
    .OrderBy(ä => ä.Inkomstdatum)
    .ToList();
```

Dela upp mer avancerade uttryck i namngivna steg. Här förklarar namnen vilka ärenden som ingår i beräkningen och vilka enheter som väljs ut.

```csharp
var tilldeladePågåendeÄrenden = ärenden
    .Where(ä => ä.Status == ÄrendeStatus.Pågående)
    .Where(ä => ä.AnsvarigHandläggareId != null);

var ärendenPerEnhet = tilldeladePågåendeÄrenden.GroupBy(ä => ä.EnhetId);

var enheterÖverGränsen = ärendenPerEnhet.Where(grupp => grupp.Count() > MaxAntalÄrenden);

return enheterÖverGränsen
    .Select(grupp => grupp.Key)
    .ToList();
```

### VAR-04 · Placera konstanter efter sammanhang

Bedöm först vad värdet representerar. När en konstant är motiverad, föredra en privat konstant på klassnivå.

```csharp
private const int MaxAntalÄrenden = 100;
```

Om flera närliggande konstanter bildar en tydlig grupp kan de samlas i en separat statisk klass, exempelvis `ÄrendeKonstanter`. Talet 100 är ett exempel.

### VAR-05 · Behåll självförklarande jämförelser i villkoret

En jämförelse kan vara lätt att förstå även när den uttrycker ett verksamhetsbegrepp. Skriv exempelvis följande direkt i flödet när kontrollen bara behövs här.

```csharp
if (ärende.AnsvarigHandläggareId == handläggare.Id)
{
    // Åtgärd för den ansvariga handläggaren.
}
```

## 8. Villkor och kontrollflöde

### FL-01 · Avsluta tidigt när en förutsättning saknas

Slå ihop enkla villkor som leder till samma tidiga retur. Använd separata kontroller när villkoren blir svåra att överblicka eller behöver hanteras på olika sätt.

```csharp
if (ärende.IsAvslutat || ärende.AnsvarigHandläggareId == null)
{
    return;
}

var handläggare = await _handläggareRepository
    .GetHandläggareByIdAsync(ärende.AnsvarigHandläggareId, cancellationToken);

await _meddelandeService.SkickaPåminnelseAsync(handläggare, ärende, cancellationToken);
```

### FL-02 · Använd alltid klammerparenteser

Använd klammerparenteser även när ett villkor eller en loop bara innehåller en sats. Det gäller även korta `return`, `throw`, `break` och `continue`.

### FL-03 · Använd villkorsoperatorn för enkla val

Använd `?:` för enkla uttryck, särskilt vid val mellan värdetyper. Skriv korta uttryck på en rad. Bryt längre uttryck så att alternativen står på varsin rad.

```csharp
var antalDagar = isBrådskande ? 1 : 5;

var sistaSvarsdag = isBrådskande
    ? ordinarieSvarsdag.AddDays(-1)
    : ordinarieSvarsdag;
```

När valet är mer komplext, använd `if` med tidig retur och fortsätt utan `else` efter returen. Undvik nästlade villkorsoperatorer. Om flera villkor tillsammans bestämmer ett värde kan en privat metod med tidiga returer göra prioriteringen tydlig.

```csharp
private static string GetStatusText(Ärende ärende)
{
    if (ärende.IsAvslutat)
    {
        return "Avslutat";
    }

    if (ärende.IsTilldelat)
    {
        return "Under handläggning";
    }

    return "Ej tilldelat";
}
```

### FL-04 · Föredra switch-uttryck när en nyckel avgör värdet

När samma värde jämförs med flera alternativ och varje alternativ ger ett resultat, använd ett `switch`-uttryck.

```csharp
return ärende.Status switch
{
    ÄrendeStatus.Registrerat => "Registrerat",
    ÄrendeStatus.Pågående => "Pågående",
    ÄrendeStatus.Avslutat => "Avslutat",
    _ => throw new ArgumentOutOfRangeException(nameof(ärende.Status))
};
```

### FL-05 · Välj jämförelsesyntax efter vad som kontrolleras

| Situation | Föredragen form |
|---|---|
| Samma värde har flera tillåtna alternativ | `status is ÄrendeStatus.Registrerat or ÄrendeStatus.Pågående` |
| Ett värde ligger inom ett intervall | `antal >= 1 && antal <= 100` |
| Flera properties ska kontrolleras | Skriv ut villkoren med vanliga booleska operatorer. |
| Ett objekt måste finnas | `ärende != null` |

Vid flera kontroller på ett objekt som kan saknas, börja med nullkontrollen.

```csharp
if (ärende != null &&
    !ärende.IsAvslutat &&
    ärende.AnsvarigHandläggareId != null)
{
    await SkickaPåminnelseAsync(ärende.Id, cancellationToken);
}
```

## 9. LINQ, iterationer och samlingar

Exemplen utgår från samlingar i minnet. Använd LINQ:s metodsyntax.

### LINQ-01 · Gruppera villkor efter betydelse

Ge oberoende filter egna `Where`-anrop. Håll ihop villkor som beskriver samma begränsning, exempelvis den nedre och övre gränsen för ett datumintervall.

```csharp
var ärenden = samtligaÄrenden
    .Where(ä => !ä.IsAvslutat)
    .Where(ä => ä.EnhetId == enhetId)
    .Where(ä => ä.Inkomstdatum >= startdatum &&
                ä.Inkomstdatum <= slutdatum)
    .ToList();
```

### LINQ-02 · Dela kedjan när uppgiften ändras

Ge först urvalet av ärenden ett namn. Projektion, borttagning av dubbletter och sortering av handläggare kan sedan ligga i samma kedja. När mellanresultatet bara används för nästa steg räcker det här att materialisera slutresultatet.

```csharp
var pågåendeÄrenden = ärenden.Where(ä => !ä.IsAvslutat);

var handläggare = pågåendeÄrenden
    .Select(ä => ä.AnsvarigHandläggare)
    .OfType<Handläggare>()
    .DistinctBy(h => h.Id)
    .OrderBy(h => h.Efternamn)
    .ThenBy(h => h.Förnamn)
    .ToList();
```

### LINQ-03 · Välj mellan foreach och en separat metod

När en omvandling kräver flera satser, välj mellan en tydlig `foreach` och en kort `Select` som anropar en privat metod. Låt komplexiteten i resten av den anropande metoden styra. Om beräkningen skymmer huvudflödet, ge den en egen metod. Undvik långa lambdauttryck med flera satser i `Select`.

```csharp
var sammanfattningar = ärenden
    .Select(ä => CreateÄrendesammanfattning(ä, idag))
    .ToList();
```

### LINQ-04 · Filtrera enkla villkor före loopen och gör uppslag i loopen

Filtrera på direkt tillgängliga värden i ett namngivet steg före `foreach`. När ett filter kräver ett metodanrop eller uppslag av ett annat objekt, gör det steget i loopen och använd `continue` om objektet ska hoppas över.

```csharp
var ärendenFörPåminnelse = ärenden
    .Where(ä => !ä.IsAvslutat)
    .Where(ä => ä.AnsvarigHandläggareId != null);

foreach (var ärende in ärendenFörPåminnelse)
{
    if (!enheterPerId.TryGetValue(ärende.EnhetId, out var enhet))
    {
        continue;
    }

    if (!enhet.TillåterPåminnelse(ärende))
    {
        continue;
    }

    await SkickaPåminnelseAsync(ärende, cancellationToken);
}
```

Exemplet använder ett uppslagsverk som redan finns i minnet och förutsätter att ärenden utan känd enhet ska hoppas över.

### LINQ-05 · Bryt raden när flera metoder kedjas

Skriv ett enkelt enstaka anrop på en rad. Vid flera kedjade anrop, skriv varje anrop på en egen rad. Även `ToList` räknas som ett steg.

```csharp
var antal = ärenden.Count(ä => ä.IsAvslutat);

var avslutadeÄrenden = ärenden
    .Where(ä => ä.IsAvslutat)
    .ToList();
```

### LINQ-06 · Exponera färdiga listor från repositories som IReadOnlyList

Använd `Task<IReadOnlyList<T>>` för asynkrona repositorymetoder som returnerar en färdig lista. En lokal `List<T>` kan användas för att bygga upp resultatet.

```csharp
Task<IReadOnlyList<Ärende>> SearchÄrendenAsync(
    ÄrendeFilter filter,
    Pagination pagination,
    CancellationToken cancellationToken);
```

## 10. Domänmodeller och verksamhetsregler

### DOM-01 · Samla regler och handlingar som hör till samma uppgift

En regel som helt bygger på ett objekts tillstånd kan ligga på domänobjektet. När en regel berör flera objekt och det finns ett sammanhängande ansvar för både bedömning och utförande, föredra en injicerad tjänst för uppgiften.

Exempelvis kan en tilldelningstjänst både bedöma om en viss handläggare får tilldelas ett ärende och genomföra tilldelningen. Då kan tjänsten använda samma regel vid förhandskontroll och vid själva tilldelningen. Att en jämförelse råkar beröra två objekt är i sig inget beslut om att skapa en ny tjänst.

### DOM-02 · Skilj på livscykel och uppdateringsansvar

Utgå från hur objekten hör ihop i verksamheten. Databasens relationer avgör inte automatiskt hur domänmodellen ska se ut.

| Relation | Utgångspunkt |
|---|---|
| Objektet har en egen livscykel, exempelvis en handläggare | Referera med ett starkt typat ID. Hämta objektet separat i applikationslagret när det behövs. |
| Objekten är nära knutna till varandra i domänen | Det relaterade objektet kan ingå direkt i modellen, exempelvis `Handläggare AnsvarigHandläggare`. |
| Ett underordnat objekt som förändras självständigt, exempelvis en anteckning | Läs det tillsammans med ärendet via `Ärendedetaljer`. Spara ändringar genom särskilda metoder. |
| En samling som alltid ersätts i sin helhet när ägaren sparas, exempelvis valda kategorier | Låt samlingen ingå i den modell som uppdateras och synkronisera den vid sparning. |

En anteckning kan vara beroende av ett ärende under hela sin livscykel och ändå ha egna operationer för att skapas och ändras. Använd en platt grundmodell för ärendets egna uppgifter och en sammansatt läsmodell för detaljvyn.

```csharp
public sealed record Ärende
{
    public required ÄrendeId Id { get; init; }
    public required Diarienummer Diarienummer { get; init; }
    public required ÄrendeStatus Status { get; init; }
    public HandläggareId? AnsvarigHandläggareId { get; init; }
}

public sealed record Ärendedetaljer
{
    public required Ärende Ärende { get; init; }
    public IReadOnlyList<Anteckning> Anteckningar { get; init; } = [];
    public IReadOnlyList<Bilaga> Bilagor { get; init; } = [];
}
```

En längre resultatlista ändrar inte i sig hur relationen ska modelleras. Om upprepade uppslag visar sig ge prestandaproblem, inför en särskild metod för det aktuella användningsfallet. Ett exempel är att hämta de berörda handläggarna tillsammans med ett anrop för flera ID:n.

### DOM-03 · Samla en återkommande verksamhetsoperation i en applikationstjänst

Om flera användningsfall avslutar ärenden ska de kunna anropa samma operation. Domänmodellen kan ange om ärendet får avslutas. Applikationstjänsten hämtar ärendet, kontrollerar regeln, skapar en ny version med `with` och låter repositoryt spara den.

```csharp
public async Task AvslutaÄrendeAsync(
    ÄrendeId ärendeId,
    AnvändareId användareId,
    CancellationToken cancellationToken = default)
{
    var ärende = await _ärendeRepository.GetÄrendeByIdAsync(ärendeId, cancellationToken);

    if (!ärende.CanAvslutas)
    {
        throw new ÄrendeKanInteAvslutasException(ärendeId);
    }

    var avslutatÄrende = ärende with
    {
        Status = ÄrendeStatus.Avslutat,
        AvslutatDatum = _timeProvider.GetUtcNow(),
        AvslutatAvId = användareId,
        Påminnelsedatum = null
    };

    await _ärendeRepository.UpdateÄrendeAsync(avslutatÄrende, cancellationToken);
}
```

Anroparna slipper upprepa kunskapen om vilka värden som ska ändras tillsammans. I just detta exempel hanterar anroparen alla verksamhetshinder för avslut på samma sätt. När olika hinder kräver olika åtgärder används specifika undantag enligt FEL-01 och FEL-05. TEST-01 och TEST-22 visar den senare varianten.

### DOM-04 · Låt värdeobjekt ansvara för sina egna giltighetsregler

Använd ett värdeobjekt för ett begrepp som diarienummer och validera värdet när objektet skapas. Domänmodellen kan på så sätt använda en typad property med `init` och fortfarande stödja `with`.

```csharp
public sealed record Diarienummer
{
    public string Värde { get; }

    public Diarienummer(string värde)
    {
        if (värde == null)
        {
            throw new ArgumentNullException(nameof(värde));
        }

        if (string.IsNullOrWhiteSpace(värde))
        {
            throw new ArgumentException("Diarienumret får inte vara tomt.", nameof(värde));
        }

        Värde = värde;
    }
}
```

Exemplet kontrollerar bara att texten innehåller något annat än blanktecken. Eventuella formatkrav behöver hämtas från verksamheten. Regler som beror på flera värden, exempelvis sambandet mellan status och avslutsdatum, kräver en egen bedömning.

### DOM-05 · Använd starkt typade identifierare

Ge olika slags ID:n egna typer i domänmodeller och metodkontrakt. Då kan kompilatorn upptäcka när exempelvis en användare och en handläggare förväxlats i ett anrop.

```csharp
public sealed record ÄrendeId(int Värde);
public sealed record HandläggareId(int Värde);
public sealed record AnvändareId(int Värde);
```

```csharp
Task TilldelaHandläggareAsync(
    ÄrendeId ärendeId,
    HandläggareId handläggareId,
    AnvändareId användareId,
    CancellationToken cancellationToken);
```

Jämför identifierare av samma slag. Om det är den inloggade användarens handläggarroll som avses, använd motsvarande `HandläggareId` vid jämförelsen med `AnsvarigHandläggareId`. Databasentiteten i DB-01 illustrerar hur en primitiv databasnyckel kan mappas till ett typat ID på domänsidan.

### DOM-06 · Bedöm behovet av värdeobjekt utifrån betydelse, regler och förväxlingsrisk

Utgå från ett värdeobjekt när minst ett av följande gäller.

- Värdet har en egen verksamhetsmässig betydelse.
- Värdet behöver valideras.
- Det finns återkommande formatering, normalisering eller beräkningar som hör till värdet.
- Det finns en betydande risk att värdet förväxlas med ett annat värde av samma primitiva typ.

En lokal beräkning inne i en metod behöver inte automatiskt en egen typ. Generella begrepp som procent och belopp får också representeras av vanliga numeriska typer när det passar sammanhanget. Bedöm om begreppet har särskilda regler i den aktuella domänen.

## 11. Records, värdeobjekt och API-kontrakt

### TYP-01 · Välj form efter modellens storlek

Använd gärna en positionell record för små modeller med få, tydliga parametrar.

```csharp
public sealed record Datumintervall(DateOnly Från, DateOnly Till);
```

För större modeller, använd en record med namngivna properties och `init`. Då framgår det vid konstruktionen vilket värde som hör till vilken property. Det finns ingen generell preferens för eller emot `sealed`. Förekomsten av `sealed` i exemplen är inget generellt krav.

### TYP-02 · Kräv att anroparen anger obligatoriska värden

Markera obligatoriska properties med `required`, även för booleska värden och enumvärden. Anroparen ska aktivt välja värdet även när det råkar vara typens standardvärde. En valfri relation kan utelämnas.

```csharp
public sealed record Ärende
{
    public required ÄrendeId Id { get; init; }
    public required Diarienummer Diarienummer { get; init; }
    public required ÄrendeStatus Status { get; init; }
    public required bool IsPrioriterat { get; init; }
    public HandläggareId? AnsvarigHandläggareId { get; init; }
}
```

För en samling som får börja tom kan `= []` fortfarande användas enligt VAR-02. Om anroparen måste ange samlingen gäller samma princip om `required` som för andra obligatoriska properties.

### TYP-03 · Representera ID:n utan extra paket

Föredra en enkel `sealed record` för ett ID utan särskilda regler, som i DOM-05. Skapa objektet med konstruktorn och läs ut värdet via dess property.

```csharp
var ärendeId = new ÄrendeId(entity.Id);
var id = ärendeId.Värde;
```

Vid uttryckliga regler för identifieraren kan en `readonly record struct` med validering i konstruktorn användas. I detta alternativa exempel förutsätts att ett ärende-ID måste vara positivt.

```csharp
public readonly record struct ÄrendeId
{
    public int Värde { get; }

    public ÄrendeId(int värde)
    {
        if (värde <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(värde));
        }

        Värde = värde;
    }
}
```

Ta hänsyn till att `default(ÄrendeId)` för en struct kan ge värdet noll utan att den validerande konstruktorn körs.

### TYP-04 · Följ projektets val av ValueOf

Var återhållsam med nya paketberoenden. I projekt där [ValueOf](https://www.nuget.org/packages/ValueOf/) redan används, följ paketets mönster. Använd `From` för att skapa värdeobjekt och `Value` för att läsa det underliggande värdet. Dessa namn tillhör [paketets API](https://github.com/mcintyre321/ValueOf/blob/master/ValueOf/ValueOf.cs).

```csharp
using ValueOf;

public sealed class ÄrendeId : ValueOf<int, ÄrendeId>
{
}
```

```csharp
var ärendeId = ÄrendeId.From(entity.Id);
var id = ärendeId.Value;
```

När paketet saknas, använd konstruktor och property enligt TYP-03. Exemplen visar alternativa implementationer av samma begrepp.

### TYP-05 · Håll API-kontrakten fristående från domänen

Låt kontraktslagret äga sina DTO:er och enumtyper. Representera domänens ID:n och värdeobjekt med kontraktets egna typer eller primitiva värden. Mappa uttryckligen vid gränsen. Kontraktslagret ska kunna användas utan en referens till domänlagret.

```csharp
public sealed record ÄrendeDto
{
    public required int Id { get; init; }
    public required string Diarienummer { get; init; }
    public required ÄrendeStatusDto Status { get; init; }
}
```

I exemplet ägs både `ÄrendeDto` och `ÄrendeStatusDto` av kontraktslagret. Domänens `ÄrendeStatus` förblir en separat typ.

## 12. Interface, beroenden och registrering

### DI-01 · Ge varje tjänst ett interface

Definiera ett interface för varje egen tjänst, även när det bara finns en implementation. Injicera tjänsten via dess interface. Håll implementationen i klassen. Interface ska inte innehålla metodimplementationer.

```csharp
public interface IÄrendeService
{
    Task AvslutaÄrendeAsync(
        ÄrendeId ärendeId,
        AnvändareId användareId,
        CancellationToken cancellationToken = default);
}
```

### DI-02 · Börja med ett sammanhängande repositoryinterface

Samla läsning och skrivning i samma interface för ett repository. Dela upp det först när ett konkret behov motiverar det. Ett exempel är att flera konsumenter ska begränsas till läsning och att den gränsen behöver framgå av vilka metoder de kan anropa.

### DI-03 · Placera enkla beräkningar där de hör hemma

En enkel beräkning som är starkt knuten till ett värdeobjekt kan ligga på objektet. För ett datumintervall kan differensen mellan datumen uttryckas så här.

```csharp
public sealed record Datumintervall(DateOnly Från, DateOnly Till)
{
    public int AntalDagar => Till.DayNumber - Från.DayNumber;
}
```

I exemplet ger två lika datum noll dagar. Om en fristående beräkning saknar tillstånd och externa beroenden och inte hör till ett visst värdeobjekt, placera den i en statisk klass. Regeln om interface för injicerade tjänster kräver inget interface för den statiska klassen.

### DI-04 · Bedöm många beroenden utifrån hur tjänsten använder dem

Granska vilka beroenden som används tillsammans och vilka uppgifter de stöder.

- Behåll tjänsten om beroendena behövs för ett sammanhängande ansvar.
- Dela upp tjänsten efter verksamhetsområde när olika metodgrupper har tydligt skilda ansvar.
- Samla relaterade beroenden i en egen tjänst när den kan utföra en meningsfull gemensam uppgift. Ge den ett interface enligt DI-01.

Många beroenden är en anledning att granska designen. Antalet avgör inte ensamt om en uppdelning behövs. Om flera beroenden kvarstår gäller NAM-07 om explicita privata `readonly`-fält.

### DI-05 · Registrera beroenden per verksamhetsmodul

Använd namngivna registreringsmetoder som gör modulerna synliga vid uppstart. Registrera tjänster och deras implementationer explicit inom respektive modul.

```csharp
builder.Services.AddÄrendehantering();
builder.Services.AddHandläggare();
builder.Services.AddMeddelanden();
```

Modulens registrering kan samla anrop från flera projekt. Placera den sammanhållande registreringen där de berörda projekten får refereras.

### DI-06 · Placera interfacet i det lager som äger kontraktet

Låt det lager som definierar behovet äga kontraktet. Applikationslagret definierar vilka operationer applikationen erbjuder, vad den behöver av persistens och eventuella applikationsspecifika integrationstjänster. API-klienten äger sitt eget interface enligt API-11. Dela upp kontrakt i skilda projekt när det behövs för att hålla repositoryinterface utanför presentationens räckvidd. I exemplet nedan används korta projektnamn enligt ARK-01.

| Kontrakt | Interface | Implementation |
|---|---|---|
| Användningsfall | `Application.Abstractions` · `IÄrendeService` | `Application` · `ÄrendeService` |
| Lagring | `Application` · `IÄrendeRepository` | `Persistence` · `ÄrendeRepository` |
| Extern e-posttjänst | `Application` · `IEpostService` | `Infrastructure` · `EpostService` |

Låt `Persistence` och `Infrastructure` referera till `Application` för de kontrakt som de implementerar. Håll `Application` fritt från projektreferenser till dessa implementationer. Håll domänlagret fritt från applikationsspecifika och tekniska beroenden som sökfilter, paginering och EF.

Inför ett separat projekt för abstraktioner när flera konsumenter behöver använda kontrakten självständigt eller när projektgränserna kräver det. De fristående API-kontrakten i TYP-05 har ett eget syfte.

### DI-07 · Använd publika interface och interna implementationer

Deklarera tjänste- och repositoryinterface som `public` och deras konkreta implementationer som `internal`. Låt respektive projekt registrera sina interna klasser via en publik registreringsmetod. Anroparen använder interfacet.

Exemplet visar hur DI-05 kan genomföras i tre projekt. Livslängden `AddScoped` och registreringsmetodernas namn är exempel.

**Application** registrerar den interna applikationstjänsten.

```csharp
public static class ÄrendeTjänstRegistrering
{
    public static IServiceCollection AddÄrendeTjänster(this IServiceCollection services)
    {
        services.AddScoped<IÄrendeService, ÄrendeService>();

        return services;
    }
}
```

**Persistence** registrerar den interna repositoryklassen.

```csharp
public static class ÄrendeRepositoryRegistrering
{
    public static IServiceCollection AddÄrendeRepository(this IServiceCollection services)
    {
        services.AddScoped<IÄrendeRepository, ÄrendeRepository>();

        return services;
    }
}
```

**Web** är uppstartsprojektet och samlar registreringen för hela verksamhetsmodulen. Själva presentationskoden ligger i ett separat projekt enligt ARK-02.

```csharp
internal static class ÄrendeRegistrering
{
    public static IServiceCollection AddÄrendehantering(this IServiceCollection services)
    {
        services.AddÄrendeTjänster();
        services.AddÄrendeRepository();

        return services;
    }
}
```

### DI-08 · Organisera efter verksamhetsområde och dela upp när det behövs

Börja med en gemensam mapp per verksamhetsområde. I ett litet område kan exempelvis följande filer ligga tillsammans.

```text
Application.Abstractions/
    Ärenden/
        IÄrendeService.cs
        ÄrendeFilter.cs
Application/
    Ärenden/
        ÄrendeService.cs
        IÄrendeRepository.cs
```

Inför underkategorier inom verksamhetsområdet när antalet filer gör det svårt att få överblick. Skapa bara de mappar som behövs.

```text
Application.Abstractions/
    Ärenden/
        Interfaces/
            IÄrendeService.cs
        Models/
            ÄrendeFilter.cs
Application/
    Ärenden/
        Interfaces/
            IÄrendeRepository.cs
        Services/
            ÄrendeService.cs
```

## 13. Duplicering, återanvändning och generisk kod

### DRY-01 · Behåll skilda verksamhetsflöden när likheten är strukturell

Låt `AvslutaÄrendeAsync` och `ArkiveraÄrendeAsync` vara egna metoder med var sitt sammanhängande flöde. Båda kan hämta ett ärende, kontrollera en regel, skapa en kopia med `with` och spara den. Den återkommande formen räcker inte för att motivera en generell metod som tar emot önskad status och väljer operation.

Acceptera även omfattande upprepning om en gemensam implementation gör det svårare att följa en enskild operation. Antalet rader eller förekomster avgör inte. Tillämpa fortfarande KF-04 till KF-06 och DOM-03 när flera anropare ska fatta exakt samma beslut eller utföra samma verksamhetsoperation.

### DRY-02 · Låt anroparen kombinera självständiga operationer

Om bara vissa användningsfall ska skicka en bekräftelse efter att ett ärende avslutats, låt de anroparna utföra båda stegen.

```csharp
await _ärendeService.AvslutaÄrendeAsync(ärendeId, användareId, cancellationToken);
await _meddelandeService.SkickaBekräftelseAsync(ärendeId, CancellationToken.None);
```

Anropare som bara ska avsluta ärendet använder första raden. Undvik en styrande flagga som `skickaBekräftelse` i avslutsmetoden för detta fall. Exemplet förutsätter att utskicket ska fortsätta även om anroparen avbryter efter sparningen. Se ASYNC-05.

### DRY-03 · Återanvänd en gemensam resultatmodell när formen är densamma

Använd en generisk modell för paginerade sökresultat när flera sökningar behöver samma uppgifter. Skapa en specifik modell när ett användningsfall har avvikande behov.

```csharp
public sealed record SearchResult<T>
{
    public required IReadOnlyList<T> Items { get; init; }
    public required int TotalCount { get; init; }
    public required Pagination Pagination { get; init; }
}
```

När en sökning bara returnerar en färdig lista gäller LINQ-06. När den även returnerar exempelvis totalt antal träffar kan kontraktet i stället vara `Task<SearchResult<Ärende>>`.

### DRY-04 · Behåll enkel infrastrukturkod där den används

Upprepa gärna följande rad i flera repositorymetoder när de behöver skapa var sin kontext.

```csharp
await using var context = await contextFactory.CreateDbContextAsync(cancellationToken);
```

Undvik att införa en basklass enbart för att vidarebefordra anropet. När kontexten skapas på plats syns också livslängden. Detta ställningstagande gäller den aktuella konstruktionen och innebär inget generellt förbud mot arv.

### DRY-05 · Placera formatering utifrån vem som bestämmer formatet

En gemensam representation som hör till själva begreppet kan ligga på värdeobjektet. När formatet styrs av en vy, utskrift eller export hör formateringen till presentationslagret. En statisk formatteringsklass passar särskilt bra när flera sådana format behövs.

### DRY-06 · Håll tekniska sidouppgifter isär från API-operationen

Låt API-klientens metoder tydligt visa vilket anrop som görs, hur HTTP-svaret tolkas och vilken DTO som returneras. Anroparen mappar mellan applikationens typer och API-kontraktet enligt API-11. Undvik egna generella `SendAsync<T>`-hjälpmetoder och klientbasklasser som tillkommer för att samla headers, loggning och annan teknisk hantering. Föredra decorators eller message handlers för sådant som går att tillämpa oberoende av den enskilda metodens flöde.

I [det körbara exemplet](ApiKlientExempel.cs) hanteras HTTP-anropet och uppslaget på olika nivåer.

| Del | Ansvar i exemplet |
|---|---|
| `AnropsIdHandler` | Lägger till ett anrops-ID och visar HTTP-status. |
| `ÄrendeKlient` | Tolkar 404 som en utebliven träff för just detta uppslag. Returnerar en DTO vid träff och översätter en okänd problemtyp till ett integrationsfel. |
| `LoggadÄrendeKlient` | Implementerar samma interface och rapporterar resultatet för hela uppslaget. |
| `SimuleratApi` | Ger fyra förutbestämda svar i minnet utan nätverksanrop. |

Ett svar med HTTP 200 kan följas av ett fel när klienten tolkar JSON. Ett svar med 404 kan vara ett normalt resultat för `Find`. Exemplet använder konsolutskrifter för att visa ordningen. I en applikation kan [IHttpClientFactorys befintliga loggning](https://learn.microsoft.com/en-us/dotnet/core/extensions/httpclient-factory) redan täcka delar av behovet.

### DRY-07 · Föredra komposition framför implementationsarv

Låt klasser samarbeta genom tydliga beroenden. Använd arv när typen är en naturlig specialisering av sin basklass eller när ramverket förutsätter det. Gemensamma kodrader är i sig ett svagt skäl att skapa en basklass.

I DRY-06 använder `ÄrendeKlient` en `HttpClient` och `LoggadÄrendeKlient` en `IÄrendeKlient`. Det är komposition. Att `AnropsIdHandler` ärver från `DelegatingHandler` är samtidigt ett naturligt sätt att använda ramverkets stöd för meddelandehantering.

### DRY-08 · Ge hjälparklasser ett avgränsat ansvar

Samla närliggande funktioner i en specifik klass när det förenklar användningen. Namnet ska hjälpa läsaren att förstå vad som hör hemma där. Exempelvis kan `DiarienummerFormatter` samla de presentationsformat som behövs i en vy och en export. Undvik generella samlingsklasser som `CommonUtils` där orelaterade metoder hamnar tillsammans.

### DRY-09 · Motivera egna abstraktioner över ramverksklasser

Utgå från ramverkets befintliga funktionalitet. Inför en egen abstraktion när ett konkret testbehov kräver det eller när applikationen behöver ett eget verksamhetsnära kontrakt mot ett externt system.

| Behov | Föredragen lösning |
|---|---|
| Anropa ett API över HTTP | Använd `HttpClient` direkt i integrationsklienten. Undvik ett eget `IHttpClient` som bara upprepar samma metoder. |
| Hämta ett ärende från ett externt system | Låt applikationen använda `IÄrendeKlient.FindÄrendeByIdAsync`. Håll HTTP och JSON i implementationen. |
| Testa hur klienten tolkar ett HTTP-svar | Använd exempelvis en simulerad `HttpMessageHandler` som i DRY-06. |
| Testa ett användningsfall som behöver ett ärende | Ersätt `IÄrendeKlient` med en testdubbel som returnerar det önskade utfallet. |

DI-01 gäller för egna tjänster. Användningen av en ramverksklass skapar inget automatiskt behov av en ny tjänst eller ett nytt interface.

## 14. Felhantering och validering

### FEL-01 · Låt undantagstypen styra hanteringen

Använd ett befintligt undantag när det ger anroparen tillräcklig information för att hantera felet. När ett fel kräver en egen väg genom applikationen ska anroparen kunna välja den vägen genom att fånga en specifik undantagstyp. Namnge typen efter vad som har inträffat. Låt anroparen bestämma vad som ska göras åt det.

Låt aldrig verksamhetsflödet bero på `exception.Message`, en felkod, en flagga eller en lista med detaljer på ett generellt undantag. Det gäller även om kontrollen ligger i ett `catch`-filter med `when`. Se FEL-07 för användning av filter vid tekniska gränser.

| Situation | Exempel på val |
|---|---|
| Argumentet ligger utanför det tillåtna intervallet | `ArgumentOutOfRangeException` |
| Operationen är ogiltig i aktuellt tillstånd och kräver ingen särskild hantering | `InvalidOperationException` |
| Ett hinder stoppar avslutet och alla sådana stopp har samma hantering | `ÄrendeKanInteAvslutasException` med relevanta fakta om det aktuella hindret |
| Ett ärende utan handläggare behöver en egen hantering | `ÄrendeSaknarHandläggareException` |

### FEL-02 · Skilj på detaljer om felet och texten som användaren ser

Låt undantaget bära relevanta fakta om det inträffade. Använd helst specifika, skrivskyddade properties med tydlig betydelse. Presentationslagret äger ordval, språk och formatering. `Exception.Message` kan ge diagnostisk information och ska inte visas direkt för användaren.

Ett exempel är att ange hur många uppgifter som fortfarande är öppna.

```csharp
public sealed class ÄrendeHarÖppnaUppgifterException : BusinessException
{
    public int AntalÖppnaUppgifter { get; }

    public ÄrendeHarÖppnaUppgifterException(int antalÖppnaUppgifter)
        : base("Avslut nekades på grund av öppna uppgifter.")
    {
        AntalÖppnaUppgifter = antalÖppnaUppgifter;
    }
}
```

En boolesk property som `CanAvslutas` räcker när anroparen bara behöver veta om operationen är tillåten. Om både en förhandskontroll och en kontroll vid genomförandet behövs, låt dem utgå från samma regeldefinition. Vid genomförandet avbryts operationen vid första hindret enligt FEL-05.

**Granskningsfråga.** Vet anroparen vilken åtgärd som ska utföras redan när rätt `catch`-block börjar? Om en property först måste läsas för att välja mellan exempelvis att öppna tilldelningsdialogen och att visa kvarstående uppgifter behöver typerna ses över. Att använda ett antal för att välja singular eller plural i meddelandet är däremot en presentationsfråga.

### FEL-03 · Hantera undantag centralt om ingen lokal åtgärd behövs

Låt oväntade fel nå den centrala felhanteringen. Fånga ett undantag lokalt när lagret kan hantera det, tillföra relevant information eller översätta det vid en gräns. Undvik att logga och kasta vidare samma fel i varje lager. Bevara det ursprungliga undantaget när ett tekniskt fel översätts till ett annat undantag.

I presentationslagret kan ett lokalt `catch` vara motiverat när användaren ska kunna rätta ett specifikt hinder. I exemplet leder två tänkbara hinder till olika åtgärder. Bara ett av dem hanteras per anrop.

```csharp
try
{
    await _ärendeService.AvslutaÄrendeAsync(ärendeId, användareId, cancellationToken);
}
catch (ÄrendeSaknarHandläggareException)
{
    ÖppnaTilldelningsdialog(ärendeId);

    return;
}
catch (ÄrendeHarÖppnaUppgifterException exception)
{
    var antal = exception.AntalÖppnaUppgifter;
    var text = antal == 1
        ? "Slutför den öppna uppgiften innan du avslutar ärendet."
        : $"Slutför de {antal} öppna uppgifterna innan du avslutar ärendet.";

    VisaFelmeddelande(text);

    return;
}

VisaBekräftelse();
```

Exemplet förutsätter att presentationen anropar tjänsten i samma process. Vid en HTTP-gräns behöver API:t förmedla felet genom sitt eget kontrakt enligt TYP-05.

### FEL-04 · Validera vid relevanta gränser och skriv ut kontrollen

Förlita dig på typsystemet och redan etablerade kontrakt i interna metoder när det är rimligt. Upprepa inte samma argumentkontroll genom alla lager. När en kontroll behövs, använd ett explicit `if` med klammerparenteser och ett passande undantag.

```csharp
if (ärende == null)
{
    throw new ArgumentNullException(nameof(ärende));
}
```

### FEL-05 · Fånga indatafel tidigt och avbryt vid första verksamhetshindret

| När | Ansvar |
|---|---|
| Användaren fyller i formuläret | Visa kända fel och förhindra åtgärder som redan är kända som otillåtna. |
| Servern tar emot en begäran | Validera indata och samband som kan avgöras från begäran, exempelvis att ett slutdatum inte föregår startdatumet. Här kan flera fel redovisas tillsammans. |
| Applikationen genomför operationen | Läs relevant tillstånd och pröva verksamhetsreglerna även när gränssnittet redan har gjort en förhandskontroll. Avbryt vid första hindret och kasta det undantag som motsvarar situationen. |

I [ASP.NET Core MVC och Razor Pages](https://learn.microsoft.com/en-us/aspnet/core/mvc/models/validation?view=aspnetcore-10.0) sker modellvalideringen efter modellbindningen. Modellbindningen kan exempelvis rapportera att ett datum inte gick att tolka.

Ett ärende kan ha avslutats mellan att formuläret visades och att användaren försökte avsluta det. Följande exempel förutsätter att de två hindren kräver olika hantering.

```csharp
if (ärende.IsAvslutat)
{
    throw new ÄrendeRedanAvslutatException(ärende.Id);
}

if (ärende.AnsvarigHandläggareId == null)
{
    throw new ÄrendeSaknarHandläggareException(ärende.Id);
}
```

Ordningen avgör vilket hinder som rapporteras först. En kontroll vid läsning utesluter inte att en annan skrivning sker före sparningen. Beslutet om samtidighet i DB-07 gäller fortfarande.

### FEL-06 · Håll verksamhetshinder och saknade resurser i separata hierarkier

Låt verksamhetsundantag ärva från en abstrakt `BusinessException` utan egna properties. Låt `NotFoundException` ärva direkt från `Exception` i en egen gren. Då kan en gemensam hantering av verksamhetshinder aldrig råka fånga ett uteblivet uppslag. Fånga en specifik undertyp när en särskild åtgärd krävs.

```text
Exception
├── BusinessException
│   ├── ÄrendeRedanAvslutatException
│   ├── ÄrendeSaknarHandläggareException
│   └── ÄrendeHarÖppnaUppgifterException
└── NotFoundException
    └── ÄrendeNotFoundException
```

```csharp
public abstract class BusinessException(
    string message,
    Exception? innerException = null)
    : Exception(message, innerException)
{
}

public sealed class ÄrendeRedanAvslutatException(ÄrendeId ärendeId)
    : BusinessException("Ärendet är redan avslutat.")
{
    public ÄrendeId ÄrendeId { get; } = ärendeId;
}

public class NotFoundException(string message) : Exception(message)
{
}

public sealed class ÄrendeNotFoundException(ÄrendeId ärendeId)
    : NotFoundException("Ärendet hittades inte.")
{
    public ÄrendeId ÄrendeId { get; } = ärendeId;
}
```

Ett obligatoriskt uppslag som `GetÄrendeByIdAsync` kan kasta `ÄrendeNotFoundException`. Ett frivilligt uppslag som `FindÄrendeByIdAsync` returnerar fortfarande `null` enligt DB-08.

### FEL-07 · Översätt tekniska fel vid en entydig gräns

Tillåt `catch when` i exempelvis en repositoryimplementation när filtret kan identifiera ett specifikt tekniskt fel från ett externt bibliotek och felet har en entydig verksamhetsmässig innebörd. Översätt då till en specifik undantagstyp och skicka med originalet som `InnerException`.

Anta att databasen har en unikhetsbegränsning för diarienummer. I följande exempel måste filtret identifiera just den begränsningen.

```csharp
try
{
    await context.SaveChangesAsync(cancellationToken);
}
catch (DbUpdateException exception)
    when (IsDupliceratDiarienummer(exception))
{
    throw new DiarienummerFinnsRedanException(ärende.Diarienummer, exception);
}
```

```csharp
public sealed class DiarienummerFinnsRedanException(
    Diarienummer diarienummer,
    Exception innerException)
    : BusinessException("Diarienumret finns redan.", innerException)
{
    public Diarienummer Diarienummer { get; } = diarienummer;
}
```

Ett allmänt uppdateringsfel eller en annan unikhetskonflikt räcker inte för att dra den slutsatsen. Om orsaken är oklar ska filtret släppa igenom felet till ordinarie felhantering.

Använd `InnerException` när ett fångat undantag är den verkliga orsaken till ett nytt undantag. När objektets tillstånd direkt visar att en regel hindrar operationen finns inget underliggande undantag att bifoga. Låt tekniska fel som avbrott i databasanslutningen behålla sin tekniska betydelse. Välj aldrig användarens nästa åtgärd genom att undersöka `InnerException`.

Ett uteblivet uppslag kan rapporteras direkt enligt DB-08. Skapa inget konstgjort `KeyNotFoundException` för en fråga som gav noll träffar. [KeyNotFoundException](https://learn.microsoft.com/en-us/dotnet/api/system.collections.generic.keynotfoundexception) beskriver ett misslyckat nyckeluppslag i en samling. Se även [.NET:s råd om att bevara orsakskedjan](https://learn.microsoft.com/en-us/dotnet/standard/exceptions/best-practices-for-exceptions).

### FEL-08 · Placera användarvänliga feltexter efter användning

Låt presentationslagret äga feltexterna. Skriv en lokal text direkt i komponenten när den bara används där. Samla återkommande texter i en statisk klass för verksamhetsområdet, exempelvis `ÄrendeFelmeddelanden`. Använd resursfiler när språkkraven motiverar det.

## 15. Nullhantering och kompilatorvarningar

### NULL-01 · Använd ?. och ?? för valfria värden

När ett valfritt värde saknas och samma reservvärde passar för hela uttrycket, använd `?.` och `??`. Även en längre kedja kan vara lätt att följa.

```csharp
var handläggarnamn = ärende.AnsvarigHandläggare?.Namn ?? "Ej tilldelad";

var enhetsnamn = ärende.AnsvarigHandläggare?.Enhet?.Namn
    ?? "Enhet saknas";
```

Använd ett explicit villkor när frånvaron av ett värde ska leda till en särskild åtgärd.

### NULL-02 · Undvik null-forgiving-operatorn i vanlig applikationskod

Uttryck i koden vilka värden som får vara null. När en projektion ger valfria referenser och endast befintliga objekt ska tas med, använd `OfType<T>()` enligt LINQ-02.

```csharp
var handläggare = ärenden
    .Select(ä => ä.AnsvarigHandläggare)
    .OfType<Handläggare>()
    .ToList();
```

Tillåt `!` vid särskilda ramverkskrav, exempelvis när ett ramverk garanterar att det sätter en property efter konstruktionen och före användning. Undvik att tysta varningar med `!` när ett värde faktiskt kan saknas.

### NULL-03 · Representera en tom samling med en tom samling

Samlingar ska alltid ha ett värde. När det saknas anteckningar ska konsumenten kunna iterera direkt utan en nullkontroll.

```csharp
public IReadOnlyList<Anteckning> Anteckningar { get; init; } = [];
```

Om anroparen enligt kontraktet måste ange samlingen kan den vara `required` enligt TYP-02. Även då är en tom lista det normala resultatet för noll träffar.

### NULL-04 · Behandla nullable-varningar som fel i nya projekt

Aktivera nullable reference types i nya projekt och gör nullable-varningar till kompileringsfel. Bevara eventuella övriga inställningar i `WarningsAsErrors`.

```xml
<PropertyGroup>
    <Nullable>enable</Nullable>
    <WarningsAsErrors>$(WarningsAsErrors);nullable</WarningsAsErrors>
</PropertyGroup>
```

I befintliga projekt, följ de etablerade inställningarna och introducera inga nya varningar. Se [Microsoft Learn om C#-kompilatorns varningsinställningar](https://learn.microsoft.com/en-us/dotnet/csharp/language-reference/compiler-options/errors-warnings#treatwarningsaserrors).

## 16. Asynkron kod, parallellisering och avbrott

### ASYNC-01 · Skriv ut async och await

Använd `async` och `await` även när en metod bara vidarebefordrar ett asynkront anrop. Exemplet visar en metod vid applikationens yttersta gräns.

```csharp
public async Task<Ärende> GetÄrendeByIdAsync(
    ÄrendeId id,
    CancellationToken cancellationToken = default)
{
    return await _ärendeRepository.GetÄrendeByIdAsync(id, cancellationToken);
}
```

### ASYNC-02 · Gör cancellationToken obligatorisk internt

Vid applikationens yttersta gräns får anroparen utelämna `cancellationToken`. Sätt standardvärdet på det kontrakt som anroparen använder. Inne i applikationen ska metoder som stöder avbrott kräva parametern och skicka den vidare. Det är metodens roll i flödet som avgör. Ett publikt repositoryinterface är exempelvis ett internt anrop i det här avseendet.

### ASYNC-03 · Börja sekventiellt och välj parallellisering vid konstaterat behov

Skriv oberoende anrop i följd som utgångspunkt. När hämtning av information för många objekt behöver effektiviseras, använd ett särskilt batchanrop om integrationen stöder det. Om enskilda anrop behöver köras samtidigt, begränsa hur många som får pågå. Anpassa gränsen till den aktuella integrationen.

### ASYNC-04 · Kontrollera avbrott där arbetet annars fortsätter

Skicka normalt vidare `cancellationToken` till operationer som redan hanterar avbrott. Vid längre beräkningar eller anrop utan stöd för avbrott, lägg in `cancellationToken.ThrowIfCancellationRequested()` vid lämpliga avbrottspunkter, exempelvis mellan två bearbetningar i en loop.

### ASYNC-05 · Bestäm när anroparens avbrott ska sluta gälla

Utgå från verksamhetskravet för varje steg efter en sparning. När en ändring är sparad och en efterföljande åtgärd ska genomföras även om användaren lämnar sidan, välj ofta en tydlig avbrottsgräns enligt DRY-02.

| Krav efter sparning | Hantering |
|---|---|
| Åtgärden får utebli om anroparen avbryter | Fortsätt skicka vidare anroparens token. |
| Åtgärden ska fortsätta trots att anroparen avbryter | Frikoppla steget från anroparens token, exempelvis med `CancellationToken.None`. |
| Åtgärden måste kunna återupptas även efter ett processavbrott | Överväg att spara uppdraget tillsammans med ändringen, exempelvis genom en outbox. |

`CancellationToken.None` skyddar endast mot avbrott via den token som annars skulle ha skickats vidare. Utskicket kan fortfarande misslyckas efter att verksamhetsändringen har sparats.

## 17. Entity Framework Core och databasåtkomst

### EF-01 · Anpassa kontextens livslängd till användningsfallet

Välj mellan en injicerad `DbContext` och en kontext som skapas med `IDbContextFactory<TContext>` utifrån hur applikationen körs och var arbetsenheten börjar och slutar. I ett traditionellt Web API kan en injicerad kontext passa när dess livslängd motsvarar arbetsenheten. I [Blazor Server](https://learn.microsoft.com/en-us/aspnet/core/blazor/blazor-ef-core?view=aspnetcore-10.0) är en kontext per operation via en factory ett naturligt val. Låt den som skapar kontexten via en factory också frigöra den.

Oavsett livslängd gäller DB-05. En skrivande repositorymetod ansvarar för sin sparning. Om samma kontext återanvänds mellan anrop behöver implementationen säkerställa att inga oavsiktliga ändringar följer med vid sparning.

### EF-02 · Markera läsfrågor med AsNoTracking

Skriv ut `AsNoTracking()` för ren läsning. När en entitet hämtas för att ändras och sparas i samma kontext, använd EF:s ordinarie spårning. Detta förutsätter [standardinställningen för spårning](https://learn.microsoft.com/en-us/ef/core/querying/tracking). Kontrollera befintlig konfiguration i etablerade projekt.

### EF-03 · Mappa fullständiga modeller med en separat statisk klass

Håll mappningen explicit i en klass som `ÄrendeMapper` i persistensprojektet. Hämta de entiteter som den efterfrågade modellen kräver och anropa mappern efter materialisering. För grundmodellen `Ärende` behövs varken anteckningar eller bilagor. Hämta dem när anroparen begär `Ärendedetaljer`.

```csharp
public async Task<Ärende?> FindÄrendeByIdAsync(
    ÄrendeId id,
    CancellationToken cancellationToken)
{
    await using var context = await contextFactory.CreateDbContextAsync(cancellationToken);

    var entity = await context.Ärenden
        .AsNoTracking()
        .SingleOrDefaultAsync(ä => ä.Id == id.Värde, cancellationToken);

    if (entity == null)
    {
        return null;
    }

    return ÄrendeMapper.ToDomain(entity);
}
```

### EF-04 · Projektera direkt när läsmodellen behöver ett urval av fälten

Vid listor och särskilda läsmodeller, välj de fält som behövs i frågans `Select`. För en fullständig domänmodell är hämtning följd av explicit mappning enligt EF-03 en naturlig utgångspunkt. Låt resultatets innehåll avgöra. Håll `IQueryable` och EF-entiteter inom repositoryt i båda fallen.

### EF-05 · Bygg dynamiska sökfrågor stegvis

Använd ett `if` per valfritt filter och bygg vidare på samma fråga. Bryt ut filtreringen till en privat metod som `ApplyFilter` när filtren blir många eller samma filtrering behövs i flera metoder. Behåll de explicita stegen även i hjälpmetoden.

Exemplet kombinerar stegvis filtrering med en projektion enligt EF-04. Det använder starkt typade ID:n utan ValueOf och en enkel läsmodell för listan.

```csharp
var query = context.Ärenden.AsNoTracking();

if (filter.Status != null)
{
    query = query.Where(ä => ä.Status == filter.Status);
}

if (filter.EnhetId != null)
{
    var enhetId = filter.EnhetId.Värde;
    query = query.Where(ä => ä.EnhetId == enhetId);
}

if (filter.InkomstdatumFrån != null)
{
    query = query.Where(ä => ä.Inkomstdatum >= filter.InkomstdatumFrån);
}

return await query
    .OrderByDescending(ä => ä.Inkomstdatum)
    .ThenBy(ä => ä.Id)
    .Select(ä => new Ärendesammanfattning
    {
        Id = new ÄrendeId(ä.Id),
        Diarienummer = new Diarienummer(ä.Diarienummer),
        Inkomstdatum = ä.Inkomstdatum
    })
    .ToListAsync(cancellationToken);
```

### EF-06 · Låt frågans innebörd avgöra hur en träff väljs

| Avsikt | Val |
|---|---|
| Högst en träff är giltig och dubbletter ska upptäckas | `SingleOrDefaultAsync` |
| Flera träffar är tillåtna och en viss träff ska väljas först | Ange en entydig sortering och använd `FirstOrDefaultAsync`. |
| Slå upp en primärnyckel och återanvänd gärna en entitet som kontexten redan spårar | Använd EF:s [FindAsync](https://learn.microsoft.com/en-us/ef/core/change-tracking/entity-entries#find-and-findasync). |

Repositoryts metodnamn `FindÄrendeByIdAsync` anger hur en utebliven träff hanteras enligt DB-08. Namnet förpliktar inte till att använda EF:s `FindAsync`. Exemplet i EF-03 visar hur samma kontrakt fungerar med `AsNoTracking` och `SingleOrDefaultAsync`.

### EF-07 · Uppdatera med en komplett mappad entitet

Vid en heluppdatering, använd en separat statisk mapper för att skapa en komplett entitet med befintligt ID och samtliga uppdateringsbara värden. Använd `Update` och spara utan att först läsa in samma entitet igen i repositoryt. Kontrollera att kontexten inte redan spårar en annan instans med samma nyckel.

Exemplet gäller en uppdatering utan relaterade objekt i den mappade entiteten.

```csharp
await using var context = await contextFactory.CreateDbContextAsync(cancellationToken);

var entity = BookingMapper.ToEntity(booking);

context.Bookings.Update(entity);

await context.SaveChangesAsync(cancellationToken);
```

### EF-08 · Gör uppdateringens omfattning tydlig i kontraktet

Skilj på hämtning av grundmodellen, hämtning av detaljer och skrivning. I följande utdrag ur `IÄrendeRepository` kan kompilatorn förhindra att någon skickar in hela detaljvyn till `UpdateÄrendeAsync`.

```csharp
Task<Ärende> GetÄrendeByIdAsync(ÄrendeId id, CancellationToken cancellationToken);

Task<Ärendedetaljer> GetÄrendedetaljerByIdAsync(
    ÄrendeId id,
    CancellationToken cancellationToken);

Task UpdateÄrendeAsync(
    Ärende ärende,
    CancellationToken cancellationToken);

Task CreateAnteckningAsync(
    ÄrendeId ärendeId,
    Anteckning anteckning,
    CancellationToken cancellationToken);
```

En statusändring från detaljvyn kan göras på följande sätt.

```csharp
var uppdateratÄrende = detaljer.Ärende with
{
    Status = ÄrendeStatus.Pågående
};

await _ärendeRepository.UpdateÄrendeAsync(uppdateratÄrende, cancellationToken);
```

Mappa bara ärendets egna uppgifter och de relationer som faktiskt ska sparas tillsammans. En statusändring ska lämna även nytillkomna anteckningar och bilagor orörda. Ett bra integrationstest är att läsa detaljvyn, lägga till en anteckning genom ett annat anrop och sedan spara status från den äldre vyn. Kontrollera att anteckningen finns kvar oförändrad.

När verksamheten i stället anger att en samling ersätts i sin helhet ska repositoryt synkronisera både tillägg och borttagningar. En tom samling betyder då att urvalet ska tömmas. [EF Core Update](https://learn.microsoft.com/en-us/ef/core/change-tracking/explicit-tracking) kan markera anslutna objekt för ändring eller tillägg. [Synkronisering av borttagningar](https://learn.microsoft.com/en-us/ef/core/saving/disconnected-entities#handling-deletes) kräver separat hantering.

### EF-09 · Kombinera attribut och Fluent API

Sätt enkla kolumnregler på databasentiteten med attribut. Lägg mer avancerade relationer och konfiguration i separata klasser som implementerar `IEntityTypeConfiguration<T>`. Gör viktiga begränsningar och avvikelser från konventionerna tydliga. Undvik att upprepa samma regel på två ställen.

Registrera varje konfiguration explicit i `OnModelCreating`.

```csharp
protected override void OnModelCreating(ModelBuilder modelBuilder)
{
    base.OnModelCreating(modelBuilder);

    modelBuilder.ApplyConfiguration(new ÄrendeConfiguration());
    modelBuilder.ApplyConfiguration(new AnteckningConfiguration());
}
```

### EF-10 · Använd direkt SQL vid konstaterade prestandaproblem

Utgå från LINQ i EF-baserade projekt. När ett konkret prestandaproblem har konstaterats kan direkt SQL användas i repositoryt. Jämför resultat och prestanda för det aktuella användningsfallet så att det framgår vad bytet ger.

## 18. Arkitektur, lager och projektstruktur

### ARK-01 · Börja med lager och inför projektgränser när de fyller ett syfte

Utgå från en lagerindelad lösning. Dela upp den ytterligare när ett konkret behov motiverar det. Ett sådant behov är att presentationskoden bara får nå lagrade uppgifter genom applikationstjänsterna.

Följ organisationens och kodbasens namnkonventioner. I ett nytt projekt är utgångspunkten organisationsprefix följt av system och lager, exempelvis `Organisation.Exempel.Application`. I tabellen är prefixet utelämnat för läsbarhet. Projektnamnen visar en möjlig tillämpning av besluten.

| Projekt | Ansvar | Direkta projektreferenser i exemplet |
|---|---|---|
| `Domain` | Domänmodeller, värdeobjekt och verksamhetsregler | Inga |
| `Application.Abstractions` | Tjänsteinterface och de in- och utdata presentationen behöver | `Domain` |
| `Application` | Applikationstjänster samt interface för repositories och applikationsspecifika integrationstjänster | `Application.Abstractions`, `Domain`, vid direkt användning även API-klientens publika kontrakt |
| `Persistence` | EF, databasentiteter, mappning och repositoryimplementationer | `Application`, `Domain` |
| `Infrastructure` | Applikationsspecifika integrationer och tekniska tjänster | `Application`, vid behov `Domain` och de klienter som används |
| `Presentation` | Vyer, komponenter och presentationslogik | `Application.Abstractions`, `Domain` när dess typer används |
| `Web` | Starta applikationen och koppla ihop modulerna | `Presentation`, `Application`, `Persistence` och vid behov `Infrastructure` |
| `Contracts` | Fristående API-kontrakt när ett sådant API finns | Inga beroenden till domän- eller applikationslagret |
| `Client` | Fristående API-klient, klientinterface och klientens undantag | API:ets `Contracts` om det distribueras separat |

### ARK-02 · Låt presentationen gå genom applikationstjänsterna

Även enkla läsningar går via tjänsternas interface. Lägg `IÄrendeService` i ett projekt som presentationen får referera till. Håll `IÄrendeRepository` och andra beroenden som tjänsterna själva behöver i `Application`. Undvik både direkta och indirekta projektreferenser från presentationen till det projektet.

I en serverapplikation kan uppstartsprojektet behöva referera till implementationernas projekt för registrering enligt DI-07. Lägg därför komponenterna i `Presentation` och låt `Web` referera till `Presentation`. Om komponenterna ligger i samma projekt som uppstartskoden får de också tillgång till uppstartsprojektets referenser.

```csharp
// Tillåtet i Presentation
var ärende = await _ärendeService.GetÄrendeByIdAsync(ärendeId, cancellationToken);
```

### ARK-03 · Upprätthåll gränser med projektberoenden och åtkomstmodifierare

Använd projektreferenser för att styra vilka publika kontrakt ett projekt kan nå. Håll implementationer `internal` enligt DI-07. Det räcker inte att göra repositoryklassen intern om presentationen fortfarande kan referera till dess publika interface. Inför inga arkitekturtester eller egna analysverktyg som standardkrav.

Kontrollera särskilt vad en ny projektreferens gör åtkomligt. Kompilatorn kan hindra ett otillåtet typberoende så länge projektstrukturen upprätthåller gränsen.

### ARK-04 · Håll anrop mellan applikationstjänster få och riktade

Låt en applikationstjänst anropa en annan när det finns ett tydligt behov och beroendet går i en riktning. Undvik cirkulära beroenden. Om flera tjänster återkommande behöver anropa varandra, granska först vem som ska äga det gemensamma ansvaret.

### ARK-05 · Placera gemensamma typer hos den som äger begreppet

Lägg exempelvis `Datumintervall` i `Domain` när det är ett verksamhetsbegrepp. Lägg `Pagination` och `SearchResult<T>` med de tjänstekontrakt som använder dem. Extrahera ett fokuserat bibliotek när det finns ett faktiskt återanvändningsbehov.

## 19. Designmönster

### MÖN-01 · Börja enkelt och överväg mönster när de löser ett problem

Utgå från den enklaste implementation som gör flödet lätt att följa. Överväg designmönster redan när ett komplext problem analyseras, särskilt vid arkitekturgränser och för gemensamma tekniska beteenden. Introducera ett mönster när nyttan motiverar den extra strukturen.

En bra motivering beskriver vilket konkret problem som blir enklare att hantera och vad den som ska förstå eller ändra koden behöver sätta sig in i.

### MÖN-02 · Samla läsning och skrivning tills de behöver skiljas åt

Börja med ett sammanhängande tjänsteinterface per verksamhetsområde. Behåll läsande och skrivande metoder tillsammans så länge det fungerar väl. Vid ett tydligt behov kan de delas upp i separata läs- och skrivtjänster eller i specifika kommandon, frågor och hanterare. En särskild läsmodell som `Ärendedetaljer` enligt DOM-02 motiverar inte i sig en fullständig CQRS-struktur.

### MÖN-03 · Anropa tjänster direkt

Anropa det namngivna tjänsteinterfacet så att läsaren kan följa anropet från användningsfallet till implementationen. Undvik att rutinmässigt skicka interna anrop via en mediator.

```csharp
await _ärendeService.AvslutaÄrendeAsync(
    ärendeId,
    användareId,
    cancellationToken);
```

### MÖN-04 · Välj strategi efter variationens komplexitet

En enkel `switch` med tydligt namngivna metoder kan räcka för att välja beräkning efter ärendetyp. Överväg separata strategier när beräkningarna exempelvis utvecklas oberoende, har olika beroenden eller blir svåra att överblicka tillsammans. Använd Strategy när det gör variationen enklare att hantera.

### MÖN-05 · Låt leveranskraven styra hur efterföljande arbete utförs

Visa vanliga steg i ett användningsfall som explicita anrop. När arbete måste kunna fortsätta efter ett avbrott, överväg beständiga meddelanden eller bakgrundsjobb enligt ASYNC-05. Skilj på att ett internt tjänsteanrop ska vara lätt att följa och att ett annat system kan behöva få information asynkront.

**Projektkontext, 15 december 2026.** En meddelandeförmedlare planeras i den aktuella arbetsmiljön. Kafka är ett exempel och produktvalet är öppet. Hangfire förekommer i flera befintliga projekt. Håll en neutral inställning till Hangfire och använd det när det finns ett tydligt behov. Inget av verktygen är ett generellt teknikval för nya projekt.

### MÖN-06 · Skapa objekt direkt tills skapandet har ett eget ansvar

Använd konstruktorn eller en objektinitierare som utgångspunkt. Överväg en factory när skapandet har tillräckligt mycket egen logik, exempelvis när en återkommande kombination av regler avgör vilka startvärden som är giltiga. Behåll enkel initiering nära användningen.

## 20. API-design och kontrakt

### API-01 · Använd tunna controllers

Använd ASP.NET Core MVC med `[ApiController]`. Låt controllern hantera HTTP-kontraktet, mappa indata och resultat samt anropa applikationstjänsten. Låt tjänsten ansvara för användningsfallet och kontrollera aktuella verksamhetsregler.

### API-02 · Utgå från resurser och motivera särskilda operationer

Utforma i första hand API:et kring resurser. Om avslut av ett ärende kan beskrivas fullt ut som en ändring av resursen kan anropet exempelvis se ut så här.

```http
PATCH /api/arenden/123
Content-Type: application/json

{ "status": "Avslutat" }
```

Exemplet illustrerar resursvalet. Formatet för partiella uppdateringar bestäms i respektive API. En ändring till `Avslutat` kan internt anropa `AvslutaÄrendeAsync` med alla kontroller som hör till avslutet. Undvik att kopiera inkommande status direkt till en databasentitet.

Överväg en särskild endpoint som `POST /api/arenden/123/avsluta` när operationen har egna behov som är svåra att uttrycka som en resursändring. Ett exempel är ett avslut som kräver ett särskilt beslutsunderlag och ger ett eget kvitto.

### API-03 · Ge indata och svar separata kontrakt

Definiera egna typer för skapande, uppdatering och svar. Ge särskilda verksamhetsoperationer egna indatatyper när de behöver det. Ett fält som klienten får läsa i svaret ska inte automatiskt bli skrivbart.

### API-04 · Gruppera kontrakt efter verksamhetsområde

Börja med en enkel struktur i det fristående kontraktsprojektet enligt TYP-05. Inför undermappar när de underlättar navigeringen.

```text
Contracts/
└── Ärenden/
    ├── SkapaÄrendeRequest.cs
    ├── UppdateraÄrendeRequest.cs
    ├── ÄrendeDto.cs
    └── ÄrendeStatusDto.cs
```

### API-05 · Returnera resultatet direkt

Returnera exempelvis `ÄrendeDto` för ett uppslag och en samling för en enkel lista. Lägg till ett omslutande svarsobjekt när det finns metadata att förmedla, exempelvis ett paginerat resultat med totalt antal träffar.

### API-06 · Översätt ProblemDetails till specifika undantag i klienten

Använd `ProblemDetails` för felsvar. Ge fel som behöver särskiljas en stabil typidentifierare. Fältet `type` identifierar problemtypen enligt [RFC 9457, avsnitt 3.1.1](https://www.rfc-editor.org/rfc/rfc9457.html#section-3.1.1). Komplettera med typade detaljer när mottagaren behöver ytterligare information.

```json
{
  "type": "https://api.example.se/problems/arende-har-oppna-uppgifter",
  "title": "Ärendet har öppna uppgifter",
  "status": 409,
  "antalOppnaUppgifter": 2
}
```

Låt API-klienten tolka felkontraktet och kasta specifika undantag som klienten själv definierar. Klienten ska kunna göra det utan att referera till applikationens undantagshierarki eller domäntyper. Två svar med samma HTTP-status kan kräva olika hantering.

| HTTP-status | Sista delen av problemtypens URI | Exempel på klientens egna undantag |
|---|---|---|
| 409 | `arende-har-oppna-uppgifter` | `new Client.ÄrendeHarÖppnaUppgifterException(2)` |
| 409 | `arende-redan-avslutat` | `new Client.ÄrendeRedanAvslutatException(123)` |

Tabellen förkortar identifierarna för läsbarhet. Jämför hela typidentifieraren i klienten. Övrig kod följer FEL-01 och FEL-02 och väljer hantering utifrån undantagstypen. Presentationslagret kan använda `AntalÖppnaUppgifter` för att formulera en egen text. Undvik att tolka `title`, `detail` eller `Exception.Message` för att avgöra vad som hänt.

### API-07 · Skriv typade klienter med HttpClient

Implementera klienten för hand med en injicerad `HttpClient`. Gör anropet och tolkningen av svaret lätta att följa i varje metod. Samla oberoende tekniska uppgifter som headers och loggning enligt DRY-06.

### API-08 · Anpassa distributionen till konsumentens behov

När vi utvecklar både producent och konsument kan vi dela ett fristående kontraktsprojekt eller kontraktspaket med konsumenter som vill skriva klienten själva. Erbjud ett klientpaket med färdig implementation, kontrakt och undantag när konsumenten föredrar det.

### API-09 · Börja med explicit felhantering per operation

Tolka verksamhetsfelen direkt i klientmetoden. Då syns det exempelvis att en dokumenterad utebliven träff ger `null` i ett `Find`-anrop medan ett motsvarande `Get`-anrop förutsätter att objektet finns. Läs ett relevant felsvar innan `EnsureSuccessStatusCode()` kan kasta ett generellt undantag.

Om många undantag skymmer anropets flöde eller flera operationer tolkar samma fel på samma sätt, överväg att samla översättningen. Bedöm placeringen utifrån vilka delar som kräver kunskap om den specifika operationen.

### API-10 · Bevara information om okända problemtyper

När API:et returnerar en okänd problemtyp, kasta ett specifikt integrationsundantag. Bevara HTTP-status och problemtyp för diagnostik. Enbart statuskoden `409` räcker exempelvis inte för att avgöra om ett ärende redan är avslutat.

```csharp
throw new UnexpectedApiResponseException(response.StatusCode, problem.Type);
```

### API-11 · Håll API-klienten fristående och låt anroparen mappa i båda riktningarna

API-klienten ska kunna byggas och användas utan konsumentens applikationskod. Det gäller även när bara en applikation använder klienten. Definiera interfacet med API:ets request- och response-DTO:er samt kontraktets typer för exempelvis sökvägsparametrar. Klienten ansvarar för HTTP, serialisering, deserialisering och felöversättning enligt API-06 och API-09.

Exempel på klientens kontrakt för att skapa ett ärende.

```csharp
public interface IÄrendeKlient
{
    Task<ÄrendeDto> SkapaÄrendeAsync(
        SkapaÄrendeRequest request,
        CancellationToken cancellationToken);
}
```

Den som anropar klienten ansvarar för båda mappningarna. Här bygger anroparen en request-DTO från ett lokalt värdeobjekt och använder fältet som behövs ur svaret för att skapa ett lokalt ID.

```csharp
public async Task<ÄrendeId> SkapaÄrendeAsync(
    Personnummer personnummer,
    CancellationToken cancellationToken)
{
    var request = new SkapaÄrendeRequest { Personnummer = personnummer.Värde };

    var response = await _ärendeKlient.SkapaÄrendeAsync(
        request,
        cancellationToken);

    return new ÄrendeId(response.Id);
}
```

En enkel mappning kan stå direkt vid anropet. När mappningen behöver en egen metod eller klass hör även den hemma på anroparens sida. För ett uppslag med ID i sökvägen kan anroparen skicka `ärendeId.Värde` direkt, som ett heltal i [det körbara exemplet](ApiKlientExempel.cs).

## 21. Blazor och Razor-komponenter

**Var konsekvent mellan liknande komponenter.** Utgå från hur motsvarande sida eller komponent är byggd i projektet. Välj samma lösning för samma behov. Låt ett konkret skäl, exempelvis ett annat ansvar för tillstånd eller en annan livslängd, motivera en avvikelse.

### BLZ-01 · Anpassa filindelningen efter komponentens storlek

I en liten komponent, samla markup och C# i samma `.razor`-fil med ett `@code`-block. Flytta C# till code-behind när uppdelningen underlättar läsningen. Lägg till en separat ViewModel när presentationstillståndet och logiken motiverar det enligt BLZ-07. En lång fil med enkel markup kan klara sig utan en ViewModel. Här är en `partial`-klass för code-behind ett motiverat undantag från den allmänna preferensen att undvika sådana klasser.

| Exempelfil | Ansvar |
|---|---|
| `ÄrendedetaljerPage.razor` | Markup, bindning och koppling till händelser |
| `ÄrendedetaljerPage.razor.cs` | Komponentparametrar, Blazors livscykel och kontakt med andra komponenter |
| `ÄrendedetaljerViewModel.cs` | Sidans presentationstillstånd och beräknade visningsvärden |

Verksamhetsregler följer samma ansvarsfördelning som i resten av applikationen.

### BLZ-02 · Dela upp när en del får ett tydligt ansvar

Överväg en egen komponent när sidan blir svår att överblicka, ett avsnitt har ett sammanhållet ansvar, det behöver eget tillstånd eller det finns ett återanvändningsbehov. En enda av dessa anledningar kan räcka. Bedöm om uppdelningen gör det lättare att följa en användarhandling genom koden.

### BLZ-03 · Låt komponentens ansvar styra vem som hämtar data

En ren visningskomponent får data från sin förälder. En självständig funktion, exempelvis ett avsnitt där användaren hanterar anteckningar, kan själv hämta och uppdatera uppgifterna via en applikationstjänst. Om föräldern redan har uppgifterna i en läsmodell, överväg att skicka med dem för att undvika dubbla uppslag.

### BLZ-04 · Välj parametrar utifrån informationsbehovet

Skicka enskilda värden när komponenten behöver få uppgifter. Skicka ett sammanhängande objekt när flera av dess egenskaper används. Inför en särskild presentationsmodell när vyn behöver en egen struktur eller tolkning av informationen.

### BLZ-05 · Skilj på att välja och att genomföra

En generell väljare meddelar föräldern vilket alternativ användaren valde. Föräldern avgör vad valet ska leda till. En självständig verksamhetskomponent kan själv anropa tjänsten och meddela föräldern när åtgärden har lyckats.

```razor
<HandläggareSelect Handläggare="_handläggare"
                   OnHandläggareVald="TilldelaHandläggareAsync" />
```

I en annan vy kan hela tilldelningen vara en självständig funktion.

```razor
<TilldelaHandläggareComponent ÄrendeId="_ärende.Id"
                              OnTilldelad="LoadÄrendeAsync" />
```

Bestäm vem som uppdaterar de uppgifter som visas efter en ändring. Om både föräldern och barnet visar aktuell handläggare behöver de få samma resultat.

### BLZ-06 · Ange komponentens roll med ett engelskt suffix

Behåll verksamhetsbegreppet på kodbasens språk enligt NAM-01. Använd följande namn som utgångspunkt.

| Roll | Exempel |
|---|---|
| Sida | `ÄrendedetaljerPage` |
| Visningskomponent | `KontaktuppgifterComponent` |
| Formulär | `ÄrendeForm` |
| Dialog | `AvslutaÄrendeModal` |
| Tabell | `ÄrendeTable` |
| Väljare | `HandläggareSelect` |

### BLZ-07 · Börja med en passiv ViewModel

När en ViewModel behövs, låt den i första hand innehålla lokalt presentationstillstånd och beräknade visningsvärden. Låt komponenten styra flödet och anropa applikationstjänsterna. Lokalt tillstånd som komponenten själv äger får vara muterbart. Håll domänmodeller och delade objekt utanför den mutationen.

Övergå till en aktiv ViewModel när presentationslogiken blir så omfattande att den vinner på att hanteras och testas separat. Den kan då hålla ihop exempelvis laddning, sparande och hur dessa påverkar vilka åtgärder som är tillgängliga. Behåll Blazors livscykel och komponentkommunikation i komponenten. Ge varje tillstånd en ägare så att exempelvis `IsLoading` bara underhålls på ett ställe.

### BLZ-08 · Låt komponentlokalt tillstånd följa komponentens livstid

Skapa en passiv modell direkt i komponenten.

```csharp
private readonly ÄrendedetaljerViewModel _model = new();
```

För en aktiv modell kan komponenten skapa instansen med sina injicerade beroenden eller få en egen instans via `Transient`. Följ samma strategi som i jämförbara komponenter. Klargör vem som ansvarar för att frigöra resurser om modellen är `IDisposable` eller `IAsyncDisposable`.

Undvik att injicera en vanlig `Scoped`-registrering för tillstånd som ska vara unikt per komponent. I interaktiv Blazor Server kan samma instans delas under en hel circuit. I Blazor WebAssembly delas den normalt inom klientapplikationen. Även en injicerad transient instans som behöver frigöras kan hållas kvar av DI-containern. Se [Microsofts dokumentation om livslängder i Blazor](https://learn.microsoft.com/en-us/aspnet/core/blazor/fundamentals/dependency-injection?view=aspnetcore-10.0).

### BLZ-09 · Härled enkla laddningstillstånd

För en enkel vy räcker ofta `_isLoading`, resultatet och ett eventuellt felmeddelande. Visa i tur och ordning laddning, fel, utebliven träff eller resultat. Visa utebliven träff först när uppslaget är klart. Undvik en separat `_hasError` om felmeddelandet redan förmedlar samma information.

Använd en enum som `LoadState` när flera ömsesidigt uteslutande tillstånd eller komplicerade övergångar gör flödet svårt att följa. Låt enumvärdet styra vilket läge som visas, utan parallella flaggor för samma läge.

### BLZ-10 · Ladda om när relevanta indata ändras

| Behov | Val |
|---|---|
| Uppgifterna är oberoende av parametrar som kan ändras under komponentens livstid | Ladda i `OnInitializedAsync`. |
| Samma komponent kan få ett nytt ärende-ID eller andra nya sökvillkor | Jämför relevanta värden i `OnParametersSetAsync` och ladda när de ändras. |
| Byte av identitet ska även återställa komponentens lokala tillstånd | Använd exempelvis `<ÄrendedetaljerComponent @key="_ärendeId" ÄrendeId="_ärendeId" />`. |

Blazor kan anropa `OnParametersSetAsync` även när relevanta värden är oförändrade. Skilj på en sådan parameteruppdatering och en uttrycklig omladdning efter exempelvis sparande eller ett misslyckat försök. Se [Blazors komponentlivscykel](https://learn.microsoft.com/en-us/aspnet/core/blazor/components/lifecycle?view=aspnetcore-10.0).

### BLZ-11 · Skydda vyn mot inaktuella svar

När flera laddningar av samma vy kan överlappa, kombinera avbrott med en kontroll av vilken laddning som är aktuell. Låt enkla vyer där anropen aldrig överlappar slippa denna extra hantering.

1. Ge den nya laddningen en egen identitet, exempelvis ett löpnummer, och begär avbrott av föregående laddning.
2. Skicka med den nya laddningens `CancellationToken`. Lämna vyn i ett giltigt tillstånd innan arbetet inväntas.
3. Kontrollera efter väntan att laddningen fortfarande är aktuell innan den får ändra resultat, felmeddelande eller laddningsindikator. Gör samma kontroll vid fel och i `finally`.
4. När komponenten tas bort, markera pågående laddning som inaktuell och begär avbrott. Frigör resurserna för varje laddning när arbetet är klart.

**Kontrollfall.** Öppna ärende 123, byt till 456 och låt svaret för 123 komma sist. Vyn ska fortfarande visa 456. Låt sedan 123 misslyckas medan 456 laddas. Det gamla felet ska varken visas eller släcka laddningsindikatorn för 456. Prova även 123 → 456 → 123 för att säkerställa att två uppslag på samma ID hålls isär. Se [Blazors synkroniseringskontext](https://learn.microsoft.com/en-us/aspnet/core/blazor/components/synchronization-context?view=aspnetcore-10.0).

## 22. Formulär, validering och sparning i Blazor

### FORM-01 · Ge formuläret en egen muterbar modell

Bind redigerbara fält till en separat formulärmodell som ägs av den som håller i redigeringen. Den ska kunna innehålla ofullständig inmatning, exempelvis ett halvskrivet personnummer. Originalet ska vara oförändrat medan användaren arbetar. Håll formulärmodellen separat även när den för stunden har samma fält som applikationstjänstens indata.

### FORM-02 · Mappa vid redigeringens början och vid sparning

Skriv enkla mappningar där de används. Vid omfattande eller återkommande mappningar, samla dem i en separat statisk klass, exempelvis `ÄrendeFormMapper`. Skapa en ny modell när en redigering börjar. Bevara användarens pågående inmatning när komponenten renderas om.

```csharp
_model = new ÄrendeFormModel
{
    Rubrik = ärende.Rubrik,
    Beskrivning = ärende.Beskrivning
};
```

Bygg applikationstjänstens indata från de validerade fälten vid sparning.

```csharp
var ändring = new ÄndraÄrende
{
    Rubrik = _model.Rubrik,
    Beskrivning = _model.Beskrivning
};

await ÄrendeService.UppdateraÄrendeAsync(_ärendeId, ändring);
```

### FORM-03 · Välj bindning efter vad en ändring ska göra

| Behov | Val |
|---|---|
| Uppdatera ett vanligt fält | `@bind-Value="_model.Rubrik"` |
| Utför arbete efter uppdateringen, exempelvis ladda verksamheter efter kommunval | `@bind-Value="_model.KommunId"` med `@bind-Value:after="LoadVerksamheterAsync"` |
| Kontrollera eller bearbeta värdet innan det godtas | Hantera ändringen explicit med `Value`, `ValueChanged` och vid behov `ValueExpression`. |

### FORM-04 · Följ projektets valideringsmönster

Använd i första hand DataAnnotations för enskilda fält och `IValidatableObject` för samband mellan fält. **I projekt där FluentValidation redan används, följ projektets befintliga sätt att definiera och koppla in validatorer.** Håll samma regel samlad på ett ställe inom formuläret. Serverns ansvar för indata och aktuella verksamhetsregler kvarstår enligt FEL-05.

```csharp
public sealed class ÄrendeFormModel : IValidatableObject
{
    [Required(ErrorMessage = "Ange en rubrik.")]
    public string Rubrik { get; set; } = string.Empty;

    public string? Beskrivning { get; set; }

    public DateOnly? Startdatum { get; set; }
    public DateOnly? Slutdatum { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (Slutdatum < Startdatum)
        {
            yield return new ValidationResult(
                "Slutdatum får inte föregå startdatum.",
                [nameof(Slutdatum)]);
        }
    }
}
```

### FORM-05 · Visa felet där användaren kan rätta det

Visa fältfel vid respektive fält. Lägg i större formulär även till en sammanfattning med länkar till berörda fält. Visa verksamhetsfel som saknar ett naturligt fält gemensamt för formuläret.

### FORM-06 · Anpassa valideringen till användarens arbete

I interaktiva formulär, validera ett redigerat fält när användaren lämnar det och hela formuläret vid sparförsök. Vänta med att visa fel för orörda fält tills användaren försöker spara. Uppdatera redan visade fel under rättning när det hjälper användaren.

Skilj på fältvalidering och validering av hela modellen. Blazors [DataAnnotations-integration i .NET 10](https://github.com/dotnet/aspnetcore/blob/v10.0.0/src/Components/Forms/src/EditContextDataAnnotationsExtensions.cs#L90-L127) validerar en enskild property vid en fältändring. Om slutdatum redan har fått ett fel på grund av startdatum, kontrollera även vad som händer när användaren ändrar startdatum. När felet ska uppdateras direkt behöver formuläret uttryckligen ompröva sambandet och uppdatera det berörda meddelandet.

### FORM-07 · Låt användaren försöka spara och visa vad som behöver rättas

Håll Spara tillgänglig vid indatafel. Låt valideringen stoppa anropet till applikationstjänsten och visa felen. Inaktivera Spara när sparning pågår eller när användaren saknar möjlighet att utföra åtgärden. Låt `CanRedigera` uttrycka om redigering är tillåten oberoende av fältens giltighet.

```razor
<EditForm Model="_model" OnValidSubmit="SparaAsync">
    <DataAnnotationsValidator />

    <label for="rubrik">Rubrik</label>
    <InputText id="rubrik" @bind-Value="_model.Rubrik" />
    <ValidationMessage For="() => _model.Rubrik" />

    <button type="submit" disabled="@(_isSaving || !CanRedigera)">
        Spara
    </button>
</EditForm>
```

Exemplet visar ett fält i ett interaktivt formulär med DataAnnotations. Använd projektets valideringskomponent när det har en befintlig integration med FluentValidation.

### FORM-08 · Upptäck osparade ändringar med EditContext

Använd formulärets `EditContext` som utgångspunkt när det räcker att veta om ett fält har ändrats.

```csharp
private bool HasUnsavedChanges => _editContext.IsModified();
```

Ett fält kan fortfarande vara markerat som ändrat när användaren har skrivit tillbaka ursprungsvärdet. Om användaren i det fallet ska kunna lämna formuläret utan varning, jämför de relevanta värdena med en separat kopia av utgångsläget. Använd värdelikhet för records när den motsvarar den önskade jämförelsen. Kontrollera särskilt hur samlingar och nästlade objekt jämförs. Se [EditContext.IsModified](https://learn.microsoft.com/en-us/dotnet/api/microsoft.aspnetcore.components.forms.editcontext.ismodified?view=aspnetcore-10.0).

### FORM-09 · Skydda osparat arbete även vid navigering

Använd samma bedömning av osparade ändringar när användaren avbryter, byter ärende eller lämnar sidan. Avsluta direkt om det saknas ändringar. Be annars om bekräftelse innan redigeringen förkastas. Skydda även navigering ut ur applikationen så långt webbläsaren tillåter.

Om användaren väljer att fortsätta redigera ska inmatningen vara kvar. När användaren bekräftar att ändringarna får förkastas, släpp formulärmodellen och utgå från sparade värden nästa gång redigeringen öppnas.

### FORM-10 · Skydda sparningen mot upprepade anrop

Inaktivera Spara enligt FORM-07 och kontrollera även `_isSaving` i metoden före första `await`. Återställ flaggan i `finally`. Följande utdrag visar skyddet kring själva skrivningen.

```csharp
private async Task SparaAsync()
{
    if (_isSaving)
    {
        return;
    }

    _isSaving = true;

    try
    {
        var ändring = ÄrendeFormMapper.ToÄndraÄrende(_model);
        await ÄrendeService.UppdateraÄrendeAsync(_ärendeId, ändring);
    }
    finally
    {
        _isSaving = false;
    }
}
```

När en upprepning kan få betydande konsekvenser, exempelvis skapa dubbla ärenden eller registrera ett beslut två gånger, inför även ett skydd på serversidan som passar operationen. Det är en separat fråga från samtidig redigering enligt DB-07.

### FORM-11 · Skilj på att spara och att uppdatera vyn

Om användaren stannar på sidan, läs som utgångspunkt om uppgifterna efter sparning. Det är särskilt värdefullt när servern kan ha ändrat fler uppgifter än användaren redigerade. Använd i stället svaret direkt när tjänsten naturligt returnerar hela det uppdaterade resultat som vyn behöver. Uppdatera en lokal kopia för hand bara vid enkla ändringar där utfallet är helt känt.

| Utfall | Återkoppling och nästa åtgärd |
|---|---|
| Sparningen avvisades | Behåll inmatningen och visa vad som behöver rättas. |
| Sparningen bekräftades och vyn är uppdaterad | Använd det sparade resultatet som nytt utgångsläge för fortsatt redigering. |
| Sparningen bekräftades men omladdningen misslyckades | Visa exempelvis ”Ärendet har sparats, men uppgifterna kunde inte hämtas. Försök läsa in dem igen.” Låt ett nytt försök enbart upprepa läsningen. |

Markera bekräftat sparade ändringar som sparade även om omladdningen misslyckas. Bevara eventuella nyare ändringar som användaren gjort under tiden. Om det är oklart om skrivningen nådde servern, beskriv osäkerheten och kontrollera utfallet innan en upprepning som kan ge dubbletter.

### FORM-12 · Välj dialog efter innehållet

Använd en gemensam dialogtjänst för enkla bekräftelser. Behåll beslutet och den efterföljande åtgärden synliga i samma metod.

```csharp
if (HasUnsavedChanges)
{
    var bekräftat = await DialogService.ConfirmAsync(
        "Avbryt redigeringen?",
        "Dina osparade ändringar kommer att gå förlorade.");

    if (!bekräftat)
    {
        return;
    }
}

_isEditing = false;
```

Ge dialoger med egna formulär, eget tillstånd eller mer omfattande innehåll en separat komponent. Deklarera den i vyn eller öppna den via dialogtjänsten enligt projektets befintliga mönster.

### FORM-13 · Anpassa återkopplingen till vad användaren behöver se

| Situation | Återkoppling |
|---|---|
| Resultatet hör till ett visst formulär | Visa beskedet vid formuläret. |
| Användaren byter sida eller komponent efter åtgärden | Använd en gemensam notifiering som når den nya vyn. |
| Resultatet framgår redan tydligt, exempelvis en ny anteckning i listan | Utelämna överflödig återkoppling. |
| Användaren behöver kunna återvända till ett viktigt besked | Gör informationen bestående och möjlig att läsa i efterhand. |

## 23. Razor-markup, CSS och återanvändbara komponenter

### UI-01 · Formatera parametrar konsekvent

Skriv korta taggar på en rad. När anropet blir svåröverskådligt, lägg samtliga parametrar på egna rader med ett indrag. Låt taggens avslutning stå på samma rad som den sista parametern.

```razor
<KontaktuppgifterComponent Person="_person" />

<ÄrendeTable
    Ärenden="_ärenden"
    IsLoading="_isLoading"
    OnSelected="ÖppnaÄrendeAsync" />
```

Komponentnamn och parametrar i exemplen illustrerar utformningen. Följ projektets komponentbibliotek och namnkonventioner.

### UI-02 · Kombinera semantisk HTML med projektets komponentbibliotek

Använd semantisk HTML för exempelvis avsnitt, rubriker och stycken. Använd bibliotekets komponenter för kontroller, formulär, dialoger och andra delar som behöver ett gemensamt utseende eller beteende. Skapa egna komponenter ovanpå biblioteket när de tillför något konkret, exempelvis ett gemensamt tillgänglighetsbeteende enligt UI-05. Undvik att rutinmässigt kapsla in varje bibliotekskomponent.

### UI-03 · Placera CSS där den hör hemma

| Behov | Placering |
|---|---|
| Färger, typografi, övergripande layout och återkommande visuella mönster | Gemensamma stilmallar |
| Regler som bara hör till en komponent | CSS isolation, exempelvis `ÄrendeTable.razor.css` |
| En enkel justering som projektet redan har en lämplig utility-klass för | Använd den befintliga klassen när det förenklar markupen |
| Ett värde som behöver beräknas vid körning | Överväg inline CSS om det behövs |

Skapa en komponentspecifik stilmall först när den innehåller egna regler.

### UI-04 · Behåll tabellens innehåll synligt i vyn

Skriv små och specialiserade tabeller direkt i HTML. När flera tabeller delar beteenden som laddning, tomt resultat och paginering, föredra en gemensam komponent med mallar för kolumnrubriker och rader. Använd gärna deklarativa kolumner när befintligt komponentbibliotek har bra stöd för dem. Undvik som standard att generera hela tabellen från modellens metadata.

```razor
<DataTable Items="_ärenden">
    <HeaderTemplate>
        <th scope="col">Diarienummer</th>
        <th scope="col">Status</th>
    </HeaderTemplate>
    <RowTemplate Context="ärende">
        <td>@ärende.Diarienummer</td>
        <td>@ärende.Status</td>
    </RowTemplate>
</DataTable>
```

I exemplet äger `DataTable` tabellens och radernas struktur. Vyn visar vilka fält som hör ihop med respektive rubrik.

### UI-05 · Samla återkommande ansvar för formulärfält

Föredra kompletta fältkomponenter för vanlig inmatning. Låt komponenten hålla ihop etikett, unikt ID, inmatningskontroll, felmeddelande, tillgänglighetsattribut och gemensam styling. Följ projektets valideringsmönster enligt FORM-04.

```razor
<TextField Label="Rubrik" @bind-Value="_model.Rubrik" />
<DateField Label="Startdatum" @bind-Value="_model.Startdatum" />
```

För specialfall kan en gemensam komponent för layout och etikett räcka. Skriv ut hela fältet i markup när det gör beteendet tydligare. Kontrollera även då att etikett och felmeddelande hör till rätt kontroll. Behåll valet av fält och deras ordning synligt i formuläret.

### UI-06 · Hantera variation med komposition och specialisering

När en gemensam komponent får många booleska parametrar, granska vad som varierar innan du utökar den.

- Om innehållet varierar, låt vyn sätta samman exempelvis verktygsrad, kolumner och sidfot.
- Om flera vyer behöver en sammanhängande funktion med egna regler, överväg en specialiserad komponent som `SökresultatTable`.
- Om inställningarna bildar en naturlig helhet, samla dem i ett konfigurationsobjekt. Paginering är ett exempel. Att enbart flytta en lång lista av oberoende flaggor till ett objekt lämnar alla kombinationer kvar att hantera.

## 24. Teststrategi och ambitionsnivå

### TEST-01 · Utgå från verksamhetsbeteenden och komplettera efter risk

Testa det normala utfallet, relevanta verksamhetshinder och vilka sidoeffekter som får uppstå. Väg sedan in konsekvenserna av fel, logikens komplexitet, hur ofta koden ändras och vilka fel som har förekommit. Använd samma bedömning för tekniska egenskaper som avbrott och felhantering.

För avslut av ärenden enligt FEL-05 är följande scenarier en lämplig grund.

| Förutsättning | Beteende att skydda |
|---|---|
| Ett öppet ärende med ansvarig handläggare | Rätt ärende avslutas av angiven användare. |
| Ärendet är redan avslutat | Anropet ger `ÄrendeRedanAvslutatException` och inget nytt avslut registreras. |
| Ett öppet ärende saknar ansvarig handläggare | Anropet ger `ÄrendeSaknarHandläggareException` och ärendet förblir öppet. |

Om verksamheten kräver att ett visst hinder alltid rapporteras först när flera gäller samtidigt, lägg till ett scenario för den kombinationen.

### TEST-02 · Låt enkla vidarebefordrande metoder täckas av sitt sammanhang

Avstå normalt från ett separat enhetstest för en metod som bara skickar samma argument vidare och returnerar resultatet. När kopplingen mellan lagren behöver verifieras, testa den genom ett integrationstest eller ett större användningsfall. Om metoden får en egen regel, exempelvis att en utebliven träff ska översättas till ett specifikt undantag, bedöm det beteendet för sig.

### TEST-03 · Isolera det som stör scenariot

Använd riktiga implementationer för enkel, deterministisk logik som hör till scenariot, exempelvis värdeobjekt, beräkningar och mappning. En enhet kan bestå av flera samarbetande klasser. Använd testdubblar för beroenden som annars gör förutsättningarna svåra att styra eller förstå. Bedöm även andra tjänster utifrån deras faktiska ansvar.

I ett enhetstest för att avsluta ett ärende kan ett testrepository lämna tillbaka ett riktigt ärende. Då prövas ärendets regler samtidigt som testet styr utgångsläget utan en databas. När själva datalagringen är det som behöver verifieras, välj ett integrationstest.

### TEST-04 · Verifiera det observerbara resultatet

Kontrollera relevanta returvärden, tillståndsförändringar, undantagstyper och sidoeffekter. Verifiera antal anrop och anropsordning när de har betydelse för kravet. I exemplet ovan är det viktigt att ett nekat avslut aldrig sparas. Hur många uppslag tjänsten gjorde för att fatta beslutet kan normalt ändras utan att testet behöver skrivas om.

Undvik rutinmässiga kontroller av alla interna anrop och generella krav på att inga andra anrop får förekomma. Fråga vid granskning om en omstrukturering som bevarar beteendet skulle få testet att falla.

### TEST-05 · Testa privata metoder genom det publika beteendet

Om en privat metod rymmer ett självständigt ansvar, exempelvis en omfattande beräkning av sista svarsdatum, överväg att flytta det ansvaret till en egen klass och testa beräkningen där. Behåll annars metoden privat. Undvik reflection och att vidga synligheten enbart för ett test.

För en avsiktligt intern implementation enligt DI-07 kan `InternalsVisibleTo` ge testprojektet tillgång till typen utan att den görs publik för applikationens övriga konsumenter.

### TEST-06 · Använd kodtäckning för att hitta förbisedda scenarier

Fokusera granskningen på nya och ändrade beteenden. Använd täckningsrapporter för att hitta kod som testerna inte kör och bedöm vilka fel som då kan passera oupptäckta. Kontrollera även att testerna skulle upptäcka felaktiga resultat i den kod de kör. Den personliga standarden anger ingen fast procentsats.

### TEST-07 · Ta ansvar för tester när du ändrar kod

1. Läs närliggande tester och följ projektets teststruktur, ramverk och konventioner.
2. Skriv eller anpassa relevanta tester för nya och ändrade beteenden enligt TEST-01 och TEST-02. Vid en buggfix, lägg till ett regressionstest när det är praktiskt möjligt.
3. Bedöm behov och underhållskostnad särskilt innan du inför ett nytt testramverk eller större testinfrastruktur.
4. Kör relevanta nya och befintliga tester enligt TEST-49. Följ gränsen för gemensamma miljöer i TEST-51 och redovisa vad som verifierades och vilka kontroller som eventuellt återstår.

## 25. Teststruktur, namngivning och läsbarhet

### TEST-08 · Välj xUnit för nya projekt

Använd xUnit när testramverk saknas och ett nytt ska väljas. Återanvänd det befintliga testramverket i ett etablerat projekt.

### TEST-09 · Följ projektets val av assertions

Använd FluentAssertions där projektet redan använder det. Använd annars testramverkets inbyggda assertions. Inför inget extra paket enbart för att ändra hur kontrollerna skrivs.

### TEST-10 · Namnge testet efter metod, scenario och förväntat resultat

Följ befintlig namnkonvention i projektet. När en sådan saknas, använd `Metod_Scenario_FörväntatResultat`. Behåll metodens namn inklusive `Async` och formulera scenariot och utfallet enligt kodbasens språk.

```text
AvslutaÄrendeAsync_ÖppetÄrendeMedHandläggare_RegistrerarAvslut
AvslutaÄrendeAsync_ÄrendeUtanHandläggare_NekarAvslut
AvslutaÄrendeAsync_RedanAvslutatÄrende_KastarÄrendeRedanAvslutatException
```

### TEST-11 · Separera förberedelse, anrop och kontroll med tomrader

Följ Arrange, Act, Assert. Skriv de tre delarna i läsordning med en tomrad mellan dem. Utelämna rutinmässiga kommentarer som bara namnger faserna.

### TEST-12 · Namnge objektet som testas efter dess roll

Använd `service` när det är uppenbart vilken tjänst som testas. När flera tjänster förekommer, särskilj dem med namn som `ärendeService` och `handläggareService`. Undvik förkortningen `sut`.

### TEST-13 · Börja med en testklass per produktionsklass

Börja exempelvis med `ÄrendeServiceTests.cs`. Dela upp när testklassen blir svår att överblicka. Gruppera efter metod, exempelvis `ÄrendeService/AvslutaÄrendeAsyncTests.cs`, eller efter verksamhetsfunktion, exempelvis `Ärenden/AvslutaÄrendeTests.cs`, när flera klasser samverkar. Undvik att sprida samma testklass över flera filer med `partial`.

### TEST-14 · Gör testets förutsättningar synliga

Skapa scenariospecifika testdata i testet. Vid enkel uppsättning kan även beroenden och objektet som testas skapas lokalt. Flytta gemensam konstruktion av beroenden till testklassens konstruktor när det förenklar. Använd en factory-metod när konstruktionen blir omfattande. Håll testerna oberoende av varandra och undvik basklasser som döljer vilka regler och data ett scenario bygger på.

### TEST-15 · Verifiera ett sammanhängande beteende per test

Flera assertions hör ihop när de beskriver samma utfall. Jämför hela objekt när alla värden ingår i det förväntade resultatet och typens likhetsjämförelse motsvarar det som ska kontrolleras. Begränsa i övrigt kontrollen till relevanta värden.

Följande exempel visar standardstilen i ett nytt projekt. Det förutsätter en testhjälp som skapar ett öppet ärende med handläggare och ett testrepository som registrerar avslut. Valet av testdubbel är illustrativt.

```csharp
[Fact]
public async Task AvslutaÄrendeAsync_ÖppetÄrendeMedHandläggare_RegistrerarAvslut()
{
    var ärende = SkapaÖppetÄrendeMedHandläggare();
    var användareId = new AnvändareId(42);
    var repository = new TestÄrendeRepository(ärende);
    var service = new ÄrendeService(repository);

    await service.AvslutaÄrendeAsync(
        ärende.Id,
        användareId,
        CancellationToken.None);

    var avslut = Assert.Single(repository.Avslut);
    Assert.Equal(ärende.Id, avslut.ÄrendeId);
    Assert.Equal(användareId, avslut.AnvändareId);
}
```

Här är ett enda registrerat avslut för rätt ärende och användare ett sammanhängande utfall. Ett nekat avslut får ett eget test.

## 26. Testdubblar, testdata och parametriserade tester

### TEST-16 · Välj testdubbel efter vilket beteende som behöver simuleras

Följ projektets befintliga mockingbibliotek. Använd gärna ett sådant bibliotek för enkla beroenden och specifika felscenarier. Föredra en handskriven testimplementation när flera operationer behöver dela ett sammanhängande tillstånd, exempelvis när ett test ska kunna lägga till, ändra och sedan läsa samma ärende. Håll implementationen så liten att testets förutsättningar går att överblicka.

### TEST-17 · Verifiera viktiga anrop och välj strikthet efter risk

Tillåt som utgångspunkt att irrelevanta anrop lämnas okonfigurerade. Ange uttryckligen de svar som scenariot bygger på, även när svaret råkar vara ett standardvärde som `false`. Verifiera relevanta sidoeffekter enligt TEST-04. Välj striktare hantering när oväntade anrop i sig innebär en risk, exempelvis en otillåten skrivning.

### TEST-18 · Visa vad som gör testdatan relevant

Skapa små objekt direkt i testet. För större immutable modeller, utgå från en factory som skapar ett giltigt objekt och variera relevanta properties med `with`. Använd namngivna factory-metoder för återkommande verksamhetsscenarier där flera värden hör ihop.

```csharp
var ärendeId = new ÄrendeId(123);

var ärendeUtanHandläggare = ÄrendeTestData.SkapaÖppetÄrende() with
{
    AnsvarigHandläggareId = null
};

var avslutatÄrende = ÄrendeTestData.SkapaAvslutatÄrende();
```

Kontrollera att data hänger ihop. Om ett avslutat ärende även ska ha avslutsdatum och ansvarig användare bör samma factory sätta alla tre värdena.

### TEST-19 · Använd förutsägbara värden

Välj explicita ID:n, datum och andra scenariovärden i vanliga tester. Generera data när mängden eller variationen är en del av det som ska prövas, exempelvis vid stora datamängder, systematisk variation av gränsvärden eller egenskapsbaserad testning. Se till att ett fel går att återskapa med samma indata.

### TEST-20 · Parametrisera variationer av samma regel

| Testbehov | Utgångspunkt i xUnit |
|---|---|
| Flera enkla indata ger samma utfall enligt samma regel | `Theory` med `InlineData` och en gemensam assertion |
| En beräkning eller värdetabell ger olika förväntade resultat | Ange både indata och förväntat resultat per rad |
| Olika regler råkar ha samma utfall | Separata, namngivna tester med `Fact` |
| Scenarierna kräver sammansatta testdata | Överväg `MemberData` om det gör fallen lättare att läsa |

Ett exempel är antalet dagar i ett datumintervall enligt DI-03. Värdena nedan avser dagar i samma månad.

```csharp
[Theory]
[InlineData(10, 10, 0)]
[InlineData(10, 11, 1)]
[InlineData(10, 15, 5)]
public void AntalDagar_IntervallInomSammaMånad_ReturnerarSkillnadenIDagar(
    int startdag,
    int slutdag,
    int förväntatAntalDagar)
{
    var intervall = new Datumintervall(
        new DateOnly(2026, 1, startdag),
        new DateOnly(2026, 1, slutdag));

    var antalDagar = intervall.AntalDagar;

    Assert.Equal(förväntatAntalDagar, antalDagar);
}
```

Om läsaren behöver slå upp betydelsen av en rad med många booleska värden, dela upp fallen eller beskriv dem med namngivna testdata.

### TEST-21 · Fastställ tid i applikationstjänsten och skicka den till regeln

Injicera `TimeProvider` i applikationstjänsten. När regeln gäller ett kalenderdatum, använd den tidszon verksamheten avser. Skicka datumet explicit till domänmodellen. Exemplet förutsätter att `_verksamhetensTidszon` har valts för den aktuella verksamheten.

```csharp
var lokalTid = TimeZoneInfo.ConvertTime(
    _timeProvider.GetUtcNow(),
    _verksamhetensTidszon);

var idag = DateOnly.FromDateTime(lokalTid.DateTime);
var isFörsenat = ärende.IsFörsenat(idag);
```

Testa domänregeln med fasta datum, exempelvis på sista svarsdagen och dagen därefter. När det är tjänstens tidsomvandling som ska testas, styr klockan och välj en tidpunkt då kalenderdatumet skiljer sig mellan UTC och verksamhetens tidszon.

### TEST-22 · Kontrollera undantagets betydelse och uteblivna sidoeffekter

Verifiera den specifika undantagstypen, detaljer som hör till kontraktet och viktiga åtgärder som ska utebli. Kontrollera diagnostiska meddelanden endast om själva texten omfattas av ett uttryckligt krav. Testa användarvänliga texter i presentationslagret enligt FEL-02.

```csharp
[Fact]
public async Task AvslutaÄrendeAsync_RedanAvslutatÄrende_NekarNyttAvslut()
{
    var ärende = ÄrendeTestData.SkapaAvslutatÄrende();
    var användareId = new AnvändareId(42);
    var repository = new TestÄrendeRepository(ärende);
    var service = new ÄrendeService(repository);

    var exception = await Assert.ThrowsAsync<ÄrendeRedanAvslutatException>(
        () => service.AvslutaÄrendeAsync(
            ärende.Id,
            användareId,
            CancellationToken.None));

    Assert.Equal(ärende.Id, exception.ÄrendeId);
    Assert.Empty(repository.Avslut);
}
```

I exemplet registrerar `repository.Avslut` nya skrivningar under testet. Det tidigare avslutet hör till testets utgångsläge.

## 27. Integrationstester och databastester

### TEST-23 · Testa persistens med projektets databasmotor

Använd testdubblar av repositories i enhetstester. Vid integrationstester av persistens, använd som huvudregel samma databasmotor och provider som i produktion, med en separat testdatabas. Ett byte till exempelvis SQLite eller EF Core InMemory kräver ett konkret motiv och en bedömning av vilka beteenden som går att verifiera.

| Miljö | Val |
|---|---|
| Lokal utveckling | Kör temporära databaser i Podman. Återanvänd gärna containern inom testkörningen. |
| Nuvarande byggserver | Byggservern saknar Podman. Där används tills vidare den befintliga testdatabasen. Ändringar i den gemensamma miljön kräver användarens godkännande enligt TEST-51. |

Det senare är en miljöförutsättning den 15 december 2026. Håll anslutning och uppstart i testmiljöns konfiguration så att samma scenarier kan köras lokalt och på byggservern.

### TEST-24 · Skapa och uppgradera schemat på projektets vanliga sätt

Följ projektets sätt att distribuera databasförändringar, exempelvis EF-migreringar, SQL-skript eller databasprojekt. Använd `EnsureCreated` endast när testet kan avgränsas från distributionsmekanismen. Skilj på att skapa ett tomt schema och att uppgradera ett befintligt. Vid risk för dataförlust, testa uppgraderingen med representativa syntetiska data och verifiera vad som bevaras.

### TEST-25 · Isolera testdata utan rollback

**Använd inte rollback för testisolering eller städning.** Låt anropen spara i sina ordinarie arbetsenheter. Beslutet gäller testupplägget och ändrar inte verksamhetskrav på transaktioner i produktionskoden.

- Använd unika testdata när varje test kan avgränsa både läsningar och skrivningar till sina egna poster.
- Separera oberoende testgrupper i olika databaser vid behov. Återställ data mellan tester som annars kan påverka varandra i en databas som gruppen disponerar ensam.
- På en delad testdatabas, avgränsa testdata per körning och test. Städa endast bort data som testet äger. En generell tömning kan förstöra en annan pågående körnings förutsättningar.
- För frågor som räknar alla träffar eller testar paginering kan även främmande poster med unika ID:n påverka resultatet. Använd då ett eget urval, en egen databas eller samordnad exklusiv körning med känt utgångsläge.

### TEST-26 · Skapa förutsättningarna oberoende av det som testas

Använd `DbContext` direkt i persistenslagrets integrationstester för enkel testdata. Samla återkommande eller större scenarier i en testdataklass. Använd SQL när ett särskilt databastillstånd behöver skapas. Skapa data genom repositoryt när just det sammanhängande flödet ska prövas.

Direkt åtkomst till EF i dessa tester gör det möjligt att kontrollera databasens tillstånd oberoende av metoden som testas. Applikationskodens gräns mot EF enligt DB-01 gäller fortfarande.

### TEST-27 · Välj verifiering utifrån frågan testet ska besvara

| Vad ska testet visa? | Verifiering |
|---|---|
| Kan en konsument läsa tillbaka uppgifterna genom repositoryts publika kontrakt? | Läs genom repositoryt. |
| Vad sparade den skrivande repositorymetoden? | Läs som utgångspunkt med en ny `DbContext` och `AsNoTracking()`. |
| Hur ser den faktiska databasrepresentationen ut? | Läs vid behov direkt med SQL. |

En separat läsning kan fånga exempelvis en felaktig skrivmappning som annars döljs av en motsvarande läsmappning.

### TEST-28 · Välj minsta testomfattning som prövar beteendet

| Omfattning | Exempel |
|---|---|
| Repository och databas | Mappning, filtrering, frågeöversättning och persistens |
| Applikationstjänst, repository och databas | Verksamhetsflöden över flera databasoperationer |
| HTTP-anrop genom API och applikationslager till databasen | HTTP-kontrakt, serialisering, behörigheter och viktiga sammanhängande flöden |

Placera varje scenario där felet går att upptäcka. Undvik att upprepa samma uppsättning verksamhetsfall på varje nivå.

### TEST-29 · Visa hela förloppet när ordningen mellan skrivningar är viktig

Exemplet prövar EF-08. Testdataklassen sparar anteckningen i en egen arbetsenhet efter att ärendet lästs. Den äldre ärendemodellen används sedan för statusändringen. Två anrop i känd ordning räcker för att återskapa scenariot.

```csharp
[Fact]
public async Task UpdateÄrendeAsync_NyAnteckningTillagd_BehållerAnteckningen()
{
    var ärendeId = await _testData.SkapaÖppetÄrendeAsync();

    var ärende = await _repository.GetÄrendeByIdAsync(
        ärendeId,
        CancellationToken.None);

    var anteckningId = await _testData.SkapaAnteckningAsync(
        ärendeId,
        "Ny anteckning");

    var uppdateratÄrende = ärende with
    {
        Status = ÄrendeStatus.Pågående
    };

    await _repository.UpdateÄrendeAsync(
        uppdateratÄrende,
        CancellationToken.None);

    await using var context = await CreateDbContextAsync();

    var sparatÄrende = await context.Ärenden
        .AsNoTracking()
        .SingleAsync(entity => entity.Id == ärendeId.Värde);

    var anteckning = await context.Anteckningar
        .AsNoTracking()
        .SingleAsync(entity => entity.Id == anteckningId.Värde);

    Assert.Equal(ÄrendeStatus.Pågående, sparatÄrende.Status);
    Assert.Equal(ärendeId.Värde, anteckning.ÄrendeId);
    Assert.Equal("Ny anteckning", anteckning.Text);
}
```

Behåll verifieringen synlig i testet. Statuskontrollen fångar även en implementation som lämnar anteckningen orörd genom att helt hoppa över uppdateringen.

## 28. API-tester och externa integrationer

### TEST-30 · Testa egna API:er genom HTTP

Välj testnivå enligt TEST-28. När ett API-beteende ska verifieras, utgå från `WebApplicationFactory` och anropa API:et med `HttpClient`.

| Vad behöver testet visa? | Testupplägg |
|---|---|
| Hur API:et binder indata, validerar ett anrop eller översätter ett specifikt undantag | Ersätt vid behov applikationstjänsten med en testdubbel som ger önskat scenario. |
| Att ett viktigt verksamhetsflöde fungerar från HTTP-anrop till lagring | Använd ordinarie applikationstjänster och repositories med testdatabasen enligt TEST-23. Ersätt externa system med kontrollerade testdubblar. |
| Att en separat startad applikation fungerar som helhet | Använd utvalda end-to-end-tester. |
| Att en controller med egen logik fattar rätt beslut | Överväg ett direkt enhetstest av controllern om logiken motiverar det. |

### TEST-31 · Återanvänd applikationens registreringar

Starta med applikationens vanliga registreringar. Ange testmiljöns anslutningar och adresser genom konfiguration. Ersätt därefter utvalda beroenden i testprojektet, exempelvis via `ConfigureTestServices`. Undvik att återskapa hela registreringslistan eller lägga in särskilda grenar för tester i produktionskoden.

```csharp
builder.ConfigureTestServices(services =>
{
    services.RemoveAll<IEpostService>();
    services.AddScoped<IEpostService, TestEpostService>();
});
```

### TEST-32 · Verifiera det kontrakt som konsumenten ser

Kontrollera relevant HTTP-status. Deserialisera normalt svaret till kontraktets DTO och kontrollera de värden som hör till scenariot. Läs JSON direkt när fältnamn, typer, format eller utelämnade fält är en del av kravet. En delad DTO kan annars ändras samtidigt i API och test så att en kontraktsändring passerar obemärkt.

```csharp
Assert.Equal(HttpStatusCode.OK, response.StatusCode);

var content = await response.Content.ReadAsStringAsync();
using var document = JsonDocument.Parse(content);
var ärende = document.RootElement;

Assert.Equal(123, ärende.GetProperty("id").GetInt32());
Assert.Equal("Avslutat", ärende.GetProperty("status").GetString());
```

Överväg snapshot-tester när kontraktet är omfattande och stabilt och en granskning av hela svaret ger ett tydligt mervärde.

### TEST-33 · Ersätt det externa beroendet på rätt nivå

| Kod som testas | Vad testet ersätter |
|---|---|
| Applikationstjänst som anropar ett annat system | Ersätt klientens interface med en testdubbel. |
| Handskriven API-klient med enkla scenarier | Använd den riktiga klienten med en simulerad `HttpMessageHandler`, som i [klientexemplet](ApiKlientExempel.cs). |
| Omfattande integration eller avancerat HTTP-beteende | Överväg ett specialiserat bibliotek eller en simulerad HTTP-server när det förenklar testet. |

### TEST-34 · Håll testets JSON oberoende av klientens DTO

Skriv korta JSON-svar direkt i testet. Lägg större eller återkommande svar i separata JSON-filer med scenariobeskrivande namn. Serialisera en DTO för att skapa testsvaret när den exakta representationen saknar betydelse. Vid test av deserialisering behöver svarsexemplet kunna avslöja en felaktig definition av klientens DTO.

### TEST-35 · Välj felscenarier efter kontrakt och risk

Testa ett lyckat anrop och relevanta verksamhetsfel per endpoint. Pröva gemensam teknisk felhantering där den är implementerad. Om varje klientmetod själv tolkar fel enligt API-09, testa den tolkningen i respektive metod. Lägg till exempelvis trasig JSON, tomma svar, timeout och avbrott när kontraktet, risken eller implementationen motiverar det.

| Scenario | Kontroll |
|---|---|
| Dokumenterad utebliven träff vid `Find` | Metoden returnerar `null`. |
| Samma uteblivna resurs vid `Get` | Metoden kastar det specifika undantag som uppslagskontraktet anger. |
| HTTP 409 med känd problemtyp | Klienten kastar rätt undantag och bevarar relevanta detaljer enligt API-06. |
| HTTP 409 med okänd problemtyp | Klienten kastar `UnexpectedApiResponseException` och bevarar HTTP-status och problemtyp enligt API-10. |

### TEST-36 · Avgränsa ansvaret för verkliga externa system

I det aktuella teamet ansvarar integrationstestaren för tester mot verkliga externa system och deras testmiljöer. Egna API-tester, lokala databastester och tester av API-klienter med simulerade svar ingår fortsatt i utvecklingsarbetet. Att sätta upp, schemalägga och köra en separat testsvit mot verkliga externa system ingår inte i kodagentens ordinarie uppgifter här.

## 29. Blazor-tester och verifiering av gränssnitt

### TEST-37 · Testa på den nivå där felet går att upptäcka

| Ansvar | Lämpligt test |
|---|---|
| Omfattande presentationslogik, exempelvis i en aktiv ViewModel | Enhetstest av logiken |
| Komponentens eget beteende, exempelvis villkorad rendering, händelser och asynkron laddning | Komponenttest med exempelvis bUnit |
| Viktiga användarflöden, navigering och samspel i webbläsaren | Webbläsartest med exempelvis Playwright |

Undvik separata tester för trivial markup. Följ TEST-28 och välj vad varje nivå behöver skydda. En regel för när ett ärende får avslutas kan testas direkt i domänen. Komponenttestet kan sedan verifiera hur gränssnittet förmedlar att avslut är otillåtet.

### TEST-38 · Kontrollera det användaren ser och kan göra

Verifiera relevanta element och resultatet av en interaktion. I ett isolerat komponenttest kan ett klick exempelvis resultera i ett anrop till applikationstjänsten med rätt ärende-ID. Verifiera hela markupen bara när strukturen i sig är ett krav. Undvik att knyta tester till hur komponenten lagrar tillstånd internt.

Ett kontrollfall för BLZ-11 är att låta ett gammalt anrop misslyckas medan nästa ärende laddas. Kontrollera att laddningsindikatorn fortfarande syns och att inget fel från det gamla anropet visas.

### TEST-39 · Hitta element genom roll, namn och etikett

Välj i första hand semantiska selektorer i webbläsartester. Använd ett stabilt testattribut som `data-testid` när ett element är svårt att identifiera entydigt på det sättet. Undvik beroenden till layout, CSS-klasser och position i dokumentet.

### TEST-40 · Håll användarflödet synligt i testet

Föredra direkta steg i testmetoden och korta hjälpmetoder för återkommande moment. Överväg Page Object Model när flera tester delar omfattande funktionalitet på en sida. Behåll de handlingar och kontroller som förklarar scenariot lätta att följa.

Följande utdrag förutsätter en öppnad redigeringsvy. Testet visar vad användaren gör och hur ett ogiltigt sparförsök ska återkopplas enligt FORM-07.

```csharp
await Page.GetByLabel("Rubrik").FillAsync(string.Empty);

await Page.GetByRole(
    AriaRole.Button,
    new() { Name = "Spara", Exact = true })
    .ClickAsync();

await Expect(Page.GetByText("Ange en rubrik.", new() { Exact = true }))
    .ToBeVisibleAsync();
```

Exemplet avser ett formulär med ett enda synligt felmeddelande för rubriken. När samma text finns både vid fältet och i en sammanfattning, avgränsa sökningen till den del av formuläret som ska kontrolleras.

### TEST-41 · Skapa förutsättningarna separat från användarens handling

Skapa normalt nödvändiga testdata i testdatabasen eller via applikationens API. När testet gäller en ny anteckning kan det börja på ett redan skapat ärende. Skapa ärendet genom gränssnittet när det steget hör till flödet som ska verifieras. Använd fördefinierade data för stabila, skrivskyddade referensvärden. Följ TEST-25 för isolering.

### TEST-42 · Underhåll befintliga webbläsartester och komplettera efter risk

Kör relevanta befintliga tester och anpassa dem när det avsedda beteendet ändras. Prioritera nya tester för verksamhetskritiska flöden, komplicerade formulär, navigering, komponentlivscykler och tidigare gränssnittsfel. Bedöm värdet särskilt när ett fel är svårt att upptäcka på lägre nivå. Följ TEST-07 innan större testinfrastruktur införs. Ansvaret för verkliga externa system följer TEST-36.

### TEST-43 · Kontrollera ändringen i det körande gränssnittet

Vid gränssnittsändringar, öppna om möjligt den berörda vyn och verifiera ändringen även när ett nytt automatiserat webbläsartest inte behövs. Anpassa kontrollen till vad som ändrats.

1. Granska rendering och layout vid relevanta skärmstorlekar.
2. Prova ändrade interaktioner och berörda tillstånd, exempelvis valideringsfel och lyckad sparning.
3. Kontrollera vid behov tangentbordsnavigering, fokus och övrig tillgänglighet. Granska webbläsarkonsolen efter fel.
4. Åtgärda självständigt upptäckta problem som ryms inom uppgiften och kontrollera resultatet på nytt. Ange vilka delar som återstår om miljön hindrar verifieringen.

## 30. Regressionstester, verifiering och kodagentens handlingsutrymme

### TEST-44 · Reproducera buggen före rättningen när det är praktiskt möjligt

Skriv i första hand ett regressionstest som visar felet. Kör det mot den felaktiga implementationen och kontrollera att det faller av förväntad anledning. Genomför rättningen och kör samma test igen. Ett fel i testets förberedelser visar inte att testet kan upptäcka buggen.

Anpassa verifieringen vid exempelvis stavfel, rent visuella ändringar, miljöspecifika fel och fall som skulle kräva oproportionerligt omfattande ny testinfrastruktur. Beskriv hur rättningen kontrollerades om ett automatiserat regressionstest saknas.

### TEST-45 · Välj arbetsordning fritt vid nyutveckling

Det finns ingen föreskriven ordning mellan tester och implementation för ny funktionalitet. Bedöm resultatet utifrån lösningens kvalitet och hur väl testerna skyddar det avsedda beteendet. Vid buggfixar gäller TEST-44.

### TEST-46 · Fastställ utgångsläget vid befintliga testfel

Undersök om felet fanns före ändringen och hur det påverkar uppgiften. Utgå från exempelvis ett tidigare testresultat eller en jämförbar körning mot den oförändrade koden. Om underlag saknas, redovisa att orsaken är oklar.

Åtgärda relevanta problem inom uppgiftens omfattning. Fortsätt med oberoende arbete och redovisa kvarstående orelaterade fel separat. Jämför vilka tester som har misslyckats före och efter ändringen. Lika många fel kan dölja en ny regression.

### TEST-47 · Bevara testets avsedda garantier när ett krav ändras

Identifiera vilket krav det befintliga testet skyddar. Uppdatera eller ersätt testet självständigt när det nya kravet tydligt ändrar utfallet. Behåll andra garantier och lyft verkliga kravkonflikter med användaren.

Om ett avslutat ärende nu får återöppnas kan ett tidigare förbud behöva ersättas med ett positivt scenario. Om bara vissa användare får återöppna ärenden ska testet för obehöriga fortfarande skydda den gränsen. Undvik att försvaga kontroller enbart för att få testet att passera.

### TEST-48 · Utred varierande testresultat

Utgå från att tester ska vara reproducerbara. Klassificera aldrig ett misslyckande som förväntad instabilitet. En godkänd omkörning ger ytterligare information men förklarar inte varför den första körningen misslyckades.

1. Bevara felmeddelande och relevanta förutsättningar från den första körningen.
2. Kör vid behov om testet isolerat och i sitt ursprungliga sammanhang. Undersök exempelvis delad data, körordning, asynkrona förlopp, miljöskillnader och möjliga samtidighetsfel i applikationen.
3. Åtgärda grundorsaken inom uppgiftens omfattning och verifiera rättningen. Undvik automatiska omförsök som döljer felet.
4. Redovisa ett oförklarat fel även om en senare körning passerar. Ange vad som faktiskt observerades och vad som återstår att utreda.

### TEST-49 · Utöka testkörningen stegvis efter risk

| När | Verifiering |
|---|---|
| Under implementationen | Kör fokuserade tester med snabb återkoppling. |
| Efter en vanlig ändring | Bygg och kör samtliga enhetstester när de är relativt snabba. Kör berörda integrations- och gränssnittstester. |
| Vid ändringar av gemensamma kontrakt eller flera funktioner | Utöka körningen till berörda konsumenter och bredare testsviter. |
| Vid större refaktoreringar och genomgripande ändringar | Kör hela den relevanta testsviten när miljön och behörigheterna medger det. |

I mycket stora lösningar kan även byggning och enhetstester behöva avgränsas. Motivera urvalet utifrån vad förändringen kan ha påverkat. Följ TEST-36 och TEST-51.

### TEST-50 · Redovisa verifieringen i proportion till uppgiften

Ge en kort summering för små ändringar, konkreta antal för normal implementation och en strukturerad redovisning vid omfattande arbete. Ange alltid misslyckade tester, kvarstående problem och relevanta kontroller som inte gick att genomföra. Skilj på bekräftade befintliga fel, nya fel och fel vars orsak är oklar.

Exempel på redovisning vid olika resultat mellan två körningar.

> Testet för osparade ändringar misslyckades i hela sviten och passerade vid en isolerad omkörning. Orsaken är fortfarande oklar.

### TEST-51 · Arbeta självständigt lokalt och inhämta godkännande för gemensamma miljöer

**Ändra aldrig en gemensam miljö utan användarens godkännande för den aktuella åtgärden.** Regeln gäller även om ändringen är tillfällig, går att återställa eller sker indirekt genom ett skript, ett test eller en byggkörning.

Lös i första hand uppgiften lokalt. Inom uppgiftens omfattning får kodagenten självständigt starta och konfigurera Podman-containrar, skapa lokala databaser, syntetiska testdata och sidor, återställa beroenden, bygga beroendeprojekt, undersöka loggar och prova alternativa verifieringsvägar. Använd Podman för temporära lokala resurser som kan köras i en container.

Bedöm var åtgärden får effekt. Kontrollera vid behov vilken databas, tjänst eller miljö den aktuella konfigurationen pekar på innan ett skrivande test körs.

| Exempel | Handlingsutrymme |
|---|---|
| Skapa en lokal testdatabas i Podman, köra migreringar och fylla den med syntetiska data | Gör detta självständigt inom uppgiften. Följ ARB-13 när själva schemat behöver ändras. |
| Starta en lokal instans av applikationen och skapa testsidor med lokala beroenden | Gör detta självständigt inom uppgiften. |
| Köra ett test från den egna datorn som skriver till byggserverns gemensamma testdatabas | Använd en lokal databas eller inhämta godkännande innan testet körs mot den delade databasen. |
| Ändra en gemensam tjänsts konfiguration, publicera en sida i delad miljö eller rensa gemensamma testdata | Inhämta godkännande innan ändringen görs. |

Om en gemensam ändring behövs, ange berörd miljö, föreslagen åtgärd och förväntad påverkan. Fortsätt med arbete som kan utföras lokalt under tiden. Var restriktiv med permanenta systemändringar och ingrepp i befintliga data som kan tillhöra andra.

## 31. Kommentarer och dokumentation i koden

### DOK-01 · Förklara varför ett beslut har fattats

Låt namn, typer och kontrollflöde förklara vad koden gör. Kommentera bakomliggande verksamhetsregler, tekniska begränsningar eller konsekvenser som är svåra att utläsa. Placera förklaringen nära beslutet den gäller. Utelämna kommentarer som bara upprepar metodnamnet eller nästa kodrad.

Exemplet från EF-08 visar varför det är viktigt att begränsa vilka fält en uppdatering får påverka.

```csharp
// En annan användare kan ha lagt till anteckningar sedan detaljvyn lästes.
// Därför sparar vi bara ärendets grunduppgifter här.
await _ärendeRepository.UpdateÄrendeAsync(uppdateratÄrende, cancellationToken);
```

Om kontraktet redan förmedlar detta tydligt räcker dokumentationen där.

### DOK-02 · Gruppera ett sammanhängande flöde med tomrader

Skilj logiska steg med en tomrad. Undvik kommentarrubriker som ”Validering” och ”Sparning” när stegen framgår av koden. Bryt ut en namngiven metod när ett steg har ett eget ansvar eller metoden blivit svår att överblicka. Behåll de anrop som behövs för att förstå flödet synliga enligt KF-03 och KF-11.

### DOK-03 · Dokumentera vad anroparen behöver veta

Använd XML-dokumentation selektivt i intern applikationskod. Förklara exempelvis vilka uppgifter som ingår i en läsmodell, vad en uppdatering påverkar eller hur en utebliven träff hanteras. Dokumentera publika bibliotek och API-kontrakt mer utförligt. Undvik standardtexter som bara upprepar signaturen.

### DOK-04 · Placera kontraktets dokumentation på interfacet

Skriv den gemensamma beskrivningen på interfacet. Föredra `<inheritdoc />` på implementationen. Om projektets konvention är att enbart dokumentera interfacet, följ den. Undvik att underhålla två kopior av samma beskrivning. Placera förklaringar som bara gäller en viss implementation nära den berörda koden.

```csharp
public interface IÄrendeRepository
{
    /// <summary>
    /// Hämtar ärendets grunduppgifter utan anteckningar och bilagor.
    /// Använd GetÄrendedetaljerByIdAsync för den fullständiga detaljvyn.
    /// </summary>
    /// <exception cref="ÄrendeNotFoundException">
    /// Det finns inget ärende med angivet ID.
    /// </exception>
    Task<Ärende> GetÄrendeByIdAsync(
        ÄrendeId id,
        CancellationToken cancellationToken);

    Task<Ärendedetaljer> GetÄrendedetaljerByIdAsync(
        ÄrendeId id,
        CancellationToken cancellationToken);
}
```

Exempel på hur implementationen hänvisar till kontraktet.

```csharp
/// <inheritdoc />
public async Task<Ärende> GetÄrendeByIdAsync(
    ÄrendeId id,
    CancellationToken cancellationToken)
{
    var ärende = await FindÄrendeByIdAsync(id, cancellationToken);

    if (ärende == null)
    {
        throw new ÄrendeNotFoundException(id);
    }

    return ärende;
}
```

### DOK-05 · Dokumentera undantag som styr anroparens hantering

Ange den specifika typen i `<exception>` och beskriv när undantaget kastas. Om anroparen behöver skilja på flera verksamhetshinder, dokumentera varje relevant undertyp enligt FEL-01. En hänvisning till enbart `BusinessException` räcker då inte. Var särskilt noggrann med kontrakterade fel i publika bibliotek och integrationsklienter.

### DOK-06 · Använd TODO för en känd teknisk begränsning

Ange varför en tillfällig lösning behövs och när den kan tas bort. Lägg till en referens när ett relevant arbetsärende är tydligt tillgängligt. Utelämna annars referensen. Slutför arbete som ingår i den aktuella uppgiften.

Exempel på en kommentar när det saknas en tillgänglig ärendereferens.

```csharp
// TODO: Ta bort stödet för det äldre datumformatet när alla exporter
// som fortfarande kan importeras använder det nya formatet.
```

### DOK-07 · Undvik regioner helt

Använd inga `#region`-block. När det känns nödvändigt att kunna fälla ihop delar av en klass för att hitta rätt, se över medlemmarnas ordning och klassens ansvar. Strukturera om klassen eller dela upp den i mindre, sammanhängande klasser. Använd samma princip även i testkod.

### DOK-08 · Följ kodbasens dokumentationsspråk

Följ befintlig språkkonvention för kommentarer och XML-dokumentation. Använd svenska som standard i svenska verksamhetssystem när en konvention saknas. Behåll etablerade tekniska termer och identifierare i sin vanliga form enligt NAM-01.

## 32. Kodformatering

### FMT-01 · Placera klammerparenteser enligt Allman med undantag för JavaScript

Placera öppnande och avslutande blockklamrar på egna rader. Använd K&R i JavaScript, med öppnande klammer på samma rad som blockets inledning. Behåll klammerparenteserna även när blocket innehåller en enda sats enligt FL-02.

```csharp
if (ärende.CanAvslutas)
{
    await AvslutaÄrendeAsync();
}
```

```javascript
if (canClose) {
    await closeCase();
}
```

### FMT-02 · Använd fyra mellanslag som standard

Följ projektets befintliga indragskonventioner. När sådana saknas, använd fyra mellanslag per nivå. Det gäller även JavaScript. Undantaget i FMT-01 handlar om klammerplacering.

### FMT-03 · Använd 120 tecken som riktvärde

Låt läsbarheten avgöra var raden bryts. Bryt tidigare när det gör strukturen tydligare. Tillåt enstaka längre rader om en radbrytning gör uttrycket svårare att läsa. Följ LINQ-05 för kedjade anrop och UI-01 för Razor-parametrar.

### FMT-04 · Bryt metodsignaturer efter längd och komplexitet

Behåll korta, lättlästa signaturer på en rad. Vid radbrytning, bryt direkt efter den öppnande parentesen och placera varje parameter på en egen rad med ett indrag. Låt den avslutande parentesen stå efter sista parametern. Antalet parametrar är ingen fast gräns.

```csharp
Task<Ärende> GetÄrendeByIdAsync(ÄrendeId id, CancellationToken cancellationToken);

Task TilldelaHandläggareAsync(
    ÄrendeId ärendeId,
    HandläggareId handläggareId,
    CancellationToken cancellationToken);
```

### FMT-05 · Låt argumentens komplexitet styra metodanrop

Ett kort anrop med enkla variabler kan stå på en rad även när signaturen är flerradig. Lägg ett argument per rad när anropet blir långt eller argumenten innehåller exempelvis konstruktoranrop och andra uttryck som behöver läsas var för sig.

```csharp
await _ärendeService.AvslutaÄrendeAsync(ärendeId, användareId, cancellationToken);
```

```csharp
await _ärendeService.AvslutaÄrendeAsync(
    new ÄrendeId(request.ÄrendeId),
    new AnvändareId(användare.Id),
    cancellationToken);
```

### FMT-06 och FMT-07 · Formatera objekt och samlingar utan avslutande kommatecken

Skriv en kort objektinitiering med en enda property på en rad. Vid flera properties, placera varje tilldelning på en egen rad. Utelämna kommatecknet efter den sista tilldelningen eller det sista elementet även i flerradiga initialiseringar.

```csharp
var filter = new ÄrendeFilter { Status = ÄrendeStatus.Öppet };

var handläggarfilter = new ÄrendeFilter
{
    Status = ÄrendeStatus.Öppet,
    HandläggareId = handläggareId
};

var statusar = new List<ÄrendeStatus>
{
    ÄrendeStatus.Öppet,
    ÄrendeStatus.Pågående,
    ÄrendeStatus.Avslutat
};
```

### FMT-08 och FMT-09 · Avgränsa kontrollstrukturer och return med en tomrad

Lämna en tomrad före och efter en kontrollstruktur när det finns andra satser i samma block. Håll samman grenar som `if` och `else` samt `try`, `catch` och `finally`. Lämna alltid en tomrad före `return` om andra satser föregår den i samma block. En inledande eller ensam `return` behöver ingen tomrad efter öppningsklammern.

```csharp
var ärende = await _ärendeRepository.FindÄrendeByIdAsync(ärendeId, cancellationToken);

if (ärende == null)
{
    return null;
}

var detaljer = await LoadDetaljerAsync(ärende, cancellationToken);

return ÄrendeMapper.ToDto(detaljer);
```

### FMT-10 · Håll enkla klasser kompakta

Skriv fält och enkla properties intill varandra utan tomrader i enkla klasser och records. I större klasser, gruppera relaterade medlemmar och skilj grupperna åt med en tomrad. Separera medlemmar som har attribut eller mer omfattande implementationer. Håll alltid ett attribut intill den medlem det hör till.

```csharp
public sealed record Kontaktuppgifter
{
    public required string Namn { get; init; }
    public string? Epost { get; init; }
    public string? Telefonnummer { get; init; }
}
```

## 33. Klassstruktur, namnrymder och filer

### STR-01 · Gruppera klassens medlemmar efter typ

Använd följande ordning för de grupper som förekommer i klassen.

1. Konstanter
2. Statiska fält
3. Privata instansfält
4. Konstruktorer
5. Properties
6. Publika metoder
7. Interna metoder
8. Privata metoder
9. Nästlade typer

Om klassen blir svår att följa med den här ordningen, se över dess ansvar och bryt ut sammanhängande delar vid behov. Undvik regioner enligt DOK-07.

### STR-02 · Samla de publika metoderna före hjälpmetoderna

Håll de publika metoderna samlade även när en privat metod bara används av en av dem. Ordna gärna privata metoder efter den ordning de först används i det publika flödet. Se det som en läshjälp. Ett ändrat anrop kräver inte i sig att alla hjälpmetoder sorteras om.

### STR-03 · Använd filomfattande namnrymder

Använd file-scoped namespace i C# med en namnrymd per fil. Typerna i filen får då samma indragsnivå som namnrymdsdeklarationen.

### STR-04 och STR-05 · Placera using-direktiv före namnrymden med System först

Placera explicita `using`-direktiv före `namespace`. Sortera `System` och dess undernamnrymder först och sedan övriga direktiv alfabetiskt. Håll listan sammanhängande utan tomrader mellan grupperna. Lämna en tomrad före namnrymden.

```csharp
using System.Text;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Organisation.Exempel.Application.Ärenden;
using Organisation.Exempel.Domain.Ärenden;

namespace Organisation.Exempel.Persistence.Ärenden;
```

### STR-06 · Använd implicit usings och välj egna global usings sparsamt

Använd SDK:ns implicit usings som utgångspunkt. Importera övriga namnrymder i filen som använder dem. Överväg egna `global using` för ett fåtal namnrymder som används i nästan hela projektet. Ett exempel är `global using Xunit;` i ett xUnit-projekt där den importen behövs.

### STR-07 · Utgå från en typ per fil

Ge varje självständig typ en egen fil. Små modeller och DTO:er som hör nära ihop får dela fil när de blir lättare att överblicka tillsammans. Ett exempel är två korta kontrakt som bara används för samma uppslag. Dela upp dem när typerna växer eller börjar användas var för sig. För små privata typer som hör till en enda klass, se CS-07.

### STR-08 · Låt filen heta som typen

Använd typens fullständiga namn, inklusive prefix och svenska tecken, exempelvis `IÄrendeService.cs`, `ÄrendeService.cs` och `ÄrendeId.cs`. Följ etablerade filkonventioner för exempelvis `Program.cs`, `GlobalUsings.cs` och Blazors sammanhörande filer.

```text
ÄrendedetaljerPage.razor
ÄrendedetaljerPage.razor.cs
ÄrendedetaljerPage.razor.css
```

### STR-09 · Ordna properties efter betydelse

Lägg identifierare först. Gruppera därefter grunduppgifter, relationer och metadata i en ordning som följer verksamhetsbegreppen. Placera beräknade properties sist. Håll enkla modeller kompakta enligt FMT-10.

```csharp
public sealed record Ärende
{
    public required ÄrendeId Id { get; init; }
    public required Diarienummer Diarienummer { get; init; }
    public required string Rubrik { get; init; }
    public string? Beskrivning { get; init; }

    public required ÄrendeStatus Status { get; init; }
    public HandläggareId? AnsvarigHandläggareId { get; init; }

    public required DateTimeOffset SkapatDatum { get; init; }
    public DateTimeOffset? AvslutatDatum { get; init; }

    public bool IsAvslutat => Status == ÄrendeStatus.Avslutat;
}
```

### STR-10 · Låt namnrymden följa mappstrukturen som utgångspunkt

Utgå från projektets rotnamnrymd och lägg till mapparna fram till filen. En undermapp som bara organiserar filer får utelämnas ur namnrymden. Bedöm syftet med mappen enligt DI-08.

| Sökväg under projektet | Exempel på namnrymd | Skäl |
|---|---|---|
| `Ärenden/Tilldelning/TilldelningsService.cs` | `Organisation.Exempel.Application.Ärenden.Tilldelning` | Tilldelning utgör ett eget delområde. |
| `Ärenden/Interfaces/IÄrendeService.cs` | `Organisation.Exempel.Application.Abstractions.Ärenden` | Interfaces används här bara för att sortera filer i projektet Application.Abstractions. |

## 34. Typkontroller, returvärden och hjälpmetoder i C#

### CS-01 · Kombinera typkontroll och tilldelning

Bind den typade variabeln direkt i villkoret. Använd `is` när ett steg bara gäller för en viss typ. Använd `is not` för att avsluta tidigt när resten av metoden förutsätter den typen. Följ FL-05 för vanliga nullkontroller och jämförelser av flera properties.

```csharp
if (meddelande is Epostmeddelande epost)
{
    await SkickaEpostAsync(epost, cancellationToken);
}
```

```csharp
if (meddelande is not Epostmeddelande epost)
{
    return;
}

await SkickaEpostAsync(epost, cancellationToken);
```

### CS-02 · Ge naturliga och återkommande resultat en egen typ

En privat metod får returnera en tuple när ett fåtal värden bara hör ihop i den lokala operationen. Ge värdena tydliga namn, exempelvis när en samling delas upp inför en uppdatering.

```csharp
var (nya, befintliga) = DelaUppAnteckningar(anteckningar);
```

Använd en namngiven typ i publika kontrakt. Föredra en record när resultatet representerar ett naturligt begrepp eller när samma resultat används på flera ställen. Båda skälen räcker var för sig. Två datum som tillsammans beskriver ett intervall passar därför som `Datumintervall` även i en privat metod. Återanvänd typen från DI-03.

```csharp
private static Datumintervall BeräknaMånad(DateOnly datum)
{
    var från = new DateOnly(datum.Year, datum.Month, 1);
    var till = från.AddMonths(1).AddDays(-1);

    return new Datumintervall(från, till);
}
```

### CS-03 · Begränsa out till etablerade Try-mönster

Använd gärna `TryParse` och `TryGetValue`. Egna Try-metoder passar vid parsning av exempelvis värdeobjekt och liknande tekniska operationer där ett misslyckat försök är ett normalt utfall. Undvik att lägga till `out` för att returnera extra information från en verksamhetsmetod. Välj ett tydligt returvärde eller en resultatmodell enligt CS-02.

### CS-04 · Använd extension methods restriktivt

Överväg extension methods för tekniska utökningar och för typer som ägs av ett annat bibliotek. Ett typiskt användningsområde är registrering av en verksamhetsmodul på `IServiceCollection` enligt DI-05. En teknisk utökning av `IQueryable<T>` kan också vara motiverad när flera frågor använder samma paginering.

Behåll verksamhetsregler på den egna typen när de hör hemma där. Föredra en separat statisk mapper för mappning enligt EF-03.

```csharp
builder.Services.AddÄrendehantering();
```

```csharp
var dto = ÄrendeMapper.ToDto(ärende);
```

### CS-05 · Begränsa anonyma typer till enkla lokala behov

Välj normalt en namngiven typ för ett resultat som ska användas vidare. En anonym typ passar som en lokal sammansatt grupperingsnyckel eller för parametrar till ett SQL-anrop med exempelvis Dapper.

```csharp
var grupper = ärenden
    .GroupBy(ärende => new
    {
        ärende.Status,
        ärende.AnsvarigHandläggareId
    })
    .ToList();
```

Undvik att skicka flera skiftande anonyma strukturer genom en lång LINQ-kedja.

### CS-06 · Undvik lokala funktioner helt

Behåll korta, tydliga steg i metodens vanliga flöde. När en del behöver brytas ut, använd en namngiven privat metod. Gör den `static` om den saknar instansberoenden enligt MET-03. Regeln gäller även lokala funktioner som kan deklareras `static`.

### CS-07 · Nästla bara små privata datastrukturer

En liten privat modell, record eller enum som endast används i en klass får ligga sist i den klassen enligt STR-01. Ge en typ med eget beteende eller flera användare en självständig placering enligt STR-07.

```csharp
private sealed record Beräkningsunderlag(
    decimal Grundbelopp,
    decimal Påslag);
```

### CS-08 · Håll interface fria från implementationer

Deklarera kontraktet i interfacet och placera all implementation i klasser. Detta gäller även enkla vidarebefordrande överlagringar och ändringar för bakåtkompatibilitet. En valfri parameter med ett standardvärde enligt ASYNC-02 kan anges i signaturen utan en metodkropp.

### CS-09 · Namnge argument vars betydelse är svår att utläsa

Använd positionella argument när namnen och typerna redan förklarar anropet. Namnge enstaka svårtolkade argument, särskilt booleska literaler.

```csharp
var text = ÄrendeFormatter.Format(ärende, inkluderaDiarienummer: true);
```

Om flera argument behöver en sådan förklaring eller samma kombination återkommer, granska signaturen. Samla sammanhängande inställningar i en egen modell enligt MET-05. När flaggorna styr självständiga verksamhetsoperationer, överväg separata anrop enligt DRY-02.

## 35. Arbetssätt i befintliga kodbaser

### ARB-01 · Skilj projektets regler från enskilda kodexempel

Läs projektets uttryckliga instruktioner, dokumenterade konventioner och relevanta inställningar i exempelvis `.editorconfig`. Undersök hur jämförbar kod är strukturerad. Följ projektets etablerade stil för bland annat språk, namngivning och formatering.

Behåll principerna om läsbart kontrollflöde, tydligt ansvar och motiverade abstraktioner. Ett mönster som råkar förekomma i äldre kod är i sig ett svagt skäl att upprepa det. När uttryckliga projektkrav och personliga preferenser är svåra att förena, hantera vägvalet enligt ARB-07.

### ARB-02 · Anpassa arkitekturvalet till förändringens omfattning

| Uppgift | Utgångspunkt |
|---|---|
| Mindre buggfix i en befintlig funktion | Följ den arkitektur som funktionen redan använder. |
| Ny självständig funktion | Använd den föredragna arkitekturen när funktionen kan avgränsas naturligt. Bedöm risken för konkurrerande mönster inom samma verksamhetsområde. |
| Förändring som kräver ett större arkitekturbeslut | Beskriv konsekvenser och alternativ. Stäm av enligt ARB-07 innan den berörda delen genomförs. |

En rättning av ett filter i en controller som redan använder EF motiverar sällan en migrering av hela området. En ny självständig funktion kan däremot få en applikationstjänst och ett repository enligt DB-01 och DI-06. Lyft relevanta problem i den befintliga arkitekturen.

### ARB-03 · Granska hela den berörda metoden

När du ändrar ett uttryck, föredra att också förbättra resten av metoden där det faller sig naturligt. Se över namn, logisk gruppering, duplicering, felhantering och kontrollflöde. Låt välfungerande delar stå kvar och håll ändringen lätt att granska. Om en förbättring sträcker sig utanför metoden, bedöm den enligt ARB-04 och ARB-05.

### ARB-04 · Hantera upptäckta fel efter deras koppling till uppgiften

Åtgärda fel som påverkar den aktuella funktionaliteten och ryms inom uppgiften. Rapportera orelaterade fel separat och lämna den berörda koden orörd. Uppmärksamma användaren direkt på allvarliga problem. Beskriv vad som går att belägga och undvik att gissa avsett verksamhetsbeteende.

### ARB-05 · Anpassa refaktoreringen till risken

Refaktorera så mycket som behövs för att göra förändringen tydlig och säker. När den befintliga strukturen medför konkret risk för fel, säkra relevanta beteenden med tester och förenkla strukturen före funktionalitetsändringen. Håll beteendebevarande refaktorering och ändrat beteende åtskilda så att de kan granskas var för sig.

Om refaktoreringen utvecklas till en betydande egen uppgift, presentera den som ett separat förslag. Vid en redan beställd bred refaktorering gäller ARB-07 för de delar som kräver nya beslut.

### ARB-06 · Skilj önskat resultat från ett uttryckligt val av implementation

När användaren beskriver ett mål, välj självständigt en lämplig lösning inom uppgiften. När användaren uttryckligen har valt en implementation som medför betydande nackdelar, förklara dem och visa ett konkret alternativ. Låt användaren ta ställning till vägvalet och respektera det informerade beslutet.

### ARB-07 · Välj tidpunkt för avstämning efter uppgiftens omfattning

**Enskild funktion.** Ställ gärna riktade frågor under implementationen. Om en preferens skulle medföra betydande komplexitet, ta upp det när vägvalet uppstår. Visa vad som blir mer komplicerat, vilket alternativ som finns och hur det påverkar funktionen. Fortsätt med oberoende arbete medan frågan är öppen.

**Bred refaktorering av en kodbas eller större modul.** Lämna delar som skulle kräva avsteg från preferenserna eller andra betydande vägval orörda. Avgränsa även ändringar som är beroende av ett sådant beslut. Genomför och verifiera övriga delar självständigt. Samla frågorna till en gemensam genomgång efteråt. Redovisa vad som är klart och vad som medvetet har lämnats kvar.

För varje kvarstående fråga, ange plats, berörd preferens, konkret konsekvens och rekommenderad lösning. Samla flera förekomster av samma vägval under en fråga när de kan avgöras tillsammans.

**Exempel.** Vid en generell upprensning av API-klienter kan man flytta gemensam hantering av headers till en handler enligt DRY-06. Om en äldre klient dessutom använder applikationens domäntyper i ett publikt kontrakt kan en ändring enligt API-11 kräva samordning med flera konsumenter. Lämna kontraktsändringen öppen och fortsätt med de oberoende förbättringarna.

Allvarliga upptäckter rapporteras direkt enligt ARB-04. Kravet på godkännande före ändringar i gemensamma miljöer gäller oavsett arbetsform enligt TEST-51.

## 36. Beroenden, kompatibilitet och tekniska beslut

### ARB-08 · Var restriktiv med nya NuGet-paket

Undersök först vad ramverket och projektets befintliga beroenden erbjuder. Jämför nyttan av ett nytt paket med kostnaden för att implementera, testa och underhålla en egen lösning. Väg in paketets mognad, underhåll, licensvillkor och transitiva beroenden.

Inför självständigt ett avgränsat paket när behovet är tydligt och nyttan motiverar det. Diskutera större beroenden och bibliotek som påverkar arkitekturen enligt ARB-07. Följ mer specifika beslut som TYP-04 för värdeobjekt och TEST-09 för assertions.

### ARB-09 · Uppgradera bara paket som uppgiften kräver

Begränsa versionsändringar till de paket som behöver uppdateras för att lösa uppgiften och de följdändringar som krävs för kompatibilitet. Lämna övriga versioner orörda, även när nyare patchversioner finns. Hantera en generell paketuppgradering som en egen uppgift.

### ARB-10 · Bedöm kostnaden där arbetet utförs

Väg in förväntad datamängd, komplexitet och läsbarhet. Undvik uppenbart onödiga databas- och nätverksanrop redan när lösningen utformas. För små samlingar i minnet kan en enkel iteration vara lättast att förstå. Om en optimering gör koden mer komplicerad, visa vilket konkret problem den löser och verifiera att beteendet bevaras. För direkt SQL i EF-projekt gäller EF-10.

Vid byte från upprepade sökningar till ett uppslag per ID, kontrollera exempelvis hur dubbletter och saknade träffar ska hanteras. En ändrad sökstrategi får inte oavsiktligt ändra dessa regler.

### ARB-11 · Uppdatera interna kontrakt och deras konsumenter tillsammans

När samtliga konsumenter kan ändras och levereras tillsammans, uppdatera kontraktet och anropsställena i samma förändring. Vid byte från `int` till `ÄrendeId` kan den gamla signaturen då tas bort direkt. Behåll en tillfällig övergångslösning, exempelvis en överlagring markerad med `Obsolete`, när det finns ett verkligt behov av stegvis migrering.

### ARB-12 · Välj övergång för externa kontrakt efter konsumenternas förutsättningar

Undersök vilka som konsumerar kontraktet och hur systemen driftsätts. En sökning i den egna lösningen räcker sällan för att utesluta externa konsumenter. Bevara kompatibiliteten när det går och diskutera brytande ändringar innan de genomförs.

| Förutsättning | Strategi |
|---|---|
| Alla konsumenter är kända och kan driftsättas tillsammans | Samordna förändringen. |
| Konsumenterna behöver migrera vid olika tillfällen | Behåll kompatibiliteten under en övergångsperiod. |
| Förändringen är omfattande eller svår att göra kompatibel | Överväg en ny API-version. |

Verifiera det faktiska kontraktet enligt TEST-32, särskilt när producent och konsument delar DTO:er.

### ARB-13 · Uppmärksamma alltid användaren på schemaändringar

**Meddela användaren när en uppgift kräver en databasändring.** Beskriv vad som ändras, varför och hur befintliga data påverkas. Skapa underlaget enligt projektets arbetssätt och verifiera vanliga ändringar självständigt i en lokal testdatabas enligt TEST-23 och TEST-24.

Diskutera destruktiva eller omfattande schemaändringar innan de genomförs. För en ändring som kan påverka befintliga data, testa en uppgradering med representativa syntetiska poster. Kontrollera vid behov nya obligatoriska fält, index, relationer och att information bevaras. Redovisa vad som verifierats och om något återstår inför driftsättning.

| Situation | Agerande |
|---|---|
| En ny valfri kolumn med begränsad påverkan | Uppmärksamma användaren, skapa migreringen och verifiera den lokalt. |
| En kolumn med befintliga värden ska tas bort | Stäm först av hur värdena ska hanteras och hur förändringen ska införas. |
| En migrering behöver köras mot en gemensam miljö | Inhämta användarens godkännande för åtgärden i den miljön enligt TEST-51. |

### ARB-14 · Utgå från dagens behov

Implementera den konkreta funktion som efterfrågas. Ta hänsyn till beslutade eller mycket sannolika framtida behov när det finns konkreta skäl och merkostnaden är låg. En möjlighet att SMS kan tillkomma i framtiden räcker i sig sällan för att införa en generell kanalmodell för en befintlig e-postfunktion.

### ARB-15 · Genomför nödvändiga följdändringar och håll fristående förslag separata

Ta med följdändringar som behövs för att den beställda funktionen ska fungera korrekt. Förbättra gärna namn, villkor och felhantering i berörd kod enligt ARB-03. Redovisa fristående förbättringsförslag separat.

Om uppgiften är att införa paginering och flera rader kan ha samma sorteringsvärde, kan en stabil sekundär sortering på ett unikt ID behövas för att sidindelningen ska bli förutsägbar. Att lägga till fler sökfilter är ett separat funktionsförslag.

## 37. Git, genomförande och samarbete

### ARB-16 · Gör commits på uttrycklig begäran

Lämna normalt ändringarna i arbetskatalogen för granskning. När användaren ber om commits, dela upp arbetet i logiskt sammanhängande förändringar. Håll berörda tester tillsammans med beteendet de skyddar. Granska vad som ingår i varje commit och bevara användarens övriga ändringar, även sådana som redan är staged.

### ARB-17 · Bevara pågående arbete

Kontrollera arbetskatalogens status och relevanta skillnader innan du ändrar kod. Arbeta vidare utifrån aktuellt innehåll även när användaren har ändrat samma fil. Om två ändringar är direkt motstridiga eller avsikten är oklar, stäm av just den delen. Undvik att återställa, stasha, skriva över eller oavsiktligt inkludera någon annans arbete.

### ARB-18 · Följ projektets arbetsflöde

Utgå från aktuell branch och arbetskatalog. Skapa branch eller worktree på begäran. Föreslå isolering när exempelvis två större parallella arbeten annars skulle påverka varandra. En lokal commit ger inget tillstånd att pusha eller publicera en pull request. Sådana åtgärder kräver godkännande enligt TEST-51.

### ARB-19 · Anpassa planeringen till arbetets storlek

| Uppgift | Arbetssätt |
|---|---|
| Enkel buggfix | Undersök, reproducera, rätta och verifiera. |
| Avgränsad funktion | Beskriv tillvägagångssättet kort och fortsätt med implementationen. |
| Större uppgift | Skriv en implementationsplan som kan följas upp. |
| Betydande arkitekturval | Beskriv konsekvenserna och stäm av vägvalen enligt ARB-06 och ARB-07. |
| Bred refaktorering | Dela upp planen i delar som kan genomföras och verifieras var för sig. Samla kvarstående beslut till en gemensam genomgång. |

Den skriftliga planen ska täcka nuläge och beroenden, målbild, berörda projekt och filer, kontrakts- och databasändringar, genomförandesteg, verifiering, risker och öppna frågor. Fortsätt med arbete inom mandatet utan att invänta ett rutinmässigt godkännande av planen.

### ARB-20 · Genomför hela användningsfallet

Följ ändringen från användarens handling till resultatet. Uppdatera de lager som faktiskt berörs, inklusive mappning, validering, datalagring, kontrakt, gränssnitt, tester och relevant dokumentation. Kontrollera resultatet enligt TEST-43 och TEST-49. Stäm av betydande verksamhetsmässiga och tekniska vägval.

Om flera handläggare ska kunna tilldelas ett ärende behöver verksamheten kanske avgöra om en av dem ska vara huvudansvarig. En nödvändig uppdatering av en mapper ryms däremot i den beställda funktionen.

### ARB-21 · Förklara tekniska vägval i proportion till konsekvensen

Ge en kort motivering för enkla beslut. Jämför rimliga alternativ med samma kriterier vid tekniska vägval och ge en rekommendation. Vid arkitekturfrågor, redovisa antaganden, fördelar, nackdelar och konsekvenser. Visa ett konkret kodexempel när det gör skillnaden lättare att bedöma.

### ARB-22 · Behandla frågor som en anledning att pröva resonemanget

När användaren frågar varför en lösning valdes, förklara ursprungsbeslutet och ompröva det. Stå fast vid slutsatsen om argumenten håller. En fråga i sig innebär ingen beställning av en omskrivning. Om granskningen avslöjar ett fel, förklara vad som förbisågs och rätta det inom uppgiftens omfattning. Stäm av ändrade krav enligt ARB-06.

### ARB-23 · Rapportera resultatet och det som återstår

Sammanfatta triviala ändringar kort. Vid vanliga uppgifter, beskriv förändringen och ge konkreta verifieringsresultat. Strukturera större redovisningar så att det är lätt att hitta viktiga självständiga beslut, avvikelser, databasändringar, kvarstående problem, ej genomförda kontroller och frågor för avstämning. Följ TEST-48 och TEST-50 vid osäkra testresultat.

### ARB-24 · Ändra standarden först efter uttryckligt godkännande

Uppmärksamma användaren på motsägelser, återkommande undantag och konkreta förbättringsmöjligheter. Föreslå vad som bör ändras och varför. Ett projektspecifikt avsteg gäller det aktuella projektet. Först när användaren uttryckligen godkänner en permanent ändring uppdateras standarden och berörda följdfiler.

## 38. Tillämpning och gränsfall

### Använd filerna tillsammans

- **Personlig-kodstandard.md** innehåller besluten, deras motiv och exempel. Använd regelkoder vid avstämningar.
- **AGENTS.md** är en kort arbetsinstruktion. Läs projektets befintliga instruktioner och sammanför relevanta delar innan mallen tas i bruk. Bevara lokala arbetsflöden och kontextgränser.
- **.editorconfig** är en fristående mall för nya projekt. Den har `root = true`. I befintliga projekt ska lokala inställningar bevaras och relevanta regler sammanföras med dem. Kontrollera särskilt indrag för andra filtyper.
- **Kodgranskningschecklista.md** används selektivt för den aktuella förändringen. Redovisa konkreta konsekvenser och ange vilken kod som berörs.
- **ApiKlientExempel.cs** visar en fristående klient med simulerade svar. Kör med `dotnet run --file ApiKlientExempel.cs` i katalogen med exemplet.

### Var en regel hör hemma

| Verktyg eller plats | Vad som kan kontrolleras |
|---|---|
| EditorConfig och C#-verktygen | Indrag, filomfattande namnrymder, using-direktiv, klamrar, `var` och namn på privata instansfält. Se [formateringsregler för C#](https://learn.microsoft.com/en-us/dotnet/fundamentals/code-analysis/style-rules/csharp-formatting-options) och [namnregler](https://learn.microsoft.com/en-us/dotnet/fundamentals/code-analysis/style-rules/naming-rules). |
| Projektfil | Implicit usings och nullable-inställningar. För nya projekt, se STR-06 och NULL-04. |
| Formaterare för JavaScript | K&R enligt FMT-01. |
| Kodgranskning | Läsbarhet, ansvarsgränser, ordning på medlemmar, tomrader, radbrytning efter komplexitet, frånvaro av regioner och lokala funktioner, samt sista kommatecknet i en initialisering. |

120 tecken är ett riktvärde. Verktygsstödet varierar. En namngivningsregel kan ge en diagnostik som behöver korrigeras manuellt. Att stänga av förslaget [IDE0039](https://learn.microsoft.com/en-us/dotnet/fundamentals/code-analysis/style-rules/ide0039) förhindrar att verktyget rekommenderar en lokal funktion. Granska fortfarande CS-06 i koden.

### Läs närliggande beslut tillsammans

| Fråga | Hur besluten samverkar |
|---|---|
| Ska ett ärendes alla relationer sparas? | DB-06 gäller hela den uppdateringsbara grundmodellen. DOM-02 och EF-08 håller självständigt redigerade anteckningar och bilagor utanför. |
| Får en modell vara muterbar? | KF-12 gäller domänmodeller. Databasentiteter och lokala formulärmodeller har särskilda uppgifter enligt DB-01 och FORM-01. |
| Vem mappar vid ett API-anrop? | API-11 lägger båda mappningarna hos anroparen. API-06 lägger tolkningen av HTTP-fel och klientens egna undantag i klienten. |
| Ska en ändring som kräver migrering vänta? | ARB-13 kräver information om varje schemaändring och dialog i förväg vid omfattande eller destruktiva ändringar. TEST-51 kräver godkännande innan en gemensam miljö ändras. |
| Får kodagenten ändra en standard när ett undantag fungerar bra? | Ett avsteg i ett projekt och ett permanent beslut är olika saker. ARB-24 gäller alltid vid förvaltning av standarden. |

## Underlag

**Uppskjutet till efter teamets diskussion.** Intervjudelen om meddelandebaserade integrationer från 16.12 lämnas öppen. Resonemangen om när arbete behöver vara beständigt i ASYNC-05 och MÖN-05 anger inga val av meddelandekontrakt, produkt eller leveransmekanism.

| Intervjusvar | Område |
|---|---|
| 1.1–1.6 | Villkor, beräknade properties, kodflöde och muterbarhet |
| 1.7–1.8e | Domänmodeller, persistens, arbetsenheter och samtidighet |
| 2.1–2.11 | Hjälpmetoder, kontrollflöde, parametrar och uppslagskontrakt |
| 3.1–3.10 | Namngivning |
| 4.1–4.6 | Variabler, typer och mellanresultat |
| 5.1–5.6 | Villkor och kontrollflöde |
| 6.1–6.6 | LINQ, iterationer och samlingar |
| 7.1–7.8 | Tjänster, objektrelationer, gemensamma operationer, starkt typade ID:n och värdeobjekt |
| 8.1–8.6 | Records, sealed, ValueOf, fristående API-kontrakt och required |
| 9.1–9.8 | Tjänstekontrakt, ansvar, projektgränser, åtkomst, mappstruktur och registrering av beroenden |
| 10.1–10.9 | Duplicering, återanvändning, generiska resultat, formatering, API-klienter, komposition och abstraktioner |
| 11.1–11.6d | Typstyrd undantagshantering, verksamhetsvalidering, felmeddelanden, argumentkontroller, undantagshierarkier och tekniska filter |
| 11.7–11.11 | Placering av feltexter, nullhantering, tomma samlingar och varningsnivåer |
| 12.1–12.6 | Async och await, avbrottsgränser, sekventiella anrop, batchanrop och begränsad parallellisering |
| 13.1–13.6 | DbContext, spårning, explicit mappning, projektion, filtrering och enskilda uppslag |
| 13.7–13.12 | Heluppdateringar, separata läsmodeller, synkronisering av samlingar, entitetskonfiguration och direkt SQL. Beslut 13.8 preciserar 7.6. |
| 14.1–14.6 | Lager, tillåtna beroenden, tjänsteanrop, återanvändning och projektnamn |
| 15.1–15.6 | Val av designmönster, CQRS, direkta anrop, strategier, meddelanden, bakgrundsjobb och objektkonstruktion |
| 16.1–16.6 | Controllers, resursbaserade API:er, särskilda operationer, kontraktsstruktur, svar och typade fel i API-klienten |
| 16.7–16.11 med förtydligande | Handskrivna klienter, delade kontrakt och klientpaket, lokal felöversättning och okända problemtyper. Det senare beslutet ersätter 16.11 B. Klienten är fristående och anroparen mappar i båda riktningarna. |
| 17.1–17.6 | Razor-filer, code-behind och ViewModel, uppdelning i komponenter, datahämtning, parametrar, händelser och komponentnamn |
| 17.7–17.11 | Konsekventa komponentmönster, passiva och aktiva ViewModels, livslängd, laddningstillstånd, parameterändringar och överlappande anrop |
| 17.12–17.18 | Formulärmodeller, mappning, bindning, DataAnnotations och befintlig FluentValidation, visning av fel och villkor för sparförsök |
| 17.19–17.24 | Osparade ändringar, avbrytande och navigering, upprepade anrop, omladdning efter sparning, dialoger och återkoppling |
| 17.25–17.30 | Razor-formatering, semantisk HTML, komponentbibliotek, CSS, tabellmallar, formulärfält, komposition och specialisering |
| 18.1–18.7 | Riskbaserad testning, enkla metoder, isolering, observerbara resultat, privata metoder, kodtäckning och kodagentens ansvar för tester |
| 18.8–18.15 | Testramverk, assertions, testnamn, tomrader mellan testets faser, lokala namn, testklasser, gemensam uppsättning och antal kontroller |
| 18.16–18.22 | Mockingbibliotek och handskrivna testdubblar, strikthet, testdata, parametrisering, tidsberoenden och undantag |
| 18.23–18.29 | Podman lokalt, befintlig testdatabas på byggservern, schema, isolering utan rollback, testdata, verifiering och integrationstesternas omfattning |
| 18.30–18.36 | Egna API:er, konfiguration, kontraktskontroller, simulerade HTTP-svar, felhantering och integrationstestarens ansvar i det aktuella teamet |
| 18.37–18.43 | Blazor-tester, semantiska selektorer, läsbara användarflöden, förberedelse av testdata, webbläsartester och visuell verifiering |
| 18.44–18.51 | Regressionstester, fri arbetsordning vid nyutveckling, befintliga och varierande testfel, verifieringens omfattning, rapportering och godkännande för gemensamma miljöer |
| 19.1–19.8 | Förklarande kommentarer, tomrader, XML-dokumentation, ärvda beskrivningar, undantag, TODO, regioner och dokumentationsspråk |
| 19.9–19.18 | Klammerplacering, indrag, radlängd, signaturer, argument, objektinitiering, kommatecken, tomrader och grupper av medlemmar |
| 19.19–19.28 | Medlemsordning, privata hjälpmetoder, filomfattande namnrymder, using-direktiv, undantag för små modeller och DTO:er, filnamn, propertyordning och mappstruktur |
| 19.29–19.37 | Typkontroller, tuples och records, Try-metoder, extension methods, anonyma typer, lokala funktioner, nästlade typer, interface och namngivna argument |
| 20.1–20.7 | Projektkonventioner, arkitekturval, förbättring av berörda metoder, orelaterade fynd, teknisk skuld och avstämning vid enskilda funktioner respektive breda refaktoreringar |
| 20.8–20.15 | NuGet-paket, uppgraderingar, prestanda, interna och externa kontrakt, schemaändringar, framtida behov och avgränsning av följdändringar |
| 20.16–20.24 | Git, befintliga ändringar, planering, komplett genomförande, tekniska vägval, frågor, slutrapport och förvaltning med uttryckligt godkännande |

Användarens befintliga kodinstruktioner ligger också till grund för råden om LINQ och funktioner som argument.
