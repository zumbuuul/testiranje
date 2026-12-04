using app.DTO;
using EPS.Core.Tests.Infrastructure;

namespace EPS.Core.Tests;

[TestFixture]
[Category("Komponentni")]
[Category("Racun")]
public sealed class RacunComponentTests : EpsComponentTestBase
{
    [Test]
    public async Task DodajRacun_IspravniPodaci_CuvaRacun()
    {
        var scenario = await CreateMeasurementWithoutBillAsync();
        var dto = ValidRacun(scenario.ConsumerId, scenario.MeasurementId);

        var number = await AddBillAsync(dto);
        var saved = await Racuni.VratiRacun(number);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(number, Is.EqualTo(dto.BrojRacuna));
            Assert.That(saved.PotrosacId, Is.EqualTo(scenario.ConsumerId));
            Assert.That(saved.MerenjeId, Is.EqualTo(scenario.MeasurementId));
            Assert.That(saved.UkupanIznos, Is.EqualTo(120m));
        }
    }

    [Test]
    public async Task DodajRacun_NultiIznosiIJednakiDatumi_CuvaRacun()
    {
        var scenario = await CreateMeasurementWithoutBillAsync();
        var dto = ValidRacun(scenario.ConsumerId, scenario.MeasurementId);
        dto.RokPlacanja = dto.DatumIzdavanja;
        dto.PeriodPotrosnjeDo = dto.PeriodPotrosnjeOd;
        dto.IznosBezPdv = 0m;
        dto.Pdv = 0m;

        var number = await AddBillAsync(dto);
        var saved = await Racuni.VratiRacun(number);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(saved.DatumIzdavanja, Is.EqualTo(dto.DatumIzdavanja));
            Assert.That(saved.RokPlacanja, Is.EqualTo(dto.DatumIzdavanja));
            Assert.That(saved.PeriodPotrosnjeOd, Is.EqualTo(dto.PeriodPotrosnjeOd));
            Assert.That(saved.PeriodPotrosnjeDo, Is.EqualTo(dto.PeriodPotrosnjeOd));
            Assert.That(saved.IznosBezPdv, Is.Zero);
            Assert.That(saved.Pdv, Is.Zero);
            Assert.That(saved.UkupanIznos, Is.Zero);
        }
    }

    [Test]
    public async Task VratiRacune_SadrziKreiraniRacun()
    {
        var scenario = await CreateMeasurementWithoutBillAsync();
        var number = await AddBillAsync(ValidRacun(scenario.ConsumerId, scenario.MeasurementId));

        var bills = await Racuni.VratiRacune();

        Assert.That(bills.Select(x => x.BrojRacuna), Does.Contain(number));
    }

    [Test]
    public async Task VratiRacunZaMerenje_PostojeciRacun_VracaRacun()
    {
        var scenario = await CreateMeasurementWithoutBillAsync();
        var number = await AddBillAsync(ValidRacun(scenario.ConsumerId, scenario.MeasurementId));

        var bill = await Racuni.VratiRacunZaMerenje(scenario.MeasurementId);

        Assert.That(bill!.BrojRacuna, Is.EqualTo(number));
    }

    [Test]
    public async Task VratiRacunZaMerenje_MerenjeBezRacuna_VracaNull()
    {
        var scenario = await CreateMeasurementWithoutBillAsync();

        Assert.That(await Racuni.VratiRacunZaMerenje(scenario.MeasurementId), Is.Null);
    }

    [Test]
    public void VratiRacun_NepostojeciBrojRacuna_BacaKeyNotFoundException()
    {
        Assert.ThrowsAsync<KeyNotFoundException>(() => Racuni.VratiRacun(Unique("EPS-MISSING")));
    }

    [Test]
    public void VratiRacun_NedostajeBrojRacuna_BacaArgumentException([Values(null, "", " ")] string? brojRacuna)
    {
        Assert.ThrowsAsync<ArgumentException>(() => Racuni.VratiRacun(brojRacuna!));
    }

    [TestCase(0L)]
    [TestCase(-1L)]
    public void VratiRacunZaMerenje_NeispravanId_BacaArgumentException(long merenjeId)
    {
        Assert.ThrowsAsync<ArgumentException>(() => Racuni.VratiRacunZaMerenje(merenjeId));
    }

    [Test]
    public void VratiRacunZaMerenje_NepostojeciId_BacaKeyNotFoundException()
    {
        Assert.ThrowsAsync<KeyNotFoundException>(() => Racuni.VratiRacunZaMerenje(long.MaxValue));
    }

    [Test]
    public async Task IzmeniRacun_IspravniPodaci_MenjaPodatke()
    {
        var scenario = await CreateMeasurementWithoutBillAsync();
        var dto = ValidRacun(scenario.ConsumerId, scenario.MeasurementId);
        var number = await AddBillAsync(dto);
        dto.Status = "IZMENJEN";
        dto.IznosBezPdv = 250m;

        await Racuni.IzmeniRacun(dto);
        var saved = await Racuni.VratiRacun(number);

        Assert.That(saved.Status, Is.EqualTo("IZMENJEN"));
        Assert.That(saved.IznosBezPdv, Is.EqualTo(250m));
    }

    [Test]
    public void DodajRacun_NeispravanPodatak_BacaArgumentException([ValueSource(nameof(InvalidFields))] string field)
    {
        Assert.ThrowsAsync<ArgumentException>(() => AddBillAsync(InvalidBill(field)));
    }

    [Test]
    public void IzmeniRacun_NeispravanPodatak_BacaArgumentException([ValueSource(nameof(InvalidFields))] string field)
    {
        Assert.ThrowsAsync<ArgumentException>(() => Racuni.IzmeniRacun(InvalidBill(field)));
    }

    [Test]
    public async Task DodajRacun_DuplikatBrojaRacuna_BacaInvalidOperationException()
    {
        var first = await CreateMeasurementWithoutBillAsync();
        var original = ValidRacun(first.ConsumerId, first.MeasurementId);
        var number = await AddBillAsync(original);
        var second = await CreateMeasurementWithoutBillAsync();
        var duplicate = ValidRacun(second.ConsumerId, second.MeasurementId, number);

        var exception = Assert.ThrowsAsync<InvalidOperationException>(() => AddBillAsync(duplicate));

        Assert.That(exception?.Message, Is.EqualTo("Racun sa tim brojem vec postoji."));
        await AssertRacunNijeIzmenjen(original);
        Assert.That(await Racuni.VratiRacunZaMerenje(second.MeasurementId), Is.Null);
    }

    [Test]
    public async Task DodajRacun_MerenjeVecImaRacun_BacaInvalidOperationException()
    {
        var scenario = await CreateMeasurementWithoutBillAsync();
        await AddBillAsync(ValidRacun(scenario.ConsumerId, scenario.MeasurementId));

        Assert.ThrowsAsync<InvalidOperationException>(() => AddBillAsync(ValidRacun(scenario.ConsumerId, scenario.MeasurementId)));
    }

    [Test]
    public async Task DodajRacun_PotrosacNijePovezanSaBrojilom_BacaInvalidOperationException()
    {
        var scenario = await CreateMeasurementWithoutBillAsync();
        var otherConsumer = await AddConsumerAsync(ValidDomacinstvo());

        Assert.ThrowsAsync<InvalidOperationException>(() => AddBillAsync(ValidRacun(otherConsumer, scenario.MeasurementId)));
    }

    [Test]
    public async Task DodajRacun_NepostojeciPotrosac_BacaKeyNotFoundException()
    {
        var scenario = await CreateMeasurementWithoutBillAsync();

        Assert.ThrowsAsync<KeyNotFoundException>(() => AddBillAsync(ValidRacun(long.MaxValue, scenario.MeasurementId)));
    }

    [Test]
    public async Task DodajRacun_NepostojeciMerenje_BacaKeyNotFoundException()
    {
        var consumerId = await AddConsumerAsync(ValidDomacinstvo());

        Assert.ThrowsAsync<KeyNotFoundException>(() => AddBillAsync(ValidRacun(consumerId, long.MaxValue)));
    }

    [Test]
    public async Task IzmeniRacun_NepostojeciBrojRacuna_BacaKeyNotFoundException()
    {
        var scenario = await CreateMeasurementWithoutBillAsync();
        var dto = ValidRacun(scenario.ConsumerId, scenario.MeasurementId);
        dto.BrojRacuna = Unique("EPS-MISSING");

        Assert.ThrowsAsync<KeyNotFoundException>(() => Racuni.IzmeniRacun(dto));
    }

    [TestCase("potrosac", "Potrosac nije pronadjen.")]
    [TestCase("merenje", "Merenje nije pronadjeno.")]
    public async Task IzmeniRacun_NepostojecaReferenca_BacaKeyNotFoundException(string reference, string message)
    {
        var scenario = await CreateMeasurementWithoutBillAsync();
        var original = ValidRacun(scenario.ConsumerId, scenario.MeasurementId);
        var number = await AddBillAsync(original);
        var changes = ValidRacun(
            reference == "potrosac" ? long.MaxValue : scenario.ConsumerId,
            reference == "merenje" ? long.MaxValue : scenario.MeasurementId,
            number);
        changes.Status = "IZMENJEN";

        var exception = Assert.ThrowsAsync<KeyNotFoundException>(() => Racuni.IzmeniRacun(changes));

        Assert.That(exception?.Message, Is.EqualTo(message));
        await AssertRacunNijeIzmenjen(original);
    }

    [Test]
    public async Task IzmeniRacun_MerenjeVecImaDrugiRacun_BacaInvalidOperationException()
    {
        var scenario = await CreateMeasurementWithoutBillAsync();
        var original = ValidRacun(scenario.ConsumerId, scenario.MeasurementId);
        var number = await AddBillAsync(original);
        var second = await CreateMeasurementScenarioAsync();
        var changes = ValidRacun(second.ConsumerId, second.MeasurementId, number);
        changes.Status = "IZMENJEN";

        var exception = Assert.ThrowsAsync<InvalidOperationException>(() => Racuni.IzmeniRacun(changes));

        Assert.That(exception?.Message, Is.EqualTo("Za ovo merenje vec postoji racun."));
        await AssertRacunNijeIzmenjen(original);
        var secondBill = await Racuni.VratiRacunZaMerenje(second.MeasurementId);
        Assert.That(secondBill?.BrojRacuna, Is.EqualTo(second.GeneratedBillNumber));
    }

    [Test]
    public async Task IzmeniRacun_MerenjeSaNepovezanogBrojila_BacaInvalidOperationException()
    {
        var scenario = await CreateMeasurementWithoutBillAsync();
        var original = ValidRacun(scenario.ConsumerId, scenario.MeasurementId);
        var number = await AddBillAsync(original);
        var second = await CreateMeasurementWithoutBillAsync();
        var changes = ValidRacun(scenario.ConsumerId, second.MeasurementId, number);
        changes.Status = "IZMENJEN";

        var exception = Assert.ThrowsAsync<InvalidOperationException>(() => Racuni.IzmeniRacun(changes));

        Assert.That(exception?.Message, Is.EqualTo("Potrosac nije povezan sa brojilom za izabrano merenje."));
        await AssertRacunNijeIzmenjen(original);
        Assert.That(await Racuni.VratiRacunZaMerenje(second.MeasurementId), Is.Null);
    }

    [Test]
    public void CRUDMetode_NullDTO_BacajuArgumentNullException()
    {
        Assert.ThrowsAsync<ArgumentNullException>(() => AddBillAsync(null!));
        Assert.ThrowsAsync<ArgumentNullException>(() => Racuni.IzmeniRacun(null!));
    }

    [Test]
    public async Task OznaciKaoPlacen_PostojeciRacun_MenjaStatus()
    {
        var scenario = await CreateMeasurementWithoutBillAsync();
        var number = await AddBillAsync(ValidRacun(scenario.ConsumerId, scenario.MeasurementId));

        await Racuni.OznaciKaoPlacen(number);

        Assert.That((await Racuni.VratiRacun(number)).Status, Is.EqualTo("PLACEN"));
    }

    [Test]
    public void OznaciKaoPlacen_NepostojeciRacun_BacaKeyNotFoundException()
    {
        Assert.ThrowsAsync<KeyNotFoundException>(() => Racuni.OznaciKaoPlacen(Unique("EPS-MISSING")));
    }

    [Test]
    public void OznaciKaoPlacen_NedostajeBrojRacuna_BacaArgumentException([Values(null, "", " ")] string? brojRacuna)
    {
        Assert.ThrowsAsync<ArgumentException>(() => Racuni.OznaciKaoPlacen(brojRacuna!));
    }

    [Test]
    public async Task ObrisiRacun_PostojeciRacun_BriseRacun()
    {
        var scenario = await CreateMeasurementWithoutBillAsync();
        var number = await AddBillAsync(ValidRacun(scenario.ConsumerId, scenario.MeasurementId));

        await Racuni.ObrisiRacun(number);

        Assert.ThrowsAsync<KeyNotFoundException>(() => Racuni.VratiRacun(number));
    }

    [Test]
    public void ObrisiRacun_NepostojeciRacun_BacaKeyNotFoundException()
    {
        Assert.ThrowsAsync<KeyNotFoundException>(() => Racuni.ObrisiRacun(Unique("EPS-MISSING")));
    }

    [Test]
    public void ObrisiRacun_NedostajeBrojRacuna_BacaArgumentException([Values(null, "", " ")] string? brojRacuna)
    {
        Assert.ThrowsAsync<ArgumentException>(() => Racuni.ObrisiRacun(brojRacuna!));
    }

    private async Task AssertRacunNijeIzmenjen(RacunSaveDto original)
    {
        var saved = await Racuni.VratiRacun(original.BrojRacuna);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(saved.PotrosacId, Is.EqualTo(original.PotrosacId));
            Assert.That(saved.MerenjeId, Is.EqualTo(original.MerenjeId));
            Assert.That(saved.Status, Is.EqualTo(original.Status));
        }
    }

    private static readonly string[] InvalidFields =
    [
        "number", "consumer", "measurement", "issueDate", "dueDate", "periodStart", "periodEnd",
        "periodOrder", "dueOrder", "amountBeforeTax", "tax", "status", "paymentMethod"
    ];

    private static RacunSaveDto InvalidBill(string field)
    {
        var dto = ValidRacun(long.MaxValue, long.MaxValue);
        switch (field)
        {
            case "number": dto.BrojRacuna = " "; break;
            case "consumer": dto.PotrosacId = 0; break;
            case "measurement": dto.MerenjeId = 0; break;
            case "issueDate": dto.DatumIzdavanja = default; break;
            case "dueDate": dto.RokPlacanja = default; break;
            case "periodStart": dto.PeriodPotrosnjeOd = default; break;
            case "periodEnd": dto.PeriodPotrosnjeDo = default; break;
            case "periodOrder": dto.PeriodPotrosnjeOd = dto.PeriodPotrosnjeDo.AddDays(1); break;
            case "dueOrder": dto.RokPlacanja = dto.DatumIzdavanja.AddDays(-1); break;
            case "amountBeforeTax": dto.IznosBezPdv = -0.01m; break;
            case "tax": dto.Pdv = -0.01m; break;
            case "status": dto.Status = " "; break;
            case "paymentMethod": dto.NacinPlacanja = " "; break;
            default: throw new InvalidOperationException($"Nepoznato testno polje računa: {field}.");
        }
        return dto;
    }
}
