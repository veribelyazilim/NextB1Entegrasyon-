using System.Threading.Tasks;
using NextB1Entegrasyon_UK.Urunler.Dtos;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Application.Services;

namespace NextB1Entegrasyon_UK.Urunler;

/// <summary>Dış firmalara ürün verisi: GET /api/app/urun?ortam=Canli|Test</summary>
public interface IUrunAppService : IApplicationService
{
    Task<PagedResultDto<UrunDto>> GetListAsync(UrunListeInput input);
}
