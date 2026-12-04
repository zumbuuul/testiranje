using System.Text.Json;

namespace EPS.Playwright.Tests.Infrastructure;

public abstract class E2eTestBase : PageTest
{
    protected const string ApiBaseUrl = "http://localhost:3000";
    protected const string FrontendBaseUrl = "http://localhost:5173";
    private IAPIRequestContext _api = null!;
    private readonly HashSet<long> _consumerIds = [];
    private readonly HashSet<string> _meterSerials = [];
    private readonly HashSet<long> _measurementIds = [];
    private readonly HashSet<long> _faultIds = [];
    private readonly HashSet<long> _stateIds = [];
    private readonly HashSet<string> _billNumbers = [];

    protected IAPIRequestContext Api => _api;

    public override BrowserNewContextOptions ContextOptions() => new()
    {
        BaseURL = FrontendBaseUrl,
        ViewportSize = new() { Width = 1440, Height = 1100 }
    };

    [SetUp]
    public async Task SetUpE2eAsync()
    {
        _api = await Playwright.APIRequest.NewContextAsync(new APIRequestNewContextOptions
        {
            BaseURL = ApiBaseUrl,
            ExtraHTTPHeaders = new Dictionary<string, string> { ["Accept"] = "application/json" }
        });

        await Context.Tracing.StartAsync(new TracingStartOptions
        {
            Screenshots = true,
            Snapshots = true,
            Sources = true
        });
    }

    [TearDown]
    public async Task TearDownE2eAsync()
    {
        try
        {
            foreach (var number in _billNumbers)
                await DeleteIfPresentAsync($"/api/racuni/{Uri.EscapeDataString(number)}");
            foreach (var id in _faultIds)
                await DeleteIfPresentAsync($"/api/kvarovi/{id}");
            foreach (var id in _measurementIds)
                await DeleteIfPresentAsync($"/api/merenja/{id}");
            foreach (var serial in _meterSerials)
                await DeleteIfPresentAsync($"/api/brojila/{Uri.EscapeDataString(serial)}");
            foreach (var id in _consumerIds)
                await DeleteIfPresentAsync($"/api/potrosaci/{id}");
            foreach (var id in _stateIds)
                await DeleteIfPresentAsync($"/api/stanja/{id}");
        }
        finally
        {
            var failed = TestContext.CurrentContext.Result.Outcome.Status == NUnit.Framework.Interfaces.TestStatus.Failed;
            string? tracePath = null;
            if (failed)
            {
                var traceDirectory = Path.Combine(TestContext.CurrentContext.WorkDirectory, "traces");
                Directory.CreateDirectory(traceDirectory);
                var testName = new string(TestContext.CurrentContext.Test.Name.Where(char.IsLetterOrDigit).ToArray());
                tracePath = Path.Combine(traceDirectory, $"{testName}.zip");
            }

            await Context.Tracing.StopAsync(new TracingStopOptions { Path = tracePath });
            await _api.DisposeAsync();
        }
    }

    protected async Task<(long ConsumerId, string Serial)> PrepareLinkedMeterAsync()
    {
        var household = Unique("E2E");
        var consumerResponse = await _api.PostAsync("/api/potrosaci", new APIRequestContextOptions
        {
            DataObject = new
            {
                tip = "DOMACINSTVO",
                email = $"{Guid.NewGuid():N}@example.test",
                telefon = "06" + UniqueDigits(8),
                adresa = "E2E test adresa",
                grad = "Beograd",
                status = "AKTIVAN",
                kategorijaTarife = "PLAVA",
                domacinstvo = new { jmbg = UniqueDigits(13), ime = "E2E", prezime = household }
            }
        });
        Assert.That(consumerResponse.Status, Is.EqualTo(201), await consumerResponse.TextAsync());
        var consumerId = (await consumerResponse.JsonAsync())!.Value.GetProperty("id").GetInt64();
        _consumerIds.Add(consumerId);

        var serial = Unique("E2E-METER");
        var meterResponse = await _api.PostAsync("/api/brojila", new APIRequestContextOptions
        {
            DataObject = new
            {
                serijskiBroj = serial,
                datumInstalacije = DateTime.SpecifyKind(DateTime.UtcNow.Date.AddDays(-10), DateTimeKind.Unspecified),
                status = "AKTIVNO",
                lokacija = "E2E test lokacija",
                koeficijentMnozenja = 1m,
                tipoviBrojila = new[] { "JEDNOFAZNO" },
                datumiZamene = Array.Empty<DateTime>()
            }
        });
        Assert.That(meterResponse.Status, Is.EqualTo(201), await meterResponse.TextAsync());
        _meterSerials.Add(serial);

        var linkResponse = await _api.PostAsync($"/api/potrosaci/{consumerId}/brojila", new APIRequestContextOptions
        {
            DataObject = new { serijskiBroj = serial }
        });
        Assert.That(linkResponse.Status, Is.EqualTo(204), await linkResponse.TextAsync());
        return (consumerId, serial);
    }

