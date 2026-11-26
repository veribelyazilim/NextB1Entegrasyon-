using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Security.Cryptography;
using Microsoft.AspNetCore.Authorization;
using NextB1Entegrasyon_ZIRHLI.Permissions;
using NextB1Entegrasyon_ZIRHLI.Firmalar.Dtos;
using OpenIddict.Abstractions;
using Volo.Abp;
using Volo.Abp.Authorization.Permissions;
using Volo.Abp.Domain.Entities;
using Volo.Abp.OpenIddict.Applications;
using Volo.Abp.PermissionManagement;

namespace NextB1Entegrasyon_ZIRHLI.Firmalar;

/// <summary>
/// Dış firmaların (OpenIddict client_credentials client'ları) yönetimi.
/// Sadece FirmaYonetimi yetkisi olan bizim kullanıcılarımız çağırır.
/// /api/app/firma-yonetim/...
/// </summary>
[Authorize(NextB1Entegrasyon_ZIRHLIPermissions.FirmaYonetimi)]
public class FirmaYonetimAppService : NextB1Entegrasyon_ZIRHLIAppService, IFirmaYonetimAppService
{
    /// <summary>OpenIddictDataSeedContributor'daki API scope'u; token'ın audience'ı bu scope'tan gelir.</summary>
    private const string ApiScope = "NextB1Entegrasyon_ZIRHLI";

    private readonly IAbpApplicationManager _applicationManager;
    private readonly IPermissionManager _permissionManager;
    private readonly IPermissionDefinitionManager _permissionDefinitionManager;

    public FirmaYonetimAppService(
        IAbpApplicationManager applicationManager,
        IPermissionManager permissionManager,
        IPermissionDefinitionManager permissionDefinitionManager)
    {
        _applicationManager = applicationManager;
        _permissionManager = permissionManager;
        _permissionDefinitionManager = permissionDefinitionManager;
    }

    /// <summary>Yeni firma oluşturur. Şifre verilmezse üretilir; dönen secret bir daha gösterilmez.</summary>
    public async Task<FirmaSecretDto> CreateAsync(FirmaOlusturDto input)
    {
        if (await _applicationManager.FindByClientIdAsync(input.ClientId) != null)
        {
            throw new UserFriendlyException($"'{input.ClientId}' adında bir firma zaten var.");
        }

        var secret = string.IsNullOrWhiteSpace(input.ClientSecret) ? SecretUret() : input.ClientSecret;

        var descriptor = new AbpApplicationDescriptor
        {
            ClientId = input.ClientId,
            ClientSecret = secret,
            DisplayName = input.Ad,
            ClientType = OpenIddictConstants.ClientTypes.Confidential,
            ApplicationType = OpenIddictConstants.ApplicationTypes.Web,
            ConsentType = OpenIddictConstants.ConsentTypes.Implicit
        };

        descriptor.Permissions.Add(OpenIddictConstants.Permissions.Endpoints.Token);
        descriptor.Permissions.Add(OpenIddictConstants.Permissions.GrantTypes.ClientCredentials);
        descriptor.Permissions.Add(OpenIddictConstants.Permissions.Prefixes.Scope + ApiScope);

        await _applicationManager.CreateAsync(descriptor);

        return new FirmaSecretDto { ClientId = input.ClientId, ClientSecret = secret };
    }

    /// <summary>Firmaların listesi (sadece client_credentials firmaları; Swagger vb. client'lar hariç).</summary>
    public async Task<List<FirmaDto>> GetListAsync()
    {
        var sonuc = new List<FirmaDto>();

        await foreach (var application in _applicationManager.ListAsync())
        {
            if (!await FirmaMiAsync(application))
            {
                continue;
            }

            var clientId = (await _applicationManager.GetClientIdAsync(application))!;

            sonuc.Add(new FirmaDto
            {
                ClientId = clientId,
                Ad = await _applicationManager.GetDisplayNameAsync(application),
                Yetkiler = await VerilenYetkilerAsync(clientId)
            });
        }

        return sonuc.OrderBy(f => f.ClientId).ToList();
    }

