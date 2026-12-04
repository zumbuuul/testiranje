using app.DTO;

namespace EPS.Playwright.Tests.Infrastructure;

public abstract class ApiTestBase : PlaywrightTest
{
    private const string ApiBaseUrl = "http://localhost:3000";
    private readonly HashSet<long> _consumerIds = [];
    private readonly HashSet<string> _meterSerials = [];
    private readonly HashSet<long> _measurementIds = [];
    private readonly HashSet<long> _faultIds = [];
    private readonly HashSet<long> _stateIds = [];
    private readonly HashSet<string> _billNumbers = [];
    private IAPIRequestContext _api = null!;

    protected IAPIRequestContext Api => _api;

    [SetUp]
    public async Task CreateApiContextAsync()
    {
        _api = await Playwright.APIRequest.NewContextAsync(new APIRequestNewContextOptions
        {
            BaseURL = ApiBaseUrl,
            ExtraHTTPHeaders = new Dictionary<string, string> { ["Accept"] = "application/json" }
        });
    }

    [TearDown]
    public async Task CleanCreatedRecordsAsync()
    {
        try
        {
            foreach (var number in _billNumbers)
            {
                await DeleteIfPresentAsync($"/api/racuni/{Uri.EscapeDataString(number)}");
            }

            foreach (var id in _faultIds)
            {
                await DeleteIfPresentAsync($"/api/kvarovi/{id}");
            }

            foreach (var id in _measurementIds)
            {
                await DeleteIfPresentAsync($"/api/merenja/{id}");
            }

            foreach (var serial in _meterSerials)
            {
                await DeleteIfPresentAsync($"/api/brojila/{Uri.EscapeDataString(serial)}");
            }

            foreach (var id in _consumerIds)
            {
                await DeleteIfPresentAsync($"/api/potrosaci/{id}");
            }

            foreach (var id in _stateIds)
            {
                await DeleteIfPresentAsync($"/api/stanja/{id}");
            }
        }
        finally
        {
            await _api.DisposeAsync();
        }
    }

    protected async Task<long> CreateConsumerAsync(PotrosacSaveDto? dto = null)
    {
        dto ??= ValidHousehold();
        var response = await PostAsync("/api/potrosaci", dto);
        Assert.That(response.Status, Is.EqualTo(201), await response.TextAsync());
        var id = (await response.JsonAsync())!.Value.GetProperty("id").GetInt64();
        _consumerIds.Add(id);
        return id;
    }

    protected async Task<string> CreateMeterAsync(BrojiloSaveDto? dto = null)
    {
        dto ??= ValidMeter();
        var response = await PostAsync("/api/brojila", dto);
        Assert.That(response.Status, Is.EqualTo(201), await response.TextAsync());
        var serial = (await response.JsonAsync())!.Value.GetProperty("serijskiBroj").GetString()!;
        _meterSerials.Add(serial);
        return serial;
    }

    protected async Task<(long ConsumerId, string Serial)> CreateLinkedMeterAsync()
    {
        var consumerId = await CreateConsumerAsync();
        var serial = await CreateMeterAsync();
        var response = await PostAsync($"/api/potrosaci/{consumerId}/brojila", new { serijskiBroj = serial });
        Assert.That(response.Status, Is.EqualTo(204), await response.TextAsync());
        return (consumerId, serial);
    }

    protected async Task<(long ConsumerId, string Serial, long MeasurementId, string BillNumber)> CreateMeasurementScenarioAsync()
    {
        var (consumerId, serial) = await CreateLinkedMeterAsync();
        var response = await PostAsync("/api/merenja", ValidMeasurement(serial));
        Assert.That(response.Status, Is.EqualTo(201), await response.TextAsync());
        var id = (await response.JsonAsync())!.Value.GetProperty("id").GetInt64();
        _measurementIds.Add(id);

        var billResponse = await Api.GetAsync($"/api/merenja/{id}/racun");
        Assert.That(billResponse.Status, Is.EqualTo(200), await billResponse.TextAsync());
        var billNumber = (await billResponse.JsonAsync())!.Value.GetProperty("brojRacuna").GetString()!;
        _billNumbers.Add(billNumber);
        return (consumerId, serial, id, billNumber);
    }

    protected async Task<(long ConsumerId, string Serial, long MeasurementId)> CreateMeasurementWithoutBillAsync()
    {
        var scenario = await CreateMeasurementScenarioAsync();
        await DeleteIfPresentAsync($"/api/racuni/{Uri.EscapeDataString(scenario.BillNumber)}");
        _billNumbers.Remove(scenario.BillNumber);
        return (scenario.ConsumerId, scenario.Serial, scenario.MeasurementId);
    }

    protected async Task<long> CreateFaultAsync(long consumerId, string serial)
    {
        var response = await PostAsync("/api/kvarovi", ValidFault(consumerId, serial));
        Assert.That(response.Status, Is.EqualTo(201), await response.TextAsync());
        var id = (await response.JsonAsync())!.Value.GetProperty("id").GetInt64();
        _faultIds.Add(id);
        return id;
    }

    protected async Task<long> CreateStateAsync(StanjeSaveDto? dto = null)
    {
        var response = await PostAsync("/api/stanja", dto ?? ValidState());
        Assert.That(response.Status, Is.EqualTo(201), await response.TextAsync());
        var id = (await response.JsonAsync())!.Value.GetProperty("id").GetInt64();
        _stateIds.Add(id);
        return id;
    }

