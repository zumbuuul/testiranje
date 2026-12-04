using app.DTO;
using EPS.Core.Tests.Infrastructure;

namespace EPS.Core.Tests;

[TestFixture]
[Category("Komponentni")]
[Category("Potrosac")]
public sealed class PotrosacComponentTests : EpsComponentTestBase
{
    [Test]
    public async Task DodajDomacinstvo_IspravniPodaci_CuvaSvePodatke()
    {
        var dto = ValidDomacinstvo();

        var id = await AddConsumerAsync(dto);
        var saved = await Potrosaci.VratiPotrosaca(id);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(id, Is.Positive);
            Assert.That(saved.Tip, Is.EqualTo("DOMACINSTVO"));
            Assert.That(saved.Domacinstvo.Jmbg, Is.EqualTo(dto.Domacinstvo!.Jmbg));
            Assert.That(saved.Email, Is.EqualTo(dto.Email));
        }
    }

    [Test]
    public async Task DodajFirmu_IspravniPodaci_CuvaPodatkeFirme()
    {
        var dto = ValidFirma();

        var id = await AddConsumerAsync(dto);
        var saved = await Potrosaci.VratiPotrosaca(id);

        Assert.That(saved.Firma!.Pib, Is.EqualTo(dto.Firma!.Pib));
        Assert.That(saved.Firma.Naziv, Is.EqualTo(dto.Firma.Naziv));
    }

    [Test]
    public async Task VratiPotrosace_PostojeZapisi_VracaKreiranogPotrosaca()
    {
        var id = await AddConsumerAsync(ValidDomacinstvo());

        var items = await Potrosaci.VratiPotrosace();

        Assert.That(items, Has.Some.Property(nameof(PotrosacListDto.Id)).EqualTo(id));
    }

    [Test]
    public async Task VratiPotrosaca_NepostojeciId_BacaKeyNotFoundException()
    {
        Assert.ThrowsAsync<KeyNotFoundException>(() => Potrosaci.VratiPotrosaca(long.MaxValue));
    }

    [Test]
    public async Task IzmeniPotrosaca_IspravniPodaci_MenjaPodatke()
    {
        var dto = ValidDomacinstvo();
        dto.Id = await AddConsumerAsync(dto);
        dto.Grad = "Novi Sad";
        dto.Domacinstvo!.Ime = "Izmenjeno";

        await Potrosaci.IzmeniPotrosaca(dto);
        var saved = await Potrosaci.VratiPotrosaca(dto.Id);

        Assert.That(saved.Grad, Is.EqualTo("Novi Sad"));
        Assert.That(saved.Domacinstvo!.Ime, Is.EqualTo("Izmenjeno"));
    }

    [Test]
    public void DodajPotrosaca_NeispravnoPolje_BacaArgumentException([ValueSource(nameof(InvalidConsumerFields))] string field)
    {
        var dto = InvalidConsumer(field);

        Assert.ThrowsAsync<ArgumentException>(() => AddConsumerAsync(dto));
    }

    [Test]
    public void IzmeniPotrosaca_NeispravnoPolje_BacaArgumentException([ValueSource(nameof(InvalidConsumerFields))] string field)
    {
        var dto = InvalidConsumer(field);
        dto.Id = 1;

        Assert.ThrowsAsync<ArgumentException>(() => Potrosaci.IzmeniPotrosaca(dto));
    }

    [Test]
    public void IzmeniPotrosaca_NepostojeciId_BacaKeyNotFoundException()
    {
        var dto = ValidDomacinstvo();
        dto.Id = long.MaxValue;

        Assert.ThrowsAsync<KeyNotFoundException>(() => Potrosaci.IzmeniPotrosaca(dto));
    }

    [Test]
    public void CRUDMetode_NullDTO_BacajuArgumentNullException()
    {
        Assert.ThrowsAsync<ArgumentNullException>(() => AddConsumerAsync(null!));
        Assert.ThrowsAsync<ArgumentNullException>(() => Potrosaci.IzmeniPotrosaca(null!));
    }

    [Test]
    public async Task ObrisiPotrosaca_PostojeciPotrosac_BrisePotrosaca()
    {
        var id = await AddConsumerAsync(ValidDomacinstvo());

        await Potrosaci.ObrisiPotrosaca(id);

        Assert.ThrowsAsync<KeyNotFoundException>(() => Potrosaci.VratiPotrosaca(id));
    }

    [Test]
    public void ObrisiPotrosaca_NepostojeciId_BacaKeyNotFoundException()
    {
        Assert.ThrowsAsync<KeyNotFoundException>(() => Potrosaci.ObrisiPotrosaca(long.MaxValue));
    }

    [Test]
    public async Task ObrisiPotrosaca_PotrosacImaRacun_BacaInvalidOperationException()
    {
        var scenario = await CreateMeasurementScenarioAsync();

        Assert.ThrowsAsync<InvalidOperationException>(() => Potrosaci.ObrisiPotrosaca(scenario.ConsumerId));
    }

    [Test]
    public async Task ObrisiPotrosaca_PotrosacImaKvar_BacaInvalidOperationException()
    {
        var (consumerId, serial) = await CreateLinkedMeterAsync();
        await AddFaultAsync(ValidKvar(consumerId, serial));

        Assert.ThrowsAsync<InvalidOperationException>(() => Potrosaci.ObrisiPotrosaca(consumerId));
    }

    [Test]
    public async Task VratiBrojilaZaPotrosaca_PostojiAktivnaVeza_VracaBrojilo()
    {
        var (consumerId, serial) = await CreateLinkedMeterAsync();

        var meters = await Potrosaci.VratiBrojilaZaPotrosaca(consumerId);

        Assert.That(meters.Select(x => x.SerijskiBroj), Does.Contain(serial));
    }

    [Test]
    public void VratiBrojilaZaPotrosaca_NepostojeciPotrosac_BacaKeyNotFoundException()
    {
        Assert.ThrowsAsync<KeyNotFoundException>(() => Potrosaci.VratiBrojilaZaPotrosaca(long.MaxValue));
    }

    [Test]
    public async Task PoveziPotrosacaIBrojilo_IspravniPodaci_VracaVezuUListi()
    {
        var consumerId = await AddConsumerAsync(ValidDomacinstvo());
        var meter = ValidBrojilo();
        await AddMeterAsync(meter);

        await Potrosaci.PoveziPotrosacaIBrojilo(new PotrosacBrojiloLinkDto
        {
            PotrosacId = consumerId,
            SerijskiBroj = meter.SerijskiBroj,
            DatumOd = CurrentDate.AddDays(-1)
        });

        Assert.That((await Potrosaci.VratiBrojilaZaPotrosaca(consumerId)).Select(x => x.SerijskiBroj), Does.Contain(meter.SerijskiBroj));
    }

    [Test]
    public async Task PoveziPotrosacaIBrojilo_DuplikatAktivneVeze_BacaInvalidOperationException()
    {
        var (consumerId, serial) = await CreateLinkedMeterAsync();

        Assert.ThrowsAsync<InvalidOperationException>(() => Potrosaci.PoveziPotrosacaIBrojilo(new PotrosacBrojiloLinkDto
        {
            PotrosacId = consumerId,
            SerijskiBroj = serial,
            DatumOd = CurrentDate
        }));
    }

    [Test]
    public async Task PoveziPotrosacaIBrojilo_NeispravanPeriod_BacaArgumentException()
    {
        var (consumerId, serial) = await CreateLinkedMeterAsync();

        Assert.ThrowsAsync<ArgumentException>(() => Potrosaci.PoveziPotrosacaIBrojilo(new PotrosacBrojiloLinkDto
        {
            PotrosacId = consumerId,
            SerijskiBroj = serial,
            DatumOd = CurrentDate,
            DatumDo = CurrentDate.AddDays(-1)
        }));
    }

    [Test]
    public void PoveziPotrosacaIBrojilo_NepostojeciPotrosac_BacaKeyNotFoundException()
    {
        Assert.ThrowsAsync<KeyNotFoundException>(() => Potrosaci.PoveziPotrosacaIBrojilo(new PotrosacBrojiloLinkDto
        {
            PotrosacId = long.MaxValue,
            SerijskiBroj = Unique("EPS-METER"),
            DatumOd = CurrentDate
        }));
    }

    [Test]
    public void PoveziPotrosacaIBrojilo_NullDTO_BacaArgumentNullException()
    {
        Assert.ThrowsAsync<ArgumentNullException>(() => Potrosaci.PoveziPotrosacaIBrojilo(null!));
    }

    [Test]
    public async Task RaskiniVezuPotrosacBrojilo_AktivnaVeza_ViseSeNePrikazuje()
    {
        var (consumerId, serial) = await CreateLinkedMeterAsync();

        await Potrosaci.RaskiniVezuPotrosacBrojilo(new PotrosacBrojiloLinkDto
        {
            PotrosacId = consumerId,
            SerijskiBroj = serial
        });

        Assert.That((await Potrosaci.VratiBrojilaZaPotrosaca(consumerId)).Select(x => x.SerijskiBroj), Does.Not.Contain(serial));
    }

    [Test]
    public async Task RaskiniVezuPotrosacBrojilo_NepostojecaVeza_BacaInvalidOperationException()
    {
        var (consumerId, serial) = await CreateLinkedMeterAsync();
        var otherMeter = ValidBrojilo();
        await AddMeterAsync(otherMeter);

        Assert.ThrowsAsync<InvalidOperationException>(() => Potrosaci.RaskiniVezuPotrosacBrojilo(new PotrosacBrojiloLinkDto
        {
            PotrosacId = consumerId,
            SerijskiBroj = otherMeter.SerijskiBroj
        }));
    }

    [Test]
    public void RaskiniVezuPotrosacBrojilo_NullDTO_BacaArgumentNullException()
    {
        Assert.ThrowsAsync<ArgumentNullException>(() => Potrosaci.RaskiniVezuPotrosacBrojilo(null!));
    }

    private static readonly string[] InvalidConsumerFields = ["tip", "adresa", "grad", "status", "tarifa", "domacinstvo", "ime", "prezime", "jmbg", "telefon", "email"];

    private static PotrosacSaveDto InvalidConsumer(string field)
    {
        var dto = ValidDomacinstvo();
        switch (field)
        {
            case "tip": dto.Tip = "NEPOSTOJECI"; break;
            case "adresa": dto.Adresa = " "; break;
            case "grad": dto.Grad = " "; break;
            case "status": dto.Status = " "; break;
            case "tarifa": dto.KategorijaTarife = " "; break;
            case "domacinstvo": dto.Domacinstvo = null; break;
            case "ime": dto.Domacinstvo!.Ime = " "; break;
            case "prezime": dto.Domacinstvo!.Prezime = " "; break;
            case "jmbg": dto.Domacinstvo!.Jmbg = "12A"; break;
            case "telefon": dto.Telefon = "12-AB"; break;
            case "email": dto.Email = "nije-email"; break;
        }
        return dto;
    }
}