    /// <summary>Firmanın secret'ını yeniler; eski secret hemen geçersiz olur.</summary>
    public async Task<FirmaSecretDto> SecretYenileAsync(string clientId)
    {
        var application = await FirmaGetirAsync(clientId);

        var secret = SecretUret();

        var descriptor = new AbpApplicationDescriptor();
        await _applicationManager.PopulateAsync(descriptor, application);
        descriptor.ClientSecret = secret;

        await _applicationManager.UpdateAsync(application, descriptor);

        return new FirmaSecretDto { ClientId = clientId, ClientSecret = secret };
    }

    /// <summary>Verilebilecek yetkiler (FirmaYonetimi hariç).</summary>
    public async Task<List<YetkiTanimDto>> GetYetkiTanimlariAsync()
    {
        return (await VerilebilirYetkilerAsync())
            .Select(p => new YetkiTanimDto { Ad = p.Name, GorunenAd = p.DisplayName?.Localize(StringLocalizerFactory)?.Value })
            .ToList();
    }

    public async Task<List<string>> GetYetkilerAsync(string clientId)
    {
        await FirmaGetirAsync(clientId);
        return await VerilenYetkilerAsync(clientId);
    }

    /// <summary>Firmanın yetkilerini verilen listeye eşitler.</summary>
    public async Task<List<string>> YetkiAyarlaAsync(FirmaYetkiAyarlaDto input)
    {
        await FirmaGetirAsync(input.ClientId);

        var verilebilir = (await VerilebilirYetkilerAsync()).Select(p => p.Name).ToHashSet();

        var istenen = input.Yetkiler.Distinct().ToList();
        var gecersiz = istenen.Where(y => !verilebilir.Contains(y)).ToList();
        if (gecersiz.Count > 0)
        {
            throw new UserFriendlyException($"Geçersiz yetki: {string.Join(", ", gecersiz)}");
        }

        foreach (var yetki in verilebilir)
        {
            await _permissionManager.SetForClientAsync(input.ClientId, yetki, istenen.Contains(yetki));
        }

        return await VerilenYetkilerAsync(input.ClientId);
    }

    /// <summary>Firmayı ve yetkilerini siler.</summary>
    public async Task DeleteAsync(string clientId)
    {
        var application = await FirmaGetirAsync(clientId);

        foreach (var yetki in await VerilenYetkilerAsync(clientId))
        {
            await _permissionManager.SetForClientAsync(clientId, yetki, false);
        }

        await _applicationManager.DeleteAsync(application);
    }

    private async Task<object> FirmaGetirAsync(string clientId)
    {
        var application = string.IsNullOrWhiteSpace(clientId)
            ? null
            : await _applicationManager.FindByClientIdAsync(clientId);

        if (application == null || !await FirmaMiAsync(application))
        {
            throw new EntityNotFoundException(typeof(FirmaDto), clientId);
        }

        return application;
    }

    private async Task<bool> FirmaMiAsync(object application)
    {
        return await _applicationManager.HasClientTypeAsync(application, OpenIddictConstants.ClientTypes.Confidential)
            && await _applicationManager.HasPermissionAsync(application, OpenIddictConstants.Permissions.GrantTypes.ClientCredentials)
            && !await _applicationManager.HasPermissionAsync(application, OpenIddictConstants.Permissions.GrantTypes.AuthorizationCode);
    }

    private async Task<List<string>> VerilenYetkilerAsync(string clientId)
    {
        var verilebilir = (await VerilebilirYetkilerAsync()).Select(p => p.Name).ToHashSet();

        return (await _permissionManager.GetAllForClientAsync(clientId))
            .Where(p => p.IsGranted && verilebilir.Contains(p.Name))
            .Select(p => p.Name)
            .OrderBy(p => p)
            .ToList();
    }

    private async Task<List<PermissionDefinition>> VerilebilirYetkilerAsync()
    {
        return (await _permissionDefinitionManager.GetPermissionsAsync())
            .Where(p => p.Name.StartsWith(NextB1Entegrasyon_ZIRHLIPermissions.GroupName + ".")
                        && p.Name != NextB1Entegrasyon_ZIRHLIPermissions.FirmaYonetimi)
            .ToList();
    }

    private static string SecretUret()
    {
        return Convert.ToBase64String(RandomNumberGenerator.GetBytes(32))
            .Replace('+', '-').Replace('/', '_').TrimEnd('=');
    }
}