    protected async Task<string> CreateBillAsync(long consumerId, long measurementId)
    {
        var response = await PostAsync("/api/racuni", ValidBill(consumerId, measurementId));
        Assert.That(response.Status, Is.EqualTo(201), await response.TextAsync());
        var number = (await response.JsonAsync())!.Value.GetProperty("brojRacuna").GetString()!;
        _billNumbers.Add(number);
        return number;
    }

    protected async Task<IAPIResponse> PostAsync(string path, object data) =>
        await Api.PostAsync(path, new APIRequestContextOptions { DataObject = data });

    protected async Task<IAPIResponse> PutAsync(string path, object data) =>
        await Api.PutAsync(path, new APIRequestContextOptions { DataObject = data });

    protected static PotrosacSaveDto ValidHousehold() => new()
    {
        Tip = "DOMACINSTVO",
        Email = $"eps-{Guid.NewGuid():N}@example.test",
        Telefon = "06" + UniqueDigits(8),
        Adresa = "Test adresa",
        Grad = "Beograd",
        Status = "AKTIVAN",
        KategorijaTarife = "PLAVA",
        Domacinstvo = new DomacinstvoDto { Jmbg = UniqueDigits(13), Ime = "API", Prezime = Unique("Potrosac")[..25] }
    };

    protected static PotrosacSaveDto ValidCompany() => new()
    {
        Tip = "FIRMA",
        Email = $"eps-{Guid.NewGuid():N}@example.test",
        Telefon = "06" + UniqueDigits(8),
        Adresa = "Test adresa firme",
        Grad = "Novi Sad",
        Status = "AKTIVAN",
        KategorijaTarife = "CRVENA",
        Firma = new FirmaDto { Naziv = Unique("EPS API Firma"), Pib = UniqueDigits(9) }
    };

    protected static BrojiloSaveDto ValidMeter() => new()
    {
        SerijskiBroj = Unique("EPS-API-METER"),
        DatumInstalacije = DateTime.SpecifyKind(DateTime.UtcNow.Date.AddDays(-20), DateTimeKind.Unspecified),
        Status = "AKTIVNO",
        Lokacija = "API test lokacija",
        KoeficijentMnozenja = 1m,
        TipoviBrojila = ["JEDNOFAZNO"],
        DatumiZamene = []
    };

    protected static MerenjeSaveDto ValidMeasurement(string serial) => new()
    {
        SerijskiBroj = serial,
        DatumVremeMerenja = DateTime.SpecifyKind(DateTime.UtcNow.AddMinutes(-2), DateTimeKind.Unspecified),
        PotrosnjaAktivna = 12.5m,
        PotrosnjaReaktivna = 2.5m,
        Snaga = 1.5m,
        Napon = 230m,
        Struja = 5m,
        TipMerenja = "PERIODICNO",
        TipIzvora = "RUCNO_OCITAVANJE",
        IsValidirano = "NE",
        Komentar = "API test"
    };

    protected static KvarSaveDto ValidFault(long consumerId, string serial) => new()
    {
        SerijskiBroj = serial,
        PotrosacId = consumerId,
        DatumPrijave = DateTime.SpecifyKind(DateTime.UtcNow.AddHours(-3), DateTimeKind.Unspecified),
        TipKvara = "API_TEST_KVAR",
        OpisProblema = "Opis testnog kvara",
        Status = "PRIJAVLJEN",
        Prioritet = "SREDNJI",
        NadlezniTim = "API tim",
        Komentar = "API test"
    };

    protected static StanjeSaveDto ValidState() => new()
    {
        DatumIVreme = DateTime.SpecifyKind(DateTime.UtcNow, DateTimeKind.Unspecified),
        Lokacija = Unique("EPS API lokacija"),
        NaponskiNivo = 110m,
        Status = "STABILNO",
        Transformator = Unique("EPS API transformator"),
        Komentar = "API test",
        UkupnaPotrosnja = 10m,
        Gubitak = 1m,
        DistribuiranaEnergija = 9m,
        ProizvedenaEnergija = 10m
    };

    protected static RacunSaveDto ValidBill(long consumerId, long measurementId)
    {
        var today = DateTime.SpecifyKind(DateTime.UtcNow.Date, DateTimeKind.Unspecified);
        return new RacunSaveDto
        {
            BrojRacuna = Unique("EPS-API-BILL"),
            PotrosacId = consumerId,
            MerenjeId = measurementId,
            DatumIzdavanja = today,
            RokPlacanja = today.AddDays(20),
            PeriodPotrosnjeOd = new DateTime(today.Year, today.Month, 1),
            PeriodPotrosnjeDo = today,
            IznosBezPdv = 100m,
            Pdv = 20m,
            Status = "POSLAT",
            NacinPlacanja = "UPLATNICA",
            Komentar = "API test"
        };
    }

    protected static string Unique(string prefix) => $"{prefix}-{Guid.NewGuid():N}";

    protected static string UniqueDigits(int length)
    {
        while (true)
        {
            var digits = new string(Guid.NewGuid().ToString("N").Where(char.IsDigit).ToArray());
            if (digits.Length >= length)
            {
                return digits[..length];
            }
        }
    }

    private async Task DeleteIfPresentAsync(string path)
    {
        var response = await Api.DeleteAsync(path);
        Assert.That(response.Status, Is.AnyOf(204, 404), $"DELETE {path} returned {response.Status}: {await response.TextAsync()}");
    }
}
