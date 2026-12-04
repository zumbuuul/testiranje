using app.DTO;
using EPS.Core.Tests.Infrastructure;

namespace EPS.Core.Tests;

[TestFixture]
[Category("Komponentni")]
[Category("Stanje")]
public sealed class StanjeComponentTests : EpsComponentTestBase
{
    [Test]
    public async Task DodajStanje_IspravniPodaci_CuvaStanje()
    {
        var dto = ValidStanje();
        dto.DatumIVreme = new DateTime(2024, 2, 29, 12, 0, 0);
        dto.Lokacija = $"  {dto.Lokacija}  ";
        dto.Komentar = "  Provera napona  ";

        var id = await AddStateAsync(dto);
        var saved = await Stanja.VratiStanje(id);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(id, Is.Positive);
            Assert.That(saved.Id, Is.EqualTo(id));
            Assert.That(saved.DatumIVreme, Is.EqualTo(dto.DatumIVreme));
            Assert.That(saved.Lokacija, Is.EqualTo(dto.Lokacija.Trim()));
            Assert.That(saved.Transformator, Is.EqualTo(dto.Transformator));
            Assert.That(saved.Status, Is.EqualTo(dto.Status));
            Assert.That(saved.Komentar, Is.EqualTo("Provera napona"));
            Assert.That(saved.NaponskiNivo, Is.EqualTo(dto.NaponskiNivo));
            Assert.That(saved.UkupnaPotrosnja, Is.EqualTo(dto.UkupnaPotrosnja));
            Assert.That(saved.Gubitak, Is.EqualTo(dto.Gubitak));
            Assert.That(saved.DistribuiranaEnergija, Is.EqualTo(dto.DistribuiranaEnergija));
            Assert.That(saved.ProizvedenaEnergija, Is.EqualTo(dto.ProizvedenaEnergija));
        }
    }

    [Test]
    public async Task DodajStanje_NulteVrednostiPrazanKomentar_CuvaNuleIPostavljaNull()
    {
        var dto = ValidStanje();
        dto.NaponskiNivo = 0m;
        dto.UkupnaPotrosnja = 0m;
        dto.Gubitak = 0m;
        dto.DistribuiranaEnergija = 0m;
        dto.ProizvedenaEnergija = 0m;
        dto.Komentar = "  ";

        var id = await AddStateAsync(dto);
        var saved = await Stanja.VratiStanje(id);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(saved.NaponskiNivo, Is.Zero);
            Assert.That(saved.UkupnaPotrosnja, Is.Zero);
            Assert.That(saved.Gubitak, Is.Zero);
            Assert.That(saved.DistribuiranaEnergija, Is.Zero);
            Assert.That(saved.ProizvedenaEnergija, Is.Zero);
            Assert.That(saved.Komentar, Is.Null);
        }
    }

    [Test]
    public async Task VratiStanja_SortiraPoVremenuZatimPoIdOpadajuce()
    {
        var older = ValidStanje();
        older.DatumIVreme = new DateTime(2024, 2, 28, 12, 0, 0);
        var newer = ValidStanje();
        newer.DatumIVreme = older.DatumIVreme.AddDays(1);
        var firstNewerId = await AddStateAsync(newer);
        var olderId = await AddStateAsync(older);
        var secondNewerId = await AddStateAsync(newer);
        long[] expectedOrder = [secondNewerId, firstNewerId, olderId];

        var states = await Stanja.VratiStanja();

        Assert.That(states.Select(state => state.Id).Where(expectedOrder.Contains), Is.EqualTo(expectedOrder));
    }

    [Test]
    public void VratiStanje_NepostojeciId_BacaKeyNotFoundException()
    {
        Assert.ThrowsAsync<KeyNotFoundException>(() => Stanja.VratiStanje(long.MaxValue));
    }

    [Test]
    public async Task IzmeniStanje_IspravniPodaci_MenjaSacuvaneVrednosti()
    {
        var dto = ValidStanje();
        dto.Id = await AddStateAsync(dto);
        dto.Status = "IZMENJENO";
        dto.Gubitak = 0m;

        await Stanja.IzmeniStanje(dto);
        var saved = await Stanja.VratiStanje(dto.Id);

        Assert.That(saved.Status, Is.EqualTo("IZMENJENO"));
        Assert.That(saved.Gubitak, Is.Zero);
    }

    [Test]
    public void DodajStanje_NeispravanPodatak_BacaArgumentException([ValueSource(nameof(InvalidFields))] string field)
    {
        var dto = ValidStanje();
        SetInvalidField(dto, field);

        Assert.ThrowsAsync<ArgumentException>(() => AddStateAsync(dto));
    }

    [Test]
    public async Task IzmeniStanje_NeispravanPodatak_BacaArgumentExceptionIOstavljaZapis([ValueSource(nameof(InvalidFields))] string field)
    {
        var dto = ValidStanje();
        dto.Id = await AddStateAsync(dto);
        var originalComment = dto.Komentar;
        dto.Komentar = "Odbijena izmena";
        SetInvalidField(dto, field);

        Assert.ThrowsAsync<ArgumentException>(() => Stanja.IzmeniStanje(dto));
        Assert.That((await Stanja.VratiStanje(dto.Id)).Komentar, Is.EqualTo(originalComment));
    }

    [TestCase(0L)]
    [TestCase(-1L)]
    public void IzmeniStanje_NepozitivanId_BacaArgumentException(long id)
    {
        var dto = ValidStanje();
        dto.Id = id;

        Assert.ThrowsAsync<ArgumentException>(() => Stanja.IzmeniStanje(dto));
    }

    [Test]
    public void CRUDMetode_NullDTO_BacajuArgumentNullException()
    {
        Assert.ThrowsAsync<ArgumentNullException>(() => AddStateAsync(null!));
        Assert.ThrowsAsync<ArgumentNullException>(() => Stanja.IzmeniStanje(null!));
    }

    [Test]
    public void IzmeniStanje_NepostojeciId_BacaKeyNotFoundException()
    {
        var dto = ValidStanje();
        dto.Id = long.MaxValue;

        Assert.ThrowsAsync<KeyNotFoundException>(() => Stanja.IzmeniStanje(dto));
    }

    [Test]
    public async Task ObrisiStanje_PostojeciId_BriseZapis()
    {
        var id = await AddStateAsync(ValidStanje());

        await Stanja.ObrisiStanje(id);

        Assert.ThrowsAsync<KeyNotFoundException>(() => Stanja.VratiStanje(id));
    }

    [Test]
    public void ObrisiStanje_NepostojeciId_BacaKeyNotFoundException()
    {
        Assert.ThrowsAsync<KeyNotFoundException>(() => Stanja.ObrisiStanje(long.MaxValue));
    }

    private static readonly string[] InvalidFields = ["datum", "lokacija", "transformator", "status", "napon", "proizvedena", "distribuirana", "gubitak", "potrosnja"];

    private static void SetInvalidField(StanjeSaveDto dto, string field)
    {
        switch (field)
        {
            case "datum": dto.DatumIVreme = default; break;
            case "lokacija": dto.Lokacija = " "; break;
            case "transformator": dto.Transformator = " "; break;
            case "status": dto.Status = " "; break;
            case "napon": dto.NaponskiNivo = -1m; break;
            case "proizvedena": dto.ProizvedenaEnergija = -1m; break;
            case "distribuirana": dto.DistribuiranaEnergija = -1m; break;
            case "gubitak": dto.Gubitak = -1m; break;
            case "potrosnja": dto.UkupnaPotrosnja = -1m; break;
            default: throw new InvalidOperationException($"Nepoznato testno polje stanja: {field}.");
        }
    }
}