    protected async Task<(long ConsumerId, string Serial, long MeasurementId)> PrepareMeasurementWithoutBillAsync()
    {
        var (consumerId, serial) = await PrepareLinkedMeterAsync();
        var measurementResponse = await _api.PostAsync("/api/merenja", new APIRequestContextOptions
        {
            DataObject = ValidMeasurement(serial)
        });
        Assert.That(measurementResponse.Status, Is.EqualTo(201), await measurementResponse.TextAsync());
        var measurementId = (await measurementResponse.JsonAsync())!.Value.GetProperty("id").GetInt64();
        _measurementIds.Add(measurementId);

        var billResponse = await _api.GetAsync($"/api/merenja/{measurementId}/racun");
        Assert.That(billResponse.Status, Is.EqualTo(200), await billResponse.TextAsync());
        var billNumber = (await billResponse.JsonAsync())!.Value.GetProperty("brojRacuna").GetString()!;
        _billNumbers.Add(billNumber);
        await DeleteIfPresentAsync($"/api/racuni/{Uri.EscapeDataString(billNumber)}");
        _billNumbers.Remove(billNumber);
        return (consumerId, serial, measurementId);
    }

    protected void TrackCreated(string resource, JsonElement json)
    {
        switch (resource)
        {
            case "potrosaci": _consumerIds.Add(json.GetProperty("id").GetInt64()); break;
            case "brojila": _meterSerials.Add(json.GetProperty("serijskiBroj").GetString()!); break;
            case "merenja": _measurementIds.Add(json.GetProperty("id").GetInt64()); break;
            case "racuni": _billNumbers.Add(json.GetProperty("brojRacuna").GetString()!); break;
            case "kvarovi": _faultIds.Add(json.GetProperty("id").GetInt64()); break;
            case "stanja": _stateIds.Add(json.GetProperty("id").GetInt64()); break;
        }
    }

    protected static string Unique(string prefix) => $"{prefix}-{Guid.NewGuid():N}";

    protected static string UniqueDigits(int length)
    {
        while (true)
        {
            var digits = new string(Guid.NewGuid().ToString("N").Where(char.IsDigit).ToArray());
            if (digits.Length >= length) return digits[..length];
        }
    }

    private static object ValidMeasurement(string serial) => new
    {
        serijskiBroj = serial,
        datumVremeMerenja = DateTime.SpecifyKind(DateTime.UtcNow.AddMinutes(-2), DateTimeKind.Unspecified),
        potrosnjaAktivna = 12.5m,
        potrosnjaReaktivna = 2.5m,
        snaga = 1.5m,
        napon = 230m,
        struja = 5m,
        tipMerenja = "PERIODICNO",
        tipIzvora = "RUCNO_OCITAVANJE",
        isValidirano = "NE",
        komentar = "E2E priprema"
    };

    private async Task DeleteIfPresentAsync(string path)
    {
        var response = await _api.DeleteAsync(path);
        Assert.That(response.Status, Is.AnyOf(204, 404), $"DELETE {path} returned {response.Status}: {await response.TextAsync()}");
    }
}
