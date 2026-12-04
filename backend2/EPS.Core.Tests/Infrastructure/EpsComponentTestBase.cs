using app.DTO;
using app.Persistence;
using app.Services;

namespace EPS.Core.Tests.Infrastructure;

[NonParallelizable]
public abstract class EpsComponentTestBase
{
    private NHibernateSessionFactoryProvider _sessionFactoryProvider = null!;
    private HashSet<long> _consumerIds = [];
    private HashSet<string> _meterSerials = [];
    private HashSet<long> _measurementIds = [];
    private HashSet<long> _faultIds = [];
    private HashSet<long> _stateIds = [];
    private HashSet<string> _billNumbers = [];

    protected PotrosacService Potrosaci { get; private set; } = null!;
    protected BrojiloService Brojila { get; private set; } = null!;
    protected MerenjeService Merenja { get; private set; } = null!;
    protected RacunService Racuni { get; private set; } = null!;
    protected KvarService Kvarovi { get; private set; } = null!;
    protected StanjeService Stanja { get; private set; } = null!;

    [OneTimeSetUp]
    public void InitializeServices()
    {
        var connectionString = TestConnectionString.Read();
        _sessionFactoryProvider = new NHibernateSessionFactoryProvider(new PostgresPersistenceOptions(connectionString));
        Potrosaci = new PotrosacService(_sessionFactoryProvider);
        Brojila = new BrojiloService(_sessionFactoryProvider);
        Merenja = new MerenjeService(_sessionFactoryProvider);
        Racuni = new RacunService(_sessionFactoryProvider);
        Kvarovi = new KvarService(_sessionFactoryProvider);
        Stanja = new StanjeService(_sessionFactoryProvider);
    }

    [SetUp]
    public void StartCreatedRecordTracking()
    {
        _consumerIds = [];
        _meterSerials = [];
        _measurementIds = [];
        _faultIds = [];
        _stateIds = [];
        _billNumbers = [];
    }

    [TearDown]
    public async Task DeleteCreatedRecords()
    {
        if (_billNumbers.Count == 0 && _faultIds.Count == 0 && _measurementIds.Count == 0 &&
            _consumerIds.Count == 0 && _meterSerials.Count == 0 && _stateIds.Count == 0)
        {
            return;
        }

        using var session = _sessionFactoryProvider.OpenSession();
        using var transaction = session.BeginTransaction();

        foreach (var billNumber in _billNumbers)
        {
            await DeleteByValueAsync(session, "DELETE FROM racun WHERE broj_racuna = :value", billNumber);
        }

        foreach (var faultId in _faultIds)
        {
            await DeleteByValueAsync(session, "DELETE FROM kvar WHERE id = :value", faultId);
        }

        foreach (var measurementId in _measurementIds)
        {
            await DeleteByValueAsync(session, "DELETE FROM racun WHERE merenje_id = :value", measurementId);
            await DeleteByValueAsync(session, "DELETE FROM merenje WHERE id = :value", measurementId);
        }

        foreach (var consumerId in _consumerIds)
        {
            await DeleteByValueAsync(session, "DELETE FROM potrosac_brojilo_veza WHERE potrosac_id = :value", consumerId);
        }

        foreach (var serial in _meterSerials)
        {
            await DeleteByValueAsync(session, "DELETE FROM potrosac_brojilo_veza WHERE serijski_broj = :value", serial);
            await DeleteByValueAsync(session, "DELETE FROM mehanicko WHERE serijski_broj = :value", serial);
            await DeleteByValueAsync(session, "DELETE FROM pametno WHERE serijski_broj = :value", serial);
            await DeleteByValueAsync(session, "DELETE FROM trofazno WHERE serijski_broj = :value", serial);
            await DeleteByValueAsync(session, "DELETE FROM rasvetno WHERE serijski_broj = :value", serial);
            await DeleteByValueAsync(session, "DELETE FROM datum_zamene WHERE serijski_broj = :value", serial);
            await DeleteByValueAsync(session, "DELETE FROM tip_brojila WHERE serijski_broj = :value", serial);
            await DeleteByValueAsync(session, "DELETE FROM brojilo WHERE serijski_broj = :value", serial);
        }

        foreach (var consumerId in _consumerIds)
        {
            await DeleteByValueAsync(session, "DELETE FROM domacinstvo WHERE id = :value", consumerId);
            await DeleteByValueAsync(session, "DELETE FROM firma WHERE id = :value", consumerId);
            await DeleteByValueAsync(session, "DELETE FROM potrosac WHERE id = :value", consumerId);
        }

        foreach (var stateId in _stateIds)
        {
            await DeleteByValueAsync(session, "DELETE FROM stanje WHERE id = :value", stateId);
        }

        await transaction.CommitAsync();
    }

