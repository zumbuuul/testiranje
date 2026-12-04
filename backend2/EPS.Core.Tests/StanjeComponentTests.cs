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

        var id = await AddStateAsync(dto);
        var saved = await Stanja.VratiStanje(id);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(id, Is.Positive);
            Assert.That(saved.Lokacija, Is.EqualTo(dto.Lokacija));
            Assert.That(saved.UkupnaPotrosnja, Is.EqualTo(dto.UkupnaPotrosnja));
        }
    }

    [Test]
    public async Task VratiStanja_SadrziKreiraniZapis()
    {
        var id = await AddStateAsync(ValidStanje());

        var states = await Stanja.VratiStanja();

        Assert.That(states, Has.Some.Property(nameof(app.DTO.StanjeListDto.Id)).EqualTo(id));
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
        var dto = InvalidState(field);

        Assert.ThrowsAsync<ArgumentException>(() => AddStateAsync(dto));
    }

    [Test]
    public void IzmeniStanje_NeispravanPodatak_BacaArgumentException([ValueSource(nameof(InvalidFields))] string field)
    {
        var dto = InvalidState(field);
        dto.Id = 1;

        Assert.ThrowsAsync<ArgumentException>(() => Stanja.IzmeniStanje(dto));
    }

    [Test]
    public void IzmeniStanje_NedostajeId_BacaArgumentException()
    {
        Assert.ThrowsAsync<ArgumentException>(() => Stanja.IzmeniStanje(ValidStanje()));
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

    private static app.DTO.StanjeSaveDto InvalidState(string field)
    {
        var dto = ValidStanje();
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
        }
        return dto;
    }
}
