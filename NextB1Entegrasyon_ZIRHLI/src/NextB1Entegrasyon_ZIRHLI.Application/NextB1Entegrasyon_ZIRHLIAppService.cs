using NextB1Entegrasyon_ZIRHLI.Localization;
using Volo.Abp.Application.Services;

namespace NextB1Entegrasyon_ZIRHLI;

/* Inherit your application services from this class.
 */
public abstract class NextB1Entegrasyon_ZIRHLIAppService : ApplicationService
{
    protected NextB1Entegrasyon_ZIRHLIAppService()
    {
        LocalizationResource = typeof(NextB1Entegrasyon_ZIRHLIResource);
    }
}
