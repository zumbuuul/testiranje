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
    public void VratiRacun_PrazanBrojRacuna_BacaArgumentException()
    {
        Assert.ThrowsAsync<ArgumentException>(() => Racuni.VratiRacun(" "));
    }

    [Test]
    public void VratiRacunZaMerenje_NeispravanId_BacaArgumentException()
    {
        Assert.ThrowsAsync<ArgumentException>(() => Racuni.VratiRacunZaMerenje(0));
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
        var scenario = await CreateMeasurementWithoutBillAsync();
        var dto = ValidRacun(scenario.ConsumerId, scenario.MeasurementId);
        await AddBillAsync(dto);
        var secondScenario = await CreateMeasurementWithoutBillAsync();
        dto.MerenjeId = secondScenario.MeasurementId;

        Assert.ThrowsAsync<InvalidOperationException>(() => AddBillAsync(dto));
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
    public void OznaciKaoPlacen_PrazanBrojRacuna_BacaArgumentException()
    {
        Assert.ThrowsAsync<ArgumentException>(() => Racuni.OznaciKaoPlacen(" "));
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

    private static readonly string[] InvalidFields = ["number", "consumer", "measurement", "issueDate", "dueDate", "period", "periodOrder", "dueOrder", "amount", "status", "paymentMethod"];

    private static app.DTO.RacunSaveDto InvalidBill(string field)
    {
        var dto = ValidRacun(1, 1);
        switch (field)
        {
            case "number": dto.BrojRacuna = " "; break;
            case "consumer": dto.PotrosacId = 0; break;
            case "measurement": dto.MerenjeId = 0; break;
            case "issueDate": dto.DatumIzdavanja = default; break;
            case "dueDate": dto.RokPlacanja = default; break;
            case "period": dto.PeriodPotrosnjeOd = default; break;
            case "periodOrder": dto.PeriodPotrosnjeOd = dto.PeriodPotrosnjeDo.AddDays(1); break;
            case "dueOrder": dto.RokPlacanja = dto.DatumIzdavanja.AddDays(-1); break;
            case "amount": dto.Pdv = -1m; break;
            case "status": dto.Status = " "; break;
            case "paymentMethod": dto.NacinPlacanja = " "; break;
        }
        return dto;
    }
}
