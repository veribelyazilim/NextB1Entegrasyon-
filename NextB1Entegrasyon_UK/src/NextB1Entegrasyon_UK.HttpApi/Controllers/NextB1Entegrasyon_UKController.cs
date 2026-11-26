using NextB1Entegrasyon_UK.Localization;
using Volo.Abp.AspNetCore.Mvc;

namespace NextB1Entegrasyon_UK.Controllers;

/* Inherit your controllers from this class.
 */
public abstract class NextB1Entegrasyon_UKController : AbpControllerBase
{
    protected NextB1Entegrasyon_UKController()
    {
        LocalizationResource = typeof(NextB1Entegrasyon_UKResource);
    }
}
