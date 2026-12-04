using app.DTO;
using EPS.Core.Tests.Infrastructure;

namespace EPS.Core.Tests;

[TestFixture]
[Category("Komponentni")]
[Category("Merenje")]
public sealed class MerenjeComponentTests : EpsComponentTestBase
{
    private static readonly TestCaseData[] MeasurementBillCases =
    [
        new TestCaseData(12.5m, 2.5m, 1.5m, 129.25m, 25.85m, 155.10m),
        new TestCaseData(0m, 0m, 0m, 0m, 0m, 0m),
        new TestCaseData(0.01m, 0m, 0m, 0.08m, 0.02m, 0.10m)
    ];

    [TestCaseSource(nameof(MeasurementBillCases))]
    public async Task DodajMerenje_IspravniPodaci_CuvaMerenjeIGeneriseRacun(
        decimal active, decimal reactive, decimal power, decimal net, decimal tax, decimal total)
    {
        var (consumerId, serial) = await CreateLinkedMeterAsync(new DateTime(2024, 2, 1));
        var dto = ValidMerenje(serial);
        dto.DatumVremeMerenja = new DateTime(2024, 2, 29, 23, 45, 0);
        dto.PotrosnjaAktivna = active;
        dto.PotrosnjaReaktivna = reactive;
        dto.Snaga = power;

        var id = await AddMeasurementAsync(dto);
        var saved = await Merenja.VratiMerenje(id);
        var bill = await Racuni.VratiRacunZaMerenje(id);

        Assert.That(bill, Is.Not.Null);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(saved.Id, Is.EqualTo(id));
            Assert.That(saved.SerijskiBroj, Is.EqualTo(serial));
            Assert.That(saved.DatumVremeMerenja, Is.EqualTo(dto.DatumVremeMerenja));
            Assert.That(saved.PotrosnjaAktivna, Is.EqualTo(active));
            Assert.That(saved.PotrosnjaReaktivna, Is.EqualTo(reactive));
            Assert.That(saved.Snaga, Is.EqualTo(power));
            Assert.That(saved.Napon, Is.EqualTo(dto.Napon));
            Assert.That(saved.Struja, Is.EqualTo(dto.Struja));
            Assert.That(saved.TipMerenja, Is.EqualTo(dto.TipMerenja));
            Assert.That(saved.TipIzvora, Is.EqualTo(dto.TipIzvora));
            Assert.That(saved.IsValidirano, Is.EqualTo(dto.IsValidirano));
            Assert.That(saved.Komentar, Is.EqualTo(dto.Komentar));
            Assert.That(bill.MerenjeId, Is.EqualTo(id));
            Assert.That(bill.PotrosacId, Is.EqualTo(consumerId));
            Assert.That(bill.IznosBezPdv, Is.EqualTo(net));
            Assert.That(bill.Pdv, Is.EqualTo(tax));
            Assert.That(bill.UkupanIznos, Is.EqualTo(total));
            Assert.That(bill.PeriodPotrosnjeOd, Is.EqualTo(new DateTime(2024, 2, 1)));
            Assert.That(bill.PeriodPotrosnjeDo, Is.EqualTo(new DateTime(2024, 2, 29)));
            Assert.That(bill.DatumIzdavanja, Is.EqualTo(new DateTime(2024, 3, 1)));
            Assert.That(bill.RokPlacanja, Is.EqualTo(new DateTime(2024, 3, 21)));
        }
    }

    [Test]
    public async Task VratiMerenja_SadrziKreiranoMerenje()
    {
        var (_, serial) = await CreateLinkedMeterAsync();
        var id = await AddMeasurementAsync(ValidMerenje(serial));

        var items = await Merenja.VratiMerenja();

        Assert.That(items, Has.Some.Property(nameof(MerenjeListDto.Id)).EqualTo(id));
    }

    [Test]
    public void VratiMerenje_NepostojeciId_BacaKeyNotFoundException()
    {
        Assert.ThrowsAsync<KeyNotFoundException>(() => Merenja.VratiMerenje(long.MaxValue));
    }

    [Test]
    public async Task IzmeniMerenje_IspravniPodaci_MenjaSacuvaneVrednosti()
    {
        var (_, serial, measurementId, _) = await CreateMeasurementScenarioAsync();
        var dto = ValidMerenje(serial);
        dto.Id = measurementId;
        dto.PotrosnjaAktivna = 25m;
        dto.Komentar = "Izmenjeno merenje";

        await Merenja.IzmeniMerenje(dto);
        var saved = await Merenja.VratiMerenje(measurementId);

        Assert.That(saved.PotrosnjaAktivna, Is.EqualTo(25m));
        Assert.That(saved.Komentar, Is.EqualTo("Izmenjeno merenje"));
    }

    [Test]
    public void DodajMerenje_NeispravanPodatak_BacaArgumentException([ValueSource(nameof(InvalidFields))] string field)
    {
        var dto = ValidMerenje(Unique("EPS-METER"));
        SetInvalidField(dto, field);

        Assert.ThrowsAsync<ArgumentException>(() => AddMeasurementAsync(dto));
    }

    [Test]
    public async Task IzmeniMerenje_NeispravanPodatak_BacaArgumentException([ValueSource(nameof(InvalidFields))] string field)
    {
        var (_, serial) = await CreateLinkedMeterAsync();
        var dto = ValidMerenje(serial);
        dto.Id = await AddMeasurementAsync(dto);
        SetInvalidField(dto, field);

        Assert.ThrowsAsync<ArgumentException>(() => Merenja.IzmeniMerenje(dto));
    }

    [TestCase(0L)]
    [TestCase(-1L)]
    public void IzmeniMerenje_NepozitivanId_BacaArgumentException(long id)
    {
        var dto = ValidMerenje(Unique("EPS-METER"));
        dto.Id = id;

        Assert.ThrowsAsync<ArgumentException>(() => Merenja.IzmeniMerenje(dto));
    }

    [Test]
    public void CRUDMetode_NullDTO_BacajuArgumentNullException()
    {
        Assert.ThrowsAsync<ArgumentNullException>(() => AddMeasurementAsync(null!));
        Assert.ThrowsAsync<ArgumentNullException>(() => Merenja.IzmeniMerenje(null!));
    }

    [Test]
    public async Task IzmeniMerenje_NepostojeciId_BacaKeyNotFoundException()
    {
        var (_, serial) = await CreateLinkedMeterAsync();
        var dto = ValidMerenje(serial);
        dto.Id = long.MaxValue;

        Assert.ThrowsAsync<KeyNotFoundException>(() => Merenja.IzmeniMerenje(dto));
    }

    [Test]
    public async Task IzmeniMerenje_NepostojeceBrojilo_OstavljaMerenjeIRacunNepromenjene()
    {
        var scenario = await CreateMeasurementScenarioAsync();
        var before = await Merenja.VratiMerenje(scenario.MeasurementId);
        var dto = ValidMerenje(Unique("EPS-MISSING"));
        dto.Id = scenario.MeasurementId;
        dto.PotrosnjaAktivna = 25m;

        Assert.ThrowsAsync<KeyNotFoundException>(() => Merenja.IzmeniMerenje(dto));

        var saved = await Merenja.VratiMerenje(scenario.MeasurementId);
        var bill = await Racuni.VratiRacunZaMerenje(scenario.MeasurementId);
        Assert.That(bill, Is.Not.Null);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(saved.SerijskiBroj, Is.EqualTo(before.SerijskiBroj));
            Assert.That(saved.PotrosnjaAktivna, Is.EqualTo(before.PotrosnjaAktivna));
            Assert.That(bill.BrojRacuna, Is.EqualTo(scenario.GeneratedBillNumber));
            Assert.That(bill.PotrosacId, Is.EqualTo(scenario.ConsumerId));
        }
    }

    [Test]
    public void DodajMerenje_NepostojeceBrojilo_BacaKeyNotFoundException()
    {
        Assert.ThrowsAsync<KeyNotFoundException>(() => AddMeasurementAsync(ValidMerenje(Unique("EPS-MISSING"))));
    }

    [Test]
    public async Task DodajMerenje_BrojiloBezPotrosaca_BacaInvalidOperationException()
    {
        var meter = ValidBrojilo();
        await AddMeterAsync(meter);

        Assert.ThrowsAsync<InvalidOperationException>(() => AddMeasurementAsync(ValidMerenje(meter.SerijskiBroj)));
        Assert.That(await Brojila.VratiMerenjaZaBrojilo(meter.SerijskiBroj), Is.Empty);
    }

    [Test]
    public async Task DodajMerenje_BrojiloSaViseAktivnihPotrosaca_BacaInvalidOperationException()
    {
        var meter = ValidBrojilo();
        await AddMeterAsync(meter);
        var first = await AddConsumerAsync(ValidDomacinstvo());
        var second = await AddConsumerAsync(ValidDomacinstvo());
        foreach (var consumerId in new[] { first, second })
        {
            await Potrosaci.PoveziPotrosacaIBrojilo(new PotrosacBrojiloLinkDto
            {
                PotrosacId = consumerId,
                SerijskiBroj = meter.SerijskiBroj,
                DatumOd = CurrentDate
            });
        }

        Assert.ThrowsAsync<InvalidOperationException>(() => AddMeasurementAsync(ValidMerenje(meter.SerijskiBroj)));
        Assert.That(await Brojila.VratiMerenjaZaBrojilo(meter.SerijskiBroj), Is.Empty);
    }

    [Test]
    public async Task ValidirajMerenje_DaIVrednostiSacuvajuIzmenu()
    {
        var (_, _, id, _) = await CreateMeasurementScenarioAsync();

        await Merenja.ValidirajMerenje(new ValidacijaMerenjaDto
        {
            MerenjeId = id,
            IsValidirano = "da",
            Komentar = "  potvrđeno  "
        });

        var saved = await Merenja.VratiMerenje(id);
        Assert.That(saved.IsValidirano, Is.EqualTo("DA"));
        Assert.That(saved.Komentar, Is.EqualTo("potvrđeno"));
    }

    [TestCase(null)]
    [TestCase("  ")]
    public async Task ValidirajMerenje_SaDaNaNe_ZadrzavaPostojeciKomentar(string? komentar)
    {
        var (_, serial) = await CreateLinkedMeterAsync();
        var dto = ValidMerenje(serial);
        dto.IsValidirano = "DA";
        var id = await AddMeasurementAsync(dto);
        Assert.That((await Merenja.VratiMerenje(id)).IsValidirano, Is.EqualTo("DA"));

        await Merenja.ValidirajMerenje(new ValidacijaMerenjaDto
        {
            MerenjeId = id,
            IsValidirano = "N",
            Komentar = komentar!
        });

        var saved = await Merenja.VratiMerenje(id);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(saved.IsValidirano, Is.EqualTo("NE"));
            Assert.That(saved.Komentar, Is.EqualTo(dto.Komentar));
        }
    }

    [TestCase(0L)]
    [TestCase(-1L)]
    public void ValidirajMerenje_NepozitivanId_BacaArgumentException(long id)
    {
        Assert.ThrowsAsync<ArgumentException>(() => Merenja.ValidirajMerenje(new ValidacijaMerenjaDto
        {
            MerenjeId = id,
            IsValidirano = "DA"
        }));
    }

    [Test]
    public async Task ValidirajMerenje_NepoznataVrednost_OstavljaMerenjeNepromenjenim()
    {
        var (_, serial) = await CreateLinkedMeterAsync();
        var original = ValidMerenje(serial);
        var id = await AddMeasurementAsync(original);

        Assert.ThrowsAsync<ArgumentException>(() => Merenja.ValidirajMerenje(new ValidacijaMerenjaDto
        {
            MerenjeId = id,
            IsValidirano = "MAYBE",
            Komentar = "Odbijena izmena"
        }));

        var saved = await Merenja.VratiMerenje(id);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(saved.IsValidirano, Is.EqualTo(original.IsValidirano));
            Assert.That(saved.Komentar, Is.EqualTo(original.Komentar));
        }
    }

    [Test]
    public void ValidirajMerenje_NullDTO_BacaArgumentNullException()
    {
        Assert.ThrowsAsync<ArgumentNullException>(() => Merenja.ValidirajMerenje(null!));
    }

    [Test]
    public void ValidirajMerenje_NepostojeciId_BacaKeyNotFoundException()
    {
        Assert.ThrowsAsync<KeyNotFoundException>(() => Merenja.ValidirajMerenje(new ValidacijaMerenjaDto
        {
            MerenjeId = long.MaxValue,
            IsValidirano = "DA"
        }));
    }

    [Test]
    public async Task ObrisiMerenje_MerenjeImaAutomatskiRacun_BacaInvalidOperationException()
    {
        var (_, serial, id, billNumber) = await CreateMeasurementScenarioAsync();

        Assert.ThrowsAsync<InvalidOperationException>(() => Merenja.ObrisiMerenje(id));

        Assert.That((await Merenja.VratiMerenje(id)).SerijskiBroj, Is.EqualTo(serial));
        Assert.That((await Racuni.VratiRacun(billNumber)).MerenjeId, Is.EqualTo(id));
    }

    [Test]
    public async Task ObrisiMerenje_BezRacuna_BriseMerenje()
    {
        var (_, _, id) = await CreateMeasurementWithoutBillAsync();

        await Merenja.ObrisiMerenje(id);

        Assert.ThrowsAsync<KeyNotFoundException>(() => Merenja.VratiMerenje(id));
    }

    [Test]
    public void ObrisiMerenje_NepostojeciId_BacaKeyNotFoundException()
    {
        Assert.ThrowsAsync<KeyNotFoundException>(() => Merenja.ObrisiMerenje(long.MaxValue));
    }

    private static readonly string[] InvalidFields = ["serial", "date", "active", "reactive", "power", "voltage", "current", "type", "source", "validated", "comment"];

    private static void SetInvalidField(MerenjeSaveDto dto, string field)
    {
        switch (field)
        {
            case "serial": dto.SerijskiBroj = " "; break;
            case "date": dto.DatumVremeMerenja = default; break;
            case "active": dto.PotrosnjaAktivna = null; break;
            case "reactive": dto.PotrosnjaReaktivna = null; break;
            case "power": dto.Snaga = null; break;
            case "voltage": dto.Napon = null; break;
            case "current": dto.Struja = null; break;
            case "type": dto.TipMerenja = " "; break;
            case "source": dto.TipIzvora = "NEPOSTOJI"; break;
            case "validated": dto.IsValidirano = "MAYBE"; break;
            case "comment": dto.Komentar = " "; break;
            default: throw new InvalidOperationException($"Nepoznato testno polje merenja: {field}.");
        }
    }
}
