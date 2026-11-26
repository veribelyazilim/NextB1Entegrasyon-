using NextB1Entegrasyon_UK.Localization;
using Volo.Abp.Application.Services;

namespace NextB1Entegrasyon_UK;

/* Inherit your application services from this class.
 */
public abstract class NextB1Entegrasyon_UKAppService : ApplicationService
{
    protected NextB1Entegrasyon_UKAppService()
    {
        LocalizationResource = typeof(NextB1Entegrasyon_UKResource);
    }
}
