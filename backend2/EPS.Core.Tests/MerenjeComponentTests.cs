using app.DTO;
using EPS.Core.Tests.Infrastructure;

namespace EPS.Core.Tests;

[TestFixture]
[Category("Komponentni")]
[Category("Merenje")]
public sealed class MerenjeComponentTests : EpsComponentTestBase
{
    [Test]
    public async Task DodajMerenje_IspravniPodaci_CuvaMerenjeIGeneriseRacun()
    {
        var (consumerId, serial) = await CreateLinkedMeterAsync();
        var dto = ValidMerenje(serial);

        var id = await AddMeasurementAsync(dto);
        var saved = await Merenja.VratiMerenje(id);
        var bill = await Racuni.VratiRacunZaMerenje(id);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(saved.SerijskiBroj, Is.EqualTo(serial));
            Assert.That(saved.PotrosnjaAktivna, Is.EqualTo(dto.PotrosnjaAktivna));
            Assert.That(bill, Is.Not.Null);
            Assert.That(bill.PotrosacId, Is.EqualTo(consumerId));
            Assert.That(bill.IznosBezPdv, Is.EqualTo(12.5m * 8.5m + 2.5m * 2m + 1.5m * 12m));
        }
    }

    [Test]
    public async Task VratiMerenja_SadrziKreiranoMerenje()
    {
        var (consumerId, serial) = await CreateLinkedMeterAsync();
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
        Assert.ThrowsAsync<ArgumentException>(() => AddMeasurementAsync(InvalidMeasurement(field)));
    }

    [Test]
    public void IzmeniMerenje_NeispravanPodatak_BacaArgumentException([ValueSource(nameof(InvalidFields))] string field)
    {
        var dto = InvalidMeasurement(field);
        dto.Id = 1;

        Assert.ThrowsAsync<ArgumentException>(() => Merenja.IzmeniMerenje(dto));
    }

    [Test]
    public void IzmeniMerenje_NedostajeId_BacaArgumentException()
    {
        Assert.ThrowsAsync<ArgumentException>(() => Merenja.IzmeniMerenje(ValidMerenje(Unique("EPS-METER"))));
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
    public async Task DodajMerenje_NepostojeciBrojilo_BacaKeyNotFoundException()
    {
        Assert.ThrowsAsync<KeyNotFoundException>(() => AddMeasurementAsync(ValidMerenje(Unique("EPS-MISSING"))));
    }

    [Test]
    public async Task DodajMerenje_BrojiloBezPotrosaca_BacaInvalidOperationException()
    {
        var meter = ValidBrojilo();
        await AddMeterAsync(meter);

        Assert.ThrowsAsync<InvalidOperationException>(() => AddMeasurementAsync(ValidMerenje(meter.SerijskiBroj)));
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

    [Test]
    public async Task ValidirajMerenje_NeVrednostSacuvavaNevalidiranoStanje()
    {
        var (_, _, id, _) = await CreateMeasurementScenarioAsync();

        await Merenja.ValidirajMerenje(new ValidacijaMerenjaDto { MerenjeId = id, IsValidirano = "N" });

        Assert.That((await Merenja.VratiMerenje(id)).IsValidirano, Is.EqualTo("NE"));
    }

    [Test]
    public void ValidirajMerenje_NeispravanZahtev_BacaIzuzetak([ValueSource(nameof(InvalidValidationFields))] string field)
    {
        var dto = new ValidacijaMerenjaDto
        {
            MerenjeId = field == "id" ? 0 : 1,
            IsValidirano = field == "value" ? "MAYBE" : "DA"
        };

        Assert.ThrowsAsync<ArgumentException>(() => Merenja.ValidirajMerenje(dto));
    }

    [Test]
    public void ValidirajMerenje_NullDTO_BacaArgumentNullException()
    {
        Assert.ThrowsAsync<ArgumentNullException>(() => Merenja.ValidirajMerenje(null!));
    }

    [Test]
    public async Task ValidirajMerenje_NepostojeciId_BacaKeyNotFoundException()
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
        var (_, _, id, _) = await CreateMeasurementScenarioAsync();

        Assert.ThrowsAsync<InvalidOperationException>(() => Merenja.ObrisiMerenje(id));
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
    private static readonly string[] InvalidValidationFields = ["id", "value"];

    private static MerenjeSaveDto InvalidMeasurement(string field)
    {
        var dto = ValidMerenje(Unique("EPS-METER"));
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
        }
        return dto;
    }
}