    [OneTimeTearDown]
    public void DisposeServices()
    {
        _sessionFactoryProvider?.Dispose();
    }

    protected static string Unique(string prefix) => $"{prefix}-{Guid.NewGuid():N}";

    protected static DateTime CurrentTimestamp => DateTime.SpecifyKind(DateTime.UtcNow, DateTimeKind.Unspecified);

    protected static DateTime CurrentDate => CurrentTimestamp.Date;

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

    protected static PotrosacSaveDto ValidDomacinstvo() => new()
    {
        Tip = "DOMACINSTVO",
        Email = $"eps-{Guid.NewGuid():N}@example.test",
        Telefon = "06" + UniqueDigits(8),
        Adresa = "Test adresa",
        Grad = "Beograd",
        Komentar = "NUnit komponentni test",
        Status = "AKTIVAN",
        KategorijaTarife = "PLAVA",
        Domacinstvo = new DomacinstvoDto
        {
            Jmbg = UniqueDigits(13),
            Ime = "Test",
            Prezime = Unique("Potrosac")[..25]
        }
    };

    protected static PotrosacSaveDto ValidFirma() => new()
    {
        Tip = "FIRMA",
        Email = $"eps-{Guid.NewGuid():N}@example.test",
        Telefon = "06" + UniqueDigits(8),
        Adresa = "Test adresa firme",
        Grad = "Novi Sad",
        Status = "AKTIVAN",
        KategorijaTarife = "CRVENA",
        Firma = new FirmaDto
        {
            Naziv = Unique("EPS Test Firma"),
            Pib = UniqueDigits(9)
        }
    };

    protected static BrojiloSaveDto ValidBrojilo(string? serial = null) => new()
    {
        SerijskiBroj = serial ?? Unique("EPS-METER"),
        DatumInstalacije = CurrentDate.AddDays(-30),
        Status = "AKTIVNO",
        Lokacija = "Test lokacija",
        KoeficijentMnozenja = 1m,
        Komentar = "NUnit komponentni test",
        TipoviBrojila = ["JEDNOFAZNO"],
        DatumiZamene = []
    };

    protected static MerenjeSaveDto ValidMerenje(string serial) => new()
    {
        SerijskiBroj = serial,
        DatumVremeMerenja = CurrentTimestamp.AddMinutes(-1),
        PotrosnjaAktivna = 12.5m,
        PotrosnjaReaktivna = 2.5m,
        Snaga = 1.5m,
        Napon = 230m,
        Struja = 5m,
        TipMerenja = "PERIODICNO",
        TipIzvora = "RUCNO_OCITAVANJE",
        IsValidirano = "NE",
        Komentar = "NUnit komponentni test"
    };

    protected static KvarSaveDto ValidKvar(long consumerId, string serial) => new()
    {
        SerijskiBroj = serial,
        PotrosacId = consumerId,
        DatumPrijave = CurrentTimestamp.AddHours(-3),
        TipKvara = "TEST_KVAR",
        OpisProblema = "Opis kvara iz testnog scenarija",
        Status = "PRIJAVLJEN",
        Prioritet = "SREDNJI",
        NadlezniTim = "Test tim",
        Komentar = "NUnit komponentni test"
    };

