using Microsoft.Extensions.Localization;
using NextB1Entegrasyon_UK.Localization;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Ui.Branding;

namespace NextB1Entegrasyon_UK;

[Dependency(ReplaceServices = true)]
public class NextB1Entegrasyon_UKBrandingProvider : DefaultBrandingProvider
{
    private IStringLocalizer<NextB1Entegrasyon_UKResource> _localizer;

    public NextB1Entegrasyon_UKBrandingProvider(IStringLocalizer<NextB1Entegrasyon_UKResource> localizer)
    {
        _localizer = localizer;
    }

    public override string AppName => _localizer["AppName"];
}
