using EPS.Playwright.Tests.Infrastructure;
using EPS.Playwright.Tests.Pages;

namespace EPS.Playwright.Tests.E2e;

[TestFixture]
[Category("E2E")]
public sealed class NavigationE2eTests : E2eTestBase
{
    [TestCase("potrosaci", "/api/potrosaci", "Potrošači")]
    [TestCase("brojila", "/api/brojila", "Brojila")]
    [TestCase("merenja", "/api/merenja", "Merenja")]
    [TestCase("racuni", "/api/racuni", "Računi")]
    [TestCase("kvarovi", "/api/kvarovi", "Kvarovi")]
    [TestCase("stanja", "/api/stanja", "Stanja mreže")]
    public async Task Navigacija_OtvaraStranicuIPrikazujePovezanApi(string key, string apiPath, string title)
    {
        var resource = new EpsResourcePage(Page, key, apiPath);

        await resource.OpenAsync();

        await Expect(Page.GetByRole(AriaRole.Heading, new PageGetByRoleOptions { Name = title, Level = 1 })).ToBeVisibleAsync();
        await Expect(Page.GetByText("API povezan")).ToBeVisibleAsync();
    }
}
