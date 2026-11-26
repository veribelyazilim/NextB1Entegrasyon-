using System.Collections.Generic;
using System.Threading.Tasks;
using NextB1Entegrasyon_ZIRHLI.Firmalar.Dtos;
using Volo.Abp.Application.Services;

namespace NextB1Entegrasyon_ZIRHLI.Firmalar;

/// <summary>
/// Dış firmaların (OpenIddict client_credentials client'ları) yönetimi: /api/app/firma-yonetim/...
/// Sadece FirmaYonetimi yetkisi olan bizim kullanıcılarımız çağırır.
/// </summary>
public interface IFirmaYonetimAppService : IApplicationService
{
    Task<FirmaSecretDto> CreateAsync(FirmaOlusturDto input);

    Task<List<FirmaDto>> GetListAsync();

    Task<FirmaSecretDto> SecretYenileAsync(string clientId);

    Task<List<YetkiTanimDto>> GetYetkiTanimlariAsync();

    Task<List<string>> GetYetkilerAsync(string clientId);

    Task<List<string>> YetkiAyarlaAsync(FirmaYetkiAyarlaDto input);

    Task DeleteAsync(string clientId);
}
