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

    [Test]
    public async Task DodajBrojilo_PodaciPodtipa_MehanickoPametnoTrofaznoIRasvetnoSeCuvaju()
    {
        var cases = new[]
        {
            new { Type = "MEHANICKO", Configure = (Action<app.DTO.BrojiloSaveDto>)(x => x.Mehanicko = new() { Preciznost = "0.5", MaxGreska = 0.5m, PoslednjaKalibracija = CurrentDate.AddDays(-1) }) },
            new { Type = "PAMETNO", Configure = (Action<app.DTO.BrojiloSaveDto>)(x => x.Pametno = new() { Protokol = "GSM", Frekvencija = 50m, IsDaljinskoIskljucenje = "D", NivoBaterije = 90m }) },
            new { Type = "TROFAZNO", Configure = (Action<app.DTO.BrojiloSaveDto>)(x => x.Trofazno = new() { MaxSnaga = 10m, MogucnostMerenjaPoZonama = "D", UgovorenaSnaga = 8m }) },
            new { Type = "RASVETNO", Configure = (Action<app.DTO.BrojiloSaveDto>)(x => x.Rasvetno = new() { VremeUkljucenja = "18:00", VremeIskljucenja = "06:00", StatusSenzora = "AKTIVAN", RadnoVreme = 12m }) }
        };

        foreach (var item in cases)
        {
            var dto = ValidBrojilo();
            dto.TipoviBrojila = [item.Type];
            item.Configure(dto);
            await AddMeterAsync(dto);
            var saved = await Brojila.VratiBrojilo(dto.SerijskiBroj);
            Assert.That(saved.TipoviBrojila, Does.Contain(item.Type));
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

    [Test]
    public async Task IzmeniBrojilo_IspravniPodaciMenjajuTipIInformacijePodtipa()
    {
        var dto = ValidBrojilo();
        await AddMeterAsync(dto);
        dto.Status = "SERVISIRANO";
        dto.TipoviBrojila = ["MEHANICKO"];
        dto.Mehanicko = new() { Preciznost = "0.2", MaxGreska = 0.2m };

        await Brojila.IzmeniBrojilo(dto);
        var saved = await Brojila.VratiBrojilo(dto.SerijskiBroj);

        Assert.That(saved.Status, Is.EqualTo("SERVISIRANO"));
        Assert.That(saved.Mehanicko!.Preciznost, Is.EqualTo("0.2"));
        Assert.That(saved.TipoviBrojila, Is.EqualTo(new[] { "MEHANICKO" }));
    }

    [Test]
    public void DodajBrojilo_NeispravanPodatak_BacaArgumentException([ValueSource(nameof(InvalidFields))] string field)
    {
        Assert.ThrowsAsync<ArgumentException>(() => AddMeterAsync(InvalidMeter(field)));
    }

    [Test]
    public void IzmeniBrojilo_NeispravanPodatak_BacaArgumentException([ValueSource(nameof(InvalidFields))] string field)
    {
        Assert.ThrowsAsync<ArgumentException>(() => Brojila.IzmeniBrojilo(InvalidMeter(field)));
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
    public async Task VratiMerenjaZaBrojilo_VracaMerenjaPovezanaSaBrojilom()
    {
        var scenario = await CreateMeasurementScenarioAsync();

        var measurements = await Brojila.VratiMerenjaZaBrojilo(scenario.MeterSerial);

        Assert.That(measurements, Has.Some.Property(nameof(app.DTO.MerenjeListDto.Id)).EqualTo(scenario.MeasurementId));
    }

    [Test]
    public async Task VratiKvaroveZaBrojilo_VracaKvarovePovezaneSaBrojilom()
    {
        var (consumerId, serial) = await CreateLinkedMeterAsync();
        var faultId = await AddFaultAsync(ValidKvar(consumerId, serial));

        var faults = await Brojila.VratiKvaroveZaBrojilo(serial);

        Assert.That(faults, Has.Some.Property(nameof(app.DTO.KvarListDto.Id)).EqualTo(faultId));
    }

    [Test]
    public async Task VratiMerenjaZaBrojilo_IzmenjenSerijskiBroj_BacaKeyNotFoundException()
    {
        Assert.ThrowsAsync<KeyNotFoundException>(() => Brojila.VratiMerenjaZaBrojilo(Unique("EPS-MISSING")));
    }

    [Test]
    public async Task ObrisiBrojilo_PostojeciBrojilo_BriseSvojeVezaneZapise()
    {
        var (consumerId, serial) = await CreateLinkedMeterAsync();
        var id = await AddFaultAsync(ValidKvar(consumerId, serial));

        await Brojila.ObrisiBrojilo(serial);

        Assert.ThrowsAsync<KeyNotFoundException>(() => Brojila.VratiBrojilo(serial));
        Assert.ThrowsAsync<KeyNotFoundException>(() => Kvarovi.VratiKvar(id));
    }

    [Test]
    public void ObrisiBrojilo_NepostojeciSerijskiBroj_BacaKeyNotFoundException()
    {
        Assert.ThrowsAsync<KeyNotFoundException>(() => Brojila.ObrisiBrojilo(Unique("EPS-MISSING")));
    }

    private static readonly string[] InvalidFields = ["serial", "date", "status", "noTypes", "unknownType", "subtype", "invalidEnum", "mutuallyExclusiveTypes"];

    private static app.DTO.BrojiloSaveDto InvalidMeter(string field)
    {
        var dto = ValidBrojilo();
        switch (field)
        {
            case "serial": dto.SerijskiBroj = " "; break;
            case "date": dto.DatumInstalacije = default; break;
            case "status": dto.Status = " "; break;
            case "noTypes": dto.TipoviBrojila = []; break;
            case "unknownType": dto.TipoviBrojila = ["NEPOSTOJI"]; break;
            case "subtype": dto.TipoviBrojila = ["PAMETNO"]; break;
            case "invalidEnum": dto.TipoviBrojila = ["PAMETNO"]; dto.Pametno = new() { IsDaljinskoIskljucenje = "NEPOSTOJI" }; break;
            case "mutuallyExclusiveTypes": dto.TipoviBrojila = ["PAMETNO", "MEHANICKO"]; dto.Pametno = new() { IsDaljinskoIskljucenje = "D" }; dto.Mehanicko = new(); break;
        }
        return dto;
    }
}
