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
        var dto = InvalidFault(field);

        Assert.ThrowsAsync<ArgumentException>(() => AddFaultAsync(dto));
    }

    [Test]
    public void IzmeniKvar_NeispravanPodatak_BacaArgumentException([ValueSource(nameof(InvalidFields))] string field)
    {
        var dto = InvalidFault(field);
        dto.Id = 1;

        Assert.ThrowsAsync<ArgumentException>(() => Kvarovi.IzmeniKvar(dto));
    }

    [Test]
    public void IzmeniKvar_NepostojeciId_BacaKeyNotFoundException()
    {
        var dto = ValidKvar(1, Unique("EPS-METER"));
        dto.Id = long.MaxValue;

        Assert.ThrowsAsync<KeyNotFoundException>(() => Kvarovi.IzmeniKvar(dto));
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

    [Test]
    public void OtkloniKvar_NeispravanPodatak_BacaArgumentException([ValueSource(nameof(InvalidResolveFields))] string field)
    {
        var dto = InvalidResolve(field);

        Assert.ThrowsAsync<ArgumentException>(() => Kvarovi.OtkloniKvar(dto));
    }

    [Test]
    public void OtkloniKvar_NullDTO_BacaArgumentNullException()
    {
        Assert.ThrowsAsync<ArgumentNullException>(() => Kvarovi.OtkloniKvar((OtkloniKvarDto)null!));
    }

    [Test]
    public async Task OtkloniKvar_NepostojeciId_BacaKeyNotFoundException()
    {
        Assert.ThrowsAsync<KeyNotFoundException>(() => Kvarovi.OtkloniKvar(long.MaxValue));
    }

    [Test]
    public async Task OtkloniKvar_DatumPrePrijave_BacaArgumentException()
    {
        var (consumerId, serial) = await CreateLinkedMeterAsync();
        var dto = ValidKvar(consumerId, serial);
        dto.Id = await AddFaultAsync(dto);

        Assert.ThrowsAsync<ArgumentException>(() => Kvarovi.OtkloniKvar(new OtkloniKvarDto
        {
            KvarId = dto.Id,
            DatumOtklanjanja = dto.DatumPrijave.AddMinutes(-1)
        }));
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
    private static readonly string[] InvalidResolveFields = ["id", "date"];

    private static KvarSaveDto InvalidFault(string field)
    {
        var dto = ValidKvar(1, Unique("EPS-METER"));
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
        return dto;
    }

    private static OtkloniKvarDto InvalidResolve(string field) => new()
    {
        KvarId = field == "id" ? 0 : 1,
        DatumOtklanjanja = field == "date" ? default : CurrentTimestamp
    };
}
