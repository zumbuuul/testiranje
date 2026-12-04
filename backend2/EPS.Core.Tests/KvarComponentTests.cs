using app.DTO;
using EPS.Core.Tests.Infrastructure;

namespace EPS.Core.Tests;

[TestFixture]
[Category("Komponentni")]
[Category("Kvar")]
public sealed class KvarComponentTests : EpsComponentTestBase
{
    [Test]
    public async Task DodajKvar_IspravniPodaci_CuvaPodatkeKvara()
    {
        var (consumerId, serial) = await CreateLinkedMeterAsync();
        var dto = ValidKvar(consumerId, serial);

        var id = await AddFaultAsync(dto);
        var saved = await Kvarovi.VratiKvar(id);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(id, Is.Positive);
            Assert.That(saved.SerijskiBroj, Is.EqualTo(serial));
            Assert.That(saved.PotrosacId, Is.EqualTo(consumerId));
            Assert.That(saved.Prioritet, Is.EqualTo("SREDNJI"));
        }
    }

    [Test]
    public async Task VratiKvarove_SadrziKreiraniKvar()
    {
        var (consumerId, serial) = await CreateLinkedMeterAsync();
        var id = await AddFaultAsync(ValidKvar(consumerId, serial));

        var items = await Kvarovi.VratiKvarove();

        Assert.That(items, Has.Some.Property(nameof(KvarListDto.Id)).EqualTo(id));
    }

    [Test]
    public void VratiKvar_NepostojeciId_BacaKeyNotFoundException()
    {
        Assert.ThrowsAsync<KeyNotFoundException>(() => Kvarovi.VratiKvar(long.MaxValue));
    }

    [Test]
    public async Task IzmeniKvar_IspravniPodaci_MenjaKvar()
    {
        var (consumerId, serial) = await CreateLinkedMeterAsync();
        var dto = ValidKvar(consumerId, serial);
        dto.Id = await AddFaultAsync(dto);
        dto.OpisProblema = "Izmenjen opis";
        dto.Prioritet = "VISOK";

        await Kvarovi.IzmeniKvar(dto);
        var saved = await Kvarovi.VratiKvar(dto.Id);

        Assert.That(saved.OpisProblema, Is.EqualTo("Izmenjen opis"));
        Assert.That(saved.Prioritet, Is.EqualTo("VISOK"));
    }

    [Test]
    public void DodajKvar_NeispravanPodatak_BacaArgumentException([ValueSource(nameof(InvalidFields))] string field)
    {
        var dto = ValidKvar(1, Unique("EPS-METER"));
        InvalidateFaultField(dto, field);

        Assert.ThrowsAsync<ArgumentException>(() => AddFaultAsync(dto));
    }

    [Test]
    public async Task IzmeniKvar_NeispravanPodatak_BacaArgumentException([ValueSource(nameof(InvalidFields))] string field)
    {
        var (consumerId, serial) = await CreateLinkedMeterAsync();
        var dto = ValidKvar(consumerId, serial);
        dto.Id = await AddFaultAsync(dto);
        InvalidateFaultField(dto, field);

        Assert.ThrowsAsync<ArgumentException>(() => Kvarovi.IzmeniKvar(dto));
    }

    [TestCase(0L)]
    [TestCase(-1L)]
    public void IzmeniKvar_NepozitivanId_BacaArgumentException(long id)
    {
        var dto = ValidKvar(1, Unique("EPS-METER"));
        dto.Id = id;

        var error = Assert.ThrowsAsync<ArgumentException>(() => Kvarovi.IzmeniKvar(dto));
        Assert.That(error!.Message, Is.EqualTo("Id kvara je obavezan za izmenu."));
    }

    [Test]
    public async Task IzmeniKvar_NepostojeciId_BacaKeyNotFoundException()
    {
        var (consumerId, serial) = await CreateLinkedMeterAsync();
        var dto = ValidKvar(consumerId, serial);
        dto.Id = long.MaxValue;

        var error = Assert.ThrowsAsync<KeyNotFoundException>(() => Kvarovi.IzmeniKvar(dto));
        Assert.That(error!.Message, Is.EqualTo("Kvar nije pronadjen."));
    }

    [Test]
    public void CRUDMetode_NullDTO_BacajuArgumentNullException()
    {
        Assert.ThrowsAsync<ArgumentNullException>(() => AddFaultAsync(null!));
        Assert.ThrowsAsync<ArgumentNullException>(() => Kvarovi.IzmeniKvar(null!));
    }

    [Test]
    public async Task DodajKvar_PotrosacNijePovezanSaBrojilom_BacaInvalidOperationException()
    {
        var consumerId = await AddConsumerAsync(ValidDomacinstvo());
        var meter = ValidBrojilo();
        await AddMeterAsync(meter);

        Assert.ThrowsAsync<InvalidOperationException>(() => AddFaultAsync(ValidKvar(consumerId, meter.SerijskiBroj)));
    }

    [Test]
    public async Task DodajKvar_NepostojeciBrojilo_BacaKeyNotFoundException()
    {
        var (consumerId, _) = await CreateLinkedMeterAsync();

        Assert.ThrowsAsync<KeyNotFoundException>(() => AddFaultAsync(ValidKvar(consumerId, Unique("EPS-MISSING"))));
    }

    [Test]
    public async Task DodajKvar_NepostojeciPotrosac_BacaKeyNotFoundException()
    {
        var (_, serial) = await CreateLinkedMeterAsync();

        Assert.ThrowsAsync<KeyNotFoundException>(() => AddFaultAsync(ValidKvar(long.MaxValue, serial)));
    }

    [Test]
    public async Task IzmeniKvar_NepovezaniPotrosac_OdbijaIzmenuIKvarOstajeIsti()
    {
        var (consumerId, serial) = await CreateLinkedMeterAsync();
        var dto = ValidKvar(consumerId, serial);
        dto.Id = await AddFaultAsync(dto);
        dto.PotrosacId = await AddConsumerAsync(ValidDomacinstvo());

        await AssertRejectedFaultEdit<InvalidOperationException>(dto, "Potrosac nije povezan sa izabranim brojilom.");
    }

    [Test]
    public async Task IzmeniKvar_NepostojeceBrojilo_OdbijaIzmenuIKvarOstajeIsti()
    {
        var (consumerId, serial) = await CreateLinkedMeterAsync();
        var dto = ValidKvar(consumerId, serial);
        dto.Id = await AddFaultAsync(dto);
        dto.SerijskiBroj = Unique("EPS-MISSING");

        await AssertRejectedFaultEdit<KeyNotFoundException>(dto, "Brojilo nije pronadjeno.");
    }

    [Test]
    public async Task IzmeniKvar_NepostojeciPotrosac_OdbijaIzmenuIKvarOstajeIsti()
    {
        var (consumerId, serial) = await CreateLinkedMeterAsync();
        var dto = ValidKvar(consumerId, serial);
        dto.Id = await AddFaultAsync(dto);
        dto.PotrosacId = long.MaxValue;

        await AssertRejectedFaultEdit<KeyNotFoundException>(dto, "Potrosac nije pronadjen.");
    }

    [Test]
    public async Task OtkloniKvar_PodaciSaDatumomPostavljajuTrajanjeIKomentar()
    {
        var (consumerId, serial) = await CreateLinkedMeterAsync();
        var dto = ValidKvar(consumerId, serial);
        var id = await AddFaultAsync(dto);
        var resolvedAt = dto.DatumPrijave.AddHours(4);

        await Kvarovi.OtkloniKvar(new OtkloniKvarDto
        {
            KvarId = id,
            DatumOtklanjanja = resolvedAt,
            Komentar = "  otklonjeno  "
        });

        var saved = await Kvarovi.VratiKvar(id);
        Assert.That(saved.Status, Is.EqualTo("OTKLONJEN"));
        Assert.That(saved.DatumOtklanjanja!.Value, Is.EqualTo(resolvedAt).Within(TimeSpan.FromMilliseconds(1)));
        Assert.That(saved.TrajanjeUSatima, Is.EqualTo(4m));
        Assert.That(saved.Komentar, Is.EqualTo("otklonjeno"));
    }

    [TestCase(0)]
    [TestCase(2)]
    public async Task OtkloniKvar_ZadatoTrajanje_UpisujeZadatuVrednost(int trajanje)
    {
        var (consumerId, serial) = await CreateLinkedMeterAsync();
        var dto = ValidKvar(consumerId, serial);
        var id = await AddFaultAsync(dto);

        await Kvarovi.OtkloniKvar(new OtkloniKvarDto
        {
            KvarId = id,
            DatumOtklanjanja = dto.DatumPrijave.AddHours(4),
            TrajanjeUSatima = trajanje
        });

        var saved = await Kvarovi.VratiKvar(id);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(saved.Status, Is.EqualTo("OTKLONJEN"));
            Assert.That(saved.TrajanjeUSatima, Is.EqualTo((decimal)trajanje));
        }
    }

    [Test]
    public async Task OtkloniKvar_SamoId_UpisujeTrenutniDatumIIzracunatoTrajanje()
    {
        var (consumerId, serial) = await CreateLinkedMeterAsync();
        var dto = ValidKvar(consumerId, serial);
        dto.DatumPrijave = DateTime.Now.AddHours(-3);
        var id = await AddFaultAsync(dto);

        var before = DateTime.Now;
        await Kvarovi.OtkloniKvar(id);
        var after = DateTime.Now;

        var saved = await Kvarovi.VratiKvar(id);
        Assert.That(saved.DatumOtklanjanja, Is.Not.Null);
        var resolvedAt = saved.DatumOtklanjanja.GetValueOrDefault();
        var elapsedHours = (decimal)(resolvedAt - saved.DatumPrijave).TotalHours;

        using (Assert.EnterMultipleScope())
        {
            Assert.That(saved.Status, Is.EqualTo("OTKLONJEN"));
            Assert.That(resolvedAt, Is.InRange(before.AddMilliseconds(-1), after));
            Assert.That(saved.TrajanjeUSatima, Is.EqualTo(elapsedHours).Within(0.0050001m));
            Assert.That(saved.Komentar, Is.EqualTo(dto.Komentar));
        }
    }

    [Test]
    public async Task OtkloniKvar_PrazniKomentarZadrzavaPostojeciKomentar()
    {
        var (consumerId, serial) = await CreateLinkedMeterAsync();
        var dto = ValidKvar(consumerId, serial);
        var id = await AddFaultAsync(dto);

        await Kvarovi.OtkloniKvar(new OtkloniKvarDto
        {
            KvarId = id,
            DatumOtklanjanja = dto.DatumPrijave.AddHours(2),
            Komentar = " "
        });

        Assert.That((await Kvarovi.VratiKvar(id)).Komentar, Is.EqualTo(dto.Komentar));
    }

    [TestCase(0L)]
    [TestCase(-1L)]
    public void OtkloniKvar_NepozitivanId_BacaArgumentException(long id)
    {
        var dto = new OtkloniKvarDto { KvarId = id, DatumOtklanjanja = CurrentTimestamp };

        var error = Assert.ThrowsAsync<ArgumentException>(() => Kvarovi.OtkloniKvar(dto));
        Assert.That(error!.Message, Is.EqualTo("Id kvara je obavezan."));
    }

    [Test]
    public void OtkloniKvar_NullDTO_BacaArgumentNullException()
    {
        Assert.ThrowsAsync<ArgumentNullException>(() => Kvarovi.OtkloniKvar((OtkloniKvarDto)null!));
    }

    [Test]
    public void OtkloniKvar_SamoNepostojeciId_BacaKeyNotFoundException()
    {
        Assert.ThrowsAsync<KeyNotFoundException>(() => Kvarovi.OtkloniKvar(long.MaxValue));
    }

    [Test]
    public void OtkloniKvar_PodaciZaNepostojeciId_BacaKeyNotFoundException()
    {
        var dto = new OtkloniKvarDto { KvarId = long.MaxValue, DatumOtklanjanja = CurrentTimestamp };

        Assert.ThrowsAsync<KeyNotFoundException>(() => Kvarovi.OtkloniKvar(dto));
    }

    [Test]
    public async Task OtkloniKvar_NedostajeDatum_OdbijaIzmenuIKvarOstajeIsti()
    {
        var (consumerId, serial) = await CreateLinkedMeterAsync();
        var id = await AddFaultAsync(ValidKvar(consumerId, serial));

        await AssertRejectedFaultResolution(new OtkloniKvarDto { KvarId = id }, "Datum otklanjanja je obavezan.");
    }

    [Test]
    public async Task OtkloniKvar_DatumPrePrijave_OdbijaIzmenuIKvarOstajeIsti()
    {
        var (consumerId, serial) = await CreateLinkedMeterAsync();
        var dto = ValidKvar(consumerId, serial);
        var id = await AddFaultAsync(dto);

        await AssertRejectedFaultResolution(new OtkloniKvarDto
        {
            KvarId = id,
            DatumOtklanjanja = dto.DatumPrijave.AddMinutes(-1)
        }, "Datum otklanjanja ne moze biti pre datuma prijave.");
    }

    [Test]
    public async Task OtkloniKvar_NegativnoTrajanje_OdbijaIzmenuIKvarOstajeIsti()
    {
        var (consumerId, serial) = await CreateLinkedMeterAsync();
        var dto = ValidKvar(consumerId, serial);
        var id = await AddFaultAsync(dto);

        await AssertRejectedFaultResolution(new OtkloniKvarDto
        {
            KvarId = id,
            DatumOtklanjanja = dto.DatumPrijave.AddHours(1),
            TrajanjeUSatima = -1m
        }, "Trajanje kvara ne moze biti negativno.");
    }

    [Test]
    public async Task ObrisiKvar_PostojeciId_BriseKvar()
    {
        var (consumerId, serial) = await CreateLinkedMeterAsync();
        var id = await AddFaultAsync(ValidKvar(consumerId, serial));

        await Kvarovi.ObrisiKvar(id);

        Assert.ThrowsAsync<KeyNotFoundException>(() => Kvarovi.VratiKvar(id));
    }

    [Test]
    public void ObrisiKvar_NepostojeciId_BacaKeyNotFoundException()
    {
        Assert.ThrowsAsync<KeyNotFoundException>(() => Kvarovi.ObrisiKvar(long.MaxValue));
    }

    private static readonly string[] InvalidFields = ["serial", "consumer", "date", "type", "status", "priority", "resolutionDate", "duration"];

    private async Task AssertRejectedFaultEdit<TException>(KvarSaveDto dto, string message)
        where TException : Exception
    {
        var before = await Kvarovi.VratiKvar(dto.Id);
        dto.OpisProblema = "Odbijena izmena";

        var error = Assert.ThrowsAsync<TException>(() => Kvarovi.IzmeniKvar(dto));
        var after = await Kvarovi.VratiKvar(dto.Id);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(error!.Message, Is.EqualTo(message));
            Assert.That(after.SerijskiBroj, Is.EqualTo(before.SerijskiBroj));
            Assert.That(after.PotrosacId, Is.EqualTo(before.PotrosacId));
            Assert.That(after.OpisProblema, Is.EqualTo(before.OpisProblema));
        }
    }

    private async Task AssertRejectedFaultResolution(OtkloniKvarDto dto, string message)
    {
        var before = await Kvarovi.VratiKvar(dto.KvarId);
        dto.Komentar = "Odbijeno otklanjanje";

        var error = Assert.ThrowsAsync<ArgumentException>(() => Kvarovi.OtkloniKvar(dto));
        var after = await Kvarovi.VratiKvar(dto.KvarId);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(error!.Message, Is.EqualTo(message));
            Assert.That(after.Status, Is.EqualTo(before.Status));
            Assert.That(after.DatumOtklanjanja, Is.EqualTo(before.DatumOtklanjanja));
            Assert.That(after.TrajanjeUSatima, Is.EqualTo(before.TrajanjeUSatima));
            Assert.That(after.Komentar, Is.EqualTo(before.Komentar));
        }
    }

    private static void InvalidateFaultField(KvarSaveDto dto, string field)
    {
        switch (field)
        {
            case "serial": dto.SerijskiBroj = " "; break;
            case "consumer": dto.PotrosacId = 0; break;
            case "date": dto.DatumPrijave = default; break;
            case "type": dto.TipKvara = " "; break;
            case "status": dto.Status = "NEPOSTOJECI"; break;
            case "priority": dto.Prioritet = "NEPOSTOJECI"; break;
            case "resolutionDate": dto.DatumOtklanjanja = dto.DatumPrijave.AddDays(-1); break;
            case "duration": dto.TrajanjeUSatima = -1; break;
        }
    }
}
