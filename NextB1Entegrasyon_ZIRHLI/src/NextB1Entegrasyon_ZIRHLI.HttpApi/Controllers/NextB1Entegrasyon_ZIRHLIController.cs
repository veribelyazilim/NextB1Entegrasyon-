using NextB1Entegrasyon_ZIRHLI.Localization;
using Volo.Abp.AspNetCore.Mvc;

namespace NextB1Entegrasyon_ZIRHLI.Controllers;

/* Inherit your controllers from this class.
 */
public abstract class NextB1Entegrasyon_ZIRHLIController : AbpControllerBase
{
    protected NextB1Entegrasyon_ZIRHLIController()
    {
        LocalizationResource = typeof(NextB1Entegrasyon_ZIRHLIResource);
    }
}
