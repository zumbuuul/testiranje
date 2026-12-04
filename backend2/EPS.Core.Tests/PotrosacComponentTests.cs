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

        using (Assert.EnterMultipleScope())
        {
            Assert.That(saved.Tip, Is.EqualTo("FIRMA"));
            Assert.That(saved.Firma?.Pib, Is.EqualTo(dto.Firma!.Pib));
            Assert.That(saved.Firma?.Naziv, Is.EqualTo(dto.Firma.Naziv));
            Assert.That(saved.Domacinstvo, Is.Null);
        }
    }

    [TestCase("INSTITUCIJA")]
    [TestCase("JAVNA_RASVETA")]
    public async Task DodajPotrosaca_TipBezPodtipa_CuvaPotrosacaBezDodatnihPodataka(string tip)
    {
        var dto = ValidDomacinstvo();
        dto.Tip = tip;
        dto.Domacinstvo = null;
        dto.Email = null!;
        dto.Telefon = " ";

        var id = await AddConsumerAsync(dto);
        var saved = await Potrosaci.VratiPotrosaca(id);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(saved.Tip, Is.EqualTo(tip));
            Assert.That(saved.Domacinstvo, Is.Null);
            Assert.That(saved.Firma, Is.Null);
            Assert.That(saved.Email, Is.Null);
            Assert.That(saved.Telefon, Is.Null);
        }
    }

    [Test]
    public async Task VratiPotrosace_PostojeZapisi_VracaKreiranogPotrosaca()
    {
        var id = await AddConsumerAsync(ValidDomacinstvo());

        var items = await Potrosaci.VratiPotrosace();

        Assert.That(items, Has.Some.Property(nameof(PotrosacListDto.Id)).EqualTo(id));
    }

    [Test]
    public void VratiPotrosaca_NepostojeciId_BacaKeyNotFoundException()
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
    public async Task IzmeniPotrosaca_Firma_MenjaNazivIPib()
    {
        var dto = ValidFirma();
        dto.Id = await AddConsumerAsync(dto);
        dto.Firma = ValidFirma().Firma;

        await Potrosaci.IzmeniPotrosaca(dto);
        var saved = await Potrosaci.VratiPotrosaca(dto.Id);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(saved.Firma?.Naziv, Is.EqualTo(dto.Firma!.Naziv));
            Assert.That(saved.Firma?.Pib, Is.EqualTo(dto.Firma.Pib));
        }
    }

    [Test]
    public void DodajPotrosaca_NeispravnoPolje_BacaArgumentException([ValueSource(nameof(InvalidConsumerFields))] string field)
    {
        var dto = ConsumerForInvalidField(field);
        SetInvalidField(dto, field);

        Assert.ThrowsAsync<ArgumentException>(() => AddConsumerAsync(dto));
    }

    [Test]
    public async Task IzmeniPotrosaca_NeispravnoPolje_OdbijaIzmenuIZadrzavaZapis([ValueSource(nameof(InvalidConsumerFields))] string field)
    {
        var dto = ConsumerForInvalidField(field);
        dto.Id = await AddConsumerAsync(dto);
        var originalAddress = dto.Adresa;
        var originalComment = dto.Komentar;
        dto.Komentar = "Komentar iz neispravne izmene";
        SetInvalidField(dto, field);

        Assert.ThrowsAsync<ArgumentException>(() => Potrosaci.IzmeniPotrosaca(dto));

        var saved = await Potrosaci.VratiPotrosaca(dto.Id);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(saved.Adresa, Is.EqualTo(originalAddress));
            Assert.That(saved.Komentar, Is.EqualTo(originalComment));
        }
    }

    [TestCase(0L)]
    [TestCase(-1L)]
    public void IzmeniPotrosaca_IdNijePozitivan_BacaArgumentException(long id)
    {
        var dto = ValidDomacinstvo();
        dto.Id = id;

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

        Assert.That((await Potrosaci.VratiBrojilaZaPotrosaca(consumerId)).Select(x => x.SerijskiBroj), Is.EqualTo(new[] { serial }));
    }

    [Test]
    public async Task PoveziPotrosacaIBrojilo_NeispravanPeriod_BacaArgumentException()
    {
        var consumerId = await AddConsumerAsync(ValidDomacinstvo());
        var meter = ValidBrojilo();
        await AddMeterAsync(meter);
        var startDate = CurrentDate;

        Assert.ThrowsAsync<ArgumentException>(() => Potrosaci.PoveziPotrosacaIBrojilo(new PotrosacBrojiloLinkDto
        {
            PotrosacId = consumerId,
            SerijskiBroj = meter.SerijskiBroj,
            DatumOd = startDate,
            DatumDo = startDate.AddDays(-1)
        }));
    }

    [Test]
    public async Task PoveziPotrosacaIBrojilo_NepostojeciPotrosac_BacaKeyNotFoundException()
    {
        var meter = ValidBrojilo();
        await AddMeterAsync(meter);

        Assert.ThrowsAsync<KeyNotFoundException>(() => Potrosaci.PoveziPotrosacaIBrojilo(new PotrosacBrojiloLinkDto
        {
            PotrosacId = long.MaxValue,
            SerijskiBroj = meter.SerijskiBroj,
            DatumOd = CurrentDate
        }));
    }

    [Test]
    public async Task PoveziPotrosacaIBrojilo_NepostojeceBrojilo_BacaKeyNotFoundException()
    {
        var consumerId = await AddConsumerAsync(ValidDomacinstvo());

        Assert.ThrowsAsync<KeyNotFoundException>(() => Potrosaci.PoveziPotrosacaIBrojilo(new PotrosacBrojiloLinkDto
        {
            PotrosacId = consumerId,
            SerijskiBroj = Unique("EPS-MISSING"),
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
    public async Task RaskiniVezuPotrosacBrojilo_GranicaDatuma_PrihvataPocetakAliOdbijaRanijiDatum()
    {
        var consumerId = await AddConsumerAsync(ValidDomacinstvo());
        var meter = ValidBrojilo();
        await AddMeterAsync(meter);
        var startDate = meter.DatumInstalacije.AddDays(1);
        var dto = new PotrosacBrojiloLinkDto
        {
            PotrosacId = consumerId,
            SerijskiBroj = meter.SerijskiBroj,
            DatumOd = startDate
        };
        await Potrosaci.PoveziPotrosacaIBrojilo(dto);

        dto.DatumDo = startDate.AddDays(-1);
        Assert.ThrowsAsync<ArgumentException>(() => Potrosaci.RaskiniVezuPotrosacBrojilo(dto));
        Assert.That((await Potrosaci.VratiBrojilaZaPotrosaca(consumerId)).Select(x => x.SerijskiBroj), Is.EqualTo(new[] { meter.SerijskiBroj }));

        dto.DatumDo = startDate;
        await Potrosaci.RaskiniVezuPotrosacBrojilo(dto);
        Assert.That(await Potrosaci.VratiBrojilaZaPotrosaca(consumerId), Is.Empty);
    }

    [Test]
    public async Task RaskiniVezuPotrosacBrojilo_NepostojecaVeza_BacaInvalidOperationException()
    {
        var (consumerId, _) = await CreateLinkedMeterAsync();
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

    private static readonly string[] InvalidConsumerFields =
    [
        "tip", "adresa", "grad", "status", "tarifa", "telefon", "email",
        "domacinstvo", "ime", "prezime", "jmbgPrekratak", "jmbgPredug", "jmbgSadrziSlovo",
        "firma", "nazivFirme", "pibPrekratak", "pibPredug", "pibSadrziSlovo"
    ];

    private static PotrosacSaveDto ConsumerForInvalidField(string field) =>
        field is "firma" or "nazivFirme" or "pibPrekratak" or "pibPredug" or "pibSadrziSlovo"
            ? ValidFirma()
            : ValidDomacinstvo();

    private static void SetInvalidField(PotrosacSaveDto dto, string field)
    {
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
            case "jmbgPrekratak": dto.Domacinstvo!.Jmbg = "123456789012"; break;
            case "jmbgPredug": dto.Domacinstvo!.Jmbg = "12345678901234"; break;
            case "jmbgSadrziSlovo": dto.Domacinstvo!.Jmbg = "123456789012A"; break;
            case "firma": dto.Firma = null; break;
            case "nazivFirme": dto.Firma!.Naziv = " "; break;
            case "pibPrekratak": dto.Firma!.Pib = "12345678"; break;
            case "pibPredug": dto.Firma!.Pib = "1234567890"; break;
            case "pibSadrziSlovo": dto.Firma!.Pib = "12345678A"; break;
            case "telefon": dto.Telefon = "12-AB"; break;
            case "email": dto.Email = "nije-email"; break;
        }
    }
}
