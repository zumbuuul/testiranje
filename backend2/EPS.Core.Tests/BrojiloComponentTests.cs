using app.DTO;
using EPS.Core.Tests.Infrastructure;

namespace EPS.Core.Tests;

[TestFixture]
[Category("Komponentni")]
[Category("Brojilo")]
public sealed class BrojiloComponentTests : EpsComponentTestBase
{
    [Test]
    public async Task DodajBrojilo_IspravniPodaci_CuvaBrojilo()
    {
        var dto = ValidBrojilo();

        await AddMeterAsync(dto);
        var saved = await Brojila.VratiBrojilo(dto.SerijskiBroj);

        Assert.That(saved.TipoviBrojila, Does.Contain("JEDNOFAZNO"));
        Assert.That(saved.SerijskiBroj, Is.EqualTo(dto.SerijskiBroj));
    }

    [TestCase("MEHANICKO", null)]
    [TestCase("PAMETNO", null)]
    [TestCase("TROFAZNO", null)]
    [TestCase("RASVETNO", null)]
    [TestCase("MEHANICKO", "JEDNOFAZNO")]
    [TestCase("PAMETNO", "TROFAZNO")]
    public async Task DodajBrojilo_PodaciPodtipa_CuvaPodatke(string tip, string? dodatniTip)
    {
        var dto = ValidBrojilo();
        dto.TipoviBrojila = dodatniTip is null ? [tip] : [tip, dodatniTip];
        if (dto.TipoviBrojila.Contains("MEHANICKO"))
        {
            dto.Mehanicko = new() { Preciznost = "0.5", MaxGreska = 0.5m, PoslednjaKalibracija = CurrentDate.AddDays(-1) };
        }
        if (dto.TipoviBrojila.Contains("PAMETNO"))
        {
            dto.Pametno = new() { Protokol = "GSM", Frekvencija = 50m, IsDaljinskoIskljucenje = "D", NivoBaterije = 90m };
        }
        if (dto.TipoviBrojila.Contains("TROFAZNO"))
        {
            dto.Trofazno = new() { MaxSnaga = 10m, MogucnostMerenjaPoZonama = "D", UgovorenaSnaga = 8m };
        }
        if (dto.TipoviBrojila.Contains("RASVETNO"))
        {
            dto.Rasvetno = new() { VremeUkljucenja = "18:00", VremeIskljucenja = "06:00", StatusSenzora = "AKTIVAN", RadnoVreme = 12m };
        }

        await AddMeterAsync(dto);
        var saved = await Brojila.VratiBrojilo(dto.SerijskiBroj);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(saved.TipoviBrojila, Is.EquivalentTo(dto.TipoviBrojila));
            Assert.That(saved.Mehanicko, Is.EqualTo(dto.Mehanicko).UsingPropertiesComparer());
            Assert.That(saved.Pametno, Is.EqualTo(dto.Pametno).UsingPropertiesComparer());
            Assert.That(saved.Trofazno, Is.EqualTo(dto.Trofazno).UsingPropertiesComparer());
            Assert.That(saved.Rasvetno, Is.EqualTo(dto.Rasvetno).UsingPropertiesComparer());
        }
    }

    [Test]
    public async Task VratiBrojila_SadrziKreiranoBrojilo()
    {
        var dto = ValidBrojilo();
        await AddMeterAsync(dto);

        var meters = await Brojila.VratiBrojila();

        Assert.That(meters.Select(x => x.SerijskiBroj), Does.Contain(dto.SerijskiBroj));
    }

    [Test]
    public void VratiBrojilo_NepostojeciSerijskiBroj_BacaKeyNotFoundException()
    {
        Assert.ThrowsAsync<KeyNotFoundException>(() => Brojila.VratiBrojilo(Unique("EPS-MISSING")));
    }

    [TestCase(null)]
    [TestCase("")]
    [TestCase(" ")]
    public void VratiBrojilo_PrazanSerijskiBroj_BacaArgumentException(string? serijskiBroj)
    {
        Assert.ThrowsAsync<ArgumentException>(() => Brojila.VratiBrojilo(serijskiBroj!));
    }

    [Test]
    public async Task IzmeniBrojilo_PromenaTipa_ZamenjujePodtipIDatumeZamene()
    {
        var dto = ValidBrojilo();
        dto.TipoviBrojila = ["MEHANICKO"];
        dto.Mehanicko = new() { Preciznost = "0.2", MaxGreska = 0.2m };
        dto.DatumiZamene = [dto.DatumInstalacije.AddDays(1)];
        await AddMeterAsync(dto);

        dto.Status = "SERVISIRANO";
        dto.TipoviBrojila = ["PAMETNO"];
        dto.Mehanicko = null!;
        dto.Pametno = new() { Protokol = "GPRS", Frekvencija = 25m, IsDaljinskoIskljucenje = "N", NivoBaterije = 75m };
        dto.DatumiZamene = [dto.DatumInstalacije.AddDays(10), dto.DatumInstalacije.AddDays(5)];

        await Brojila.IzmeniBrojilo(dto);
        var saved = await Brojila.VratiBrojilo(dto.SerijskiBroj);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(saved.Status, Is.EqualTo(dto.Status));
            Assert.That(saved.TipoviBrojila, Is.EquivalentTo(dto.TipoviBrojila));
            Assert.That(saved.Mehanicko, Is.Null);
            Assert.That(saved.Pametno, Is.EqualTo(dto.Pametno).UsingPropertiesComparer());
            Assert.That(saved.DatumiZamene, Is.EquivalentTo(dto.DatumiZamene));
        }
    }

    [Test]
    public void DodajBrojilo_NeispravanPodatak_BacaArgumentException([ValueSource(nameof(InvalidFields))] string field)
    {
        Assert.ThrowsAsync<ArgumentException>(() => AddMeterAsync(InvalidMeter(field)));
    }

    [Test]
    public async Task IzmeniBrojilo_NeispravanPodatak_BacaArgumentException([ValueSource(nameof(InvalidFields))] string field)
    {
        var existing = ValidBrojilo();
        await AddMeterAsync(existing);
        var invalid = InvalidMeter(field, existing.SerijskiBroj);

        Assert.ThrowsAsync<ArgumentException>(() => Brojila.IzmeniBrojilo(invalid));

        var saved = await Brojila.VratiBrojilo(existing.SerijskiBroj);
        Assert.That(saved.Status, Is.EqualTo(existing.Status));
    }

    [Test]
    public async Task DodajBrojilo_DuplikatSerijskogBroja_BacaInvalidOperationException()
    {
        var dto = ValidBrojilo();
        await AddMeterAsync(dto);

        Assert.ThrowsAsync<InvalidOperationException>(() => AddMeterAsync(dto));
    }

    [Test]
    public void IzmeniBrojilo_NepostojeciSerijskiBroj_BacaKeyNotFoundException()
    {
        Assert.ThrowsAsync<KeyNotFoundException>(() => Brojila.IzmeniBrojilo(ValidBrojilo()));
    }

    [Test]
    public void CRUDMetode_NullDTO_BacajuArgumentNullException()
    {
        Assert.ThrowsAsync<ArgumentNullException>(() => AddMeterAsync(null!));
        Assert.ThrowsAsync<ArgumentNullException>(() => Brojila.IzmeniBrojilo(null!));
    }

    [Test]
    public async Task VratiMerenjaZaBrojilo_VracaSamoMerenjaIzabranogBrojila()
    {
        var scenario = await CreateMeasurementScenarioAsync();
        await CreateMeasurementScenarioAsync();

        var measurements = await Brojila.VratiMerenjaZaBrojilo(scenario.MeterSerial);

        Assert.That(measurements.Select(x => x.Id), Is.EqualTo(new[] { scenario.MeasurementId }));
    }

    [Test]
    public async Task VratiKvaroveZaBrojilo_VracaSamoKvaroveIzabranogBrojila()
    {
        var (consumerId, serial) = await CreateLinkedMeterAsync();
        var faultId = await AddFaultAsync(ValidKvar(consumerId, serial));
        var (otherConsumerId, otherSerial) = await CreateLinkedMeterAsync();
        await AddFaultAsync(ValidKvar(otherConsumerId, otherSerial));

        var faults = await Brojila.VratiKvaroveZaBrojilo(serial);

        Assert.That(faults.Select(x => x.Id), Is.EqualTo(new[] { faultId }));
    }

    [Test]
    public void VratiMerenjaZaBrojilo_NepostojeciSerijskiBroj_BacaKeyNotFoundException()
    {
        Assert.ThrowsAsync<KeyNotFoundException>(() => Brojila.VratiMerenjaZaBrojilo(Unique("EPS-MISSING")));
    }

    [Test]
    public void VratiKvaroveZaBrojilo_NepostojeciSerijskiBroj_BacaKeyNotFoundException()
    {
        Assert.ThrowsAsync<KeyNotFoundException>(() => Brojila.VratiKvaroveZaBrojilo(Unique("EPS-MISSING")));
    }

    [Test]
    public async Task ObrisiBrojilo_PostojeciSerijskiBroj_BriseBrojiloISamoNjegovePovezaneZapise()
    {
        var (consumerId, serial, measurementId, billNumber) = await CreateMeasurementScenarioAsync();
        var faultId = await AddFaultAsync(ValidKvar(consumerId, serial));
        var other = await CreateMeasurementScenarioAsync();
        var otherFaultId = await AddFaultAsync(ValidKvar(other.ConsumerId, other.MeterSerial));

        await Brojila.ObrisiBrojilo(serial);

        Assert.ThrowsAsync<KeyNotFoundException>(() => Brojila.VratiBrojilo(serial));
        Assert.ThrowsAsync<KeyNotFoundException>(() => Kvarovi.VratiKvar(faultId));
        Assert.ThrowsAsync<KeyNotFoundException>(() => Merenja.VratiMerenje(measurementId));
        Assert.ThrowsAsync<KeyNotFoundException>(() => Racuni.VratiRacun(billNumber));
        Assert.That(await Potrosaci.VratiBrojilaZaPotrosaca(consumerId), Is.Empty);

        var otherMeter = await Brojila.VratiBrojilo(other.MeterSerial);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(otherMeter.Merenja.Select(x => x.Id), Is.EqualTo(new[] { other.MeasurementId }));
            Assert.That(otherMeter.Kvarovi.Select(x => x.Id), Is.EqualTo(new[] { otherFaultId }));
            Assert.That(otherMeter.Potrosaci.Select(x => x.Id), Is.EqualTo(new[] { other.ConsumerId }));
            Assert.That((await Racuni.VratiRacun(other.GeneratedBillNumber)).MerenjeId, Is.EqualTo(other.MeasurementId));
        }
    }

    [Test]
    public void ObrisiBrojilo_NepostojeciSerijskiBroj_BacaKeyNotFoundException()
    {
        Assert.ThrowsAsync<KeyNotFoundException>(() => Brojila.ObrisiBrojilo(Unique("EPS-MISSING")));
    }

    [TestCase(null)]
    [TestCase("")]
    [TestCase(" ")]
    public void ObrisiBrojilo_PrazanSerijskiBroj_BacaArgumentException(string? serijskiBroj)
    {
        Assert.ThrowsAsync<ArgumentException>(() => Brojila.ObrisiBrojilo(serijskiBroj!));
    }

    private static readonly string[] InvalidFields = ["serial", "date", "status", "noTypes", "unknownType", "subtype", "invalidEnum", "smartAndMechanical", "singleAndThreePhase"];

    private static BrojiloSaveDto InvalidMeter(string field, string? serial = null)
    {
        var dto = ValidBrojilo(serial);
        switch (field)
        {
            case "serial": dto.SerijskiBroj = " "; break;
            case "date": dto.DatumInstalacije = default; break;
            case "status": dto.Status = " "; break;
            case "noTypes": dto.TipoviBrojila = []; break;
            case "unknownType": dto.TipoviBrojila = ["NEPOSTOJI"]; break;
            case "subtype": dto.TipoviBrojila = ["PAMETNO"]; break;
            case "invalidEnum": dto.TipoviBrojila = ["PAMETNO"]; dto.Pametno = new() { IsDaljinskoIskljucenje = "NEPOSTOJI" }; break;
            case "smartAndMechanical": dto.TipoviBrojila = ["PAMETNO", "MEHANICKO"]; dto.Pametno = new() { IsDaljinskoIskljucenje = "D" }; dto.Mehanicko = new(); break;
            case "singleAndThreePhase": dto.TipoviBrojila = ["JEDNOFAZNO", "TROFAZNO"]; dto.Trofazno = new() { MogucnostMerenjaPoZonama = "D" }; break;
        }
        return dto;
    }
}