    protected static StanjeSaveDto ValidStanje() => new()
    {
        DatumIVreme = CurrentTimestamp,
        Lokacija = Unique("EPS lokacija"),
        NaponskiNivo = 110m,
        Status = "STABILNO",
        Transformator = Unique("EPS transformator"),
        Komentar = "NUnit komponentni test",
        UkupnaPotrosnja = 10m,
        Gubitak = 1m,
        DistribuiranaEnergija = 9m,
        ProizvedenaEnergija = 10m
    };

    protected static RacunSaveDto ValidRacun(long consumerId, long measurementId, string? number = null)
    {
        var today = CurrentDate;
        return new RacunSaveDto
        {
            BrojRacuna = number ?? Unique("EPS-BILL"),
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
            Komentar = "NUnit komponentni test"
        };
    }

    protected async Task<long> AddConsumerAsync(PotrosacSaveDto dto)
    {
        var id = await Potrosaci.DodajPotrosaca(dto);
        _consumerIds.Add(id);
        return id;
    }

    protected async Task AddMeterAsync(BrojiloSaveDto dto)
    {
        await Brojila.DodajBrojilo(dto);
        _meterSerials.Add(dto.SerijskiBroj.Trim());
    }

    protected async Task<long> AddMeasurementAsync(MerenjeSaveDto dto)
    {
        var id = await Merenja.DodajMerenje(dto);
        _measurementIds.Add(id);
        return id;
    }

    protected async Task<long> AddFaultAsync(KvarSaveDto dto)
    {
        var id = await Kvarovi.DodajKvar(dto);
        _faultIds.Add(id);
        return id;
    }

    protected async Task<long> AddStateAsync(StanjeSaveDto dto)
    {
        var id = await Stanja.DodajStanje(dto);
        _stateIds.Add(id);
        return id;
    }

    protected async Task<string> AddBillAsync(RacunSaveDto dto)
    {
        var number = await Racuni.DodajRacun(dto);
        _billNumbers.Add(number);
        return number;
    }

    protected async Task<(long ConsumerId, string MeterSerial)> CreateLinkedMeterAsync(DateTime? linkedFrom = null)
    {
        var consumerId = await AddConsumerAsync(ValidDomacinstvo());
        var meter = ValidBrojilo();
        meter.DatumInstalacije = linkedFrom?.AddDays(-20) ?? meter.DatumInstalacije;
        await AddMeterAsync(meter);
        await Potrosaci.PoveziPotrosacaIBrojilo(new PotrosacBrojiloLinkDto
        {
            PotrosacId = consumerId,
            SerijskiBroj = meter.SerijskiBroj,
            DatumOd = linkedFrom ?? CurrentDate.AddDays(-10)
        });
        return (consumerId, meter.SerijskiBroj);
    }

    protected async Task<(long ConsumerId, string MeterSerial, long MeasurementId, string GeneratedBillNumber)> CreateMeasurementScenarioAsync()
    {
        var (consumerId, meterSerial) = await CreateLinkedMeterAsync();
        var measurementId = await AddMeasurementAsync(ValidMerenje(meterSerial));
        var generatedBill = await Racuni.VratiRacunZaMerenje(measurementId);
        Assert.That(generatedBill, Is.Not.Null, "Za kreirano merenje treba da postoji automatski račun.");
        return (consumerId, meterSerial, measurementId, generatedBill.BrojRacuna);
    }

    protected async Task<(long ConsumerId, string MeterSerial, long MeasurementId)> CreateMeasurementWithoutBillAsync()
    {
        var scenario = await CreateMeasurementScenarioAsync();
        await Racuni.ObrisiRacun(scenario.GeneratedBillNumber);
        return (scenario.ConsumerId, scenario.MeterSerial, scenario.MeasurementId);
    }

    private static async Task DeleteByValueAsync(NHibernate.ISession session, string sql, object value)
    {
        await session.CreateSQLQuery(sql)
            .SetParameter("value", value)
            .ExecuteUpdateAsync();
    }
}
