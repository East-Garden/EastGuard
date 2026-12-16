#:property PublishAot=false
// Kör med .NET 10 eller senare: dotnet run --file ApiKlientExempel.cs
// Alla svar genereras i minnet. Inga anrop lämnar processen.
using System;
using System.Net;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

// Här syns hela kedjan. I en applikation kan modulen registrera den via DI.
using var httpClient = new HttpClient(new AnropsIdHandler(new SimuleratApi()))
{
    BaseAddress = new Uri("https://exempel.invalid/")
};

var klient = new ÄrendeKlient(httpClient);
var loggadKlient = new LoggadÄrendeKlient(klient);

Console.WriteLine("1. Giltigt svar");
var ärende = await loggadKlient.FindÄrendeByIdAsync(1, CancellationToken.None);

if (ärende == null || ärende.Id != 1)
{
    throw new InvalidOperationException("Förväntade ett ärende med ID 1.");
}

Console.WriteLine("2. Ärendet saknas");
var saknatÄrende = await loggadKlient.FindÄrendeByIdAsync(2, CancellationToken.None);

if (saknatÄrende != null)
{
    throw new InvalidOperationException("Förväntade att en utebliven träff skulle ge null.");
}

Console.WriteLine("3. Trasig JSON");

try
{
    await loggadKlient.FindÄrendeByIdAsync(3, CancellationToken.None);
    throw new InvalidOperationException("Förväntade att ett ogiltigt svar skulle ge JsonException.");
}
catch (JsonException)
{
    Console.WriteLine("   Anroparen fick fortfarande det ursprungliga felet.");
}

Console.WriteLine("4. Okänd problemtyp");

try
{
    await loggadKlient.FindÄrendeByIdAsync(4, CancellationToken.None);
    throw new InvalidOperationException("Förväntade ett oväntat API-svar.");
}
catch (UnexpectedApiResponseException exception)
{
    if (exception.StatusCode != HttpStatusCode.Conflict ||
        exception.ProblemType != "https://exempel.invalid/problems/ny-konflikt")
    {
        throw new InvalidOperationException("Feldetaljer saknas.", exception);
    }

    Console.WriteLine("   Anroparen fick ett integrationsfel med bevarade detaljer.");
}

// Klientens eget interface använder API:ets ID-format och svarstyp.
public interface IÄrendeKlient
{
    Task<ÄrendeDto?> FindÄrendeByIdAsync(int id, CancellationToken cancellationToken);
}

// Det externa API:ets kontrakt.
public sealed record ÄrendeDto
{
    public required int Id { get; init; }
}

internal sealed record ApiProblem(string? Type);

public sealed class UnexpectedApiResponseException(HttpStatusCode statusCode, string? problemType)
    : Exception($"Oväntat API-svar med HTTP-status {(int)statusCode}.")
{
    public HttpStatusCode StatusCode { get; } = statusCode;
    public string? ProblemType { get; } = problemType;
}

// Klienten vet vad en utebliven träff betyder för just detta API.
internal sealed class ÄrendeKlient(HttpClient httpClient) : IÄrendeKlient
{
    public async Task<ÄrendeDto?> FindÄrendeByIdAsync(
        int id,
        CancellationToken cancellationToken)
    {
        var sökväg = $"arenden/{id}";
        using var response = await httpClient.GetAsync(sökväg, cancellationToken);

        if (response.StatusCode == HttpStatusCode.NotFound)
        {
            return null;
        }

        if (!response.IsSuccessStatusCode &&
            response.Content.Headers.ContentType?.MediaType == "application/problem+json")
        {
            var problem = await response.Content.ReadFromJsonAsync<ApiProblem>(
                cancellationToken: cancellationToken);

            // Uppslaget har inga kända verksamhetsfel utöver den hanterade 404:an.
            throw new UnexpectedApiResponseException(response.StatusCode, problem?.Type);
        }

        response.EnsureSuccessStatusCode();

        var dto = await response.Content.ReadFromJsonAsync<ÄrendeDto>(
            cancellationToken: cancellationToken);

        if (dto == null)
        {
            throw new JsonException("API:t returnerade ett tomt ärende.");
        }

        return dto;
    }
}

// En decorator omger en hel operation. Den behöver ingen kunskap om HTTP.
internal sealed class LoggadÄrendeKlient(IÄrendeKlient klient) : IÄrendeKlient
{
    public async Task<ÄrendeDto?> FindÄrendeByIdAsync(
        int id,
        CancellationToken cancellationToken)
    {
        try
        {
            var ärende = await klient.FindÄrendeByIdAsync(id, cancellationToken);
            var resultat = ärende == null ? "Ingen träff" : "Träff";

            Console.WriteLine($"   Uppslag: {resultat}");

            return ärende;
        }
        catch (OperationCanceledException)
        {
            Console.WriteLine("   Uppslag: Avbrutet");
            throw;
        }
        catch (Exception exception)
        {
            Console.WriteLine($"   Uppslag: Misslyckades ({exception.GetType().Name})");
            throw;
        }
    }
}

// Det simulerade API:t förväntar sig ett unikt anrops-ID per HTTP-begäran.
// Console.WriteLine används för att synliggöra ordningen i demonstrationen.
internal sealed class AnropsIdHandler(HttpMessageHandler nästa) : DelegatingHandler(nästa)
{
    protected override async Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request,
        CancellationToken cancellationToken)
    {
        var anropsId = Guid.NewGuid().ToString("N");
        request.Headers.Add("X-Anrops-Id", anropsId);

        var response = await base.SendAsync(request, cancellationToken);
        Console.WriteLine($"   HTTP: {(int)response.StatusCode}");

        return response;
    }
}

// Ersätter nätverkstransporten. Kontrollerar att handlern har lagt till headern.
internal sealed class SimuleratApi : HttpMessageHandler
{
    protected override Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (!request.Headers.Contains("X-Anrops-Id"))
        {
            throw new InvalidOperationException("Anrops-ID saknas.");
        }

        var response = request.RequestUri?.AbsolutePath switch
        {
            "/arenden/1" => new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = JsonContent.Create(new ÄrendeDto { Id = 1 })
            },
            "/arenden/2" => new HttpResponseMessage(HttpStatusCode.NotFound),
            "/arenden/3" => new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent("{", Encoding.UTF8, "application/json")
            },
            "/arenden/4" => new HttpResponseMessage(HttpStatusCode.Conflict)
            {
                Content = new StringContent(
                    """{"type":"https://exempel.invalid/problems/ny-konflikt","status":409}""",
                    Encoding.UTF8,
                    "application/problem+json")
            },
            _ => throw new InvalidOperationException("Okänd sökväg i demonstrationen.")
        };

        return Task.FromResult(response);
    }
}
