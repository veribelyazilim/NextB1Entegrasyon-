using Microsoft.Extensions.Localization;
using NextB1Entegrasyon_ZIRHLI.Localization;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Ui.Branding;

namespace NextB1Entegrasyon_ZIRHLI;

[Dependency(ReplaceServices = true)]
public class NextB1Entegrasyon_ZIRHLIBrandingProvider : DefaultBrandingProvider
{
    private IStringLocalizer<NextB1Entegrasyon_ZIRHLIResource> _localizer;

    public NextB1Entegrasyon_ZIRHLIBrandingProvider(IStringLocalizer<NextB1Entegrasyon_ZIRHLIResource> localizer)
    {
        _localizer = localizer;
    }

    public override string AppName => _localizer["AppName"];
}
