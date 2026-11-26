using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography.X509Certificates;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Cors;
using Microsoft.AspNetCore.Http;
using System.Threading.Tasks;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.AspNetCore.Extensions.DependencyInjection;
using OpenIddict.Validation.AspNetCore;
using OpenIddict.Server.AspNetCore;
using NextB1Entegrasyon_UK.EntityFrameworkCore;
using NextB1Entegrasyon_UK.MultiTenancy;
using NextB1Entegrasyon_UK.HealthChecks;
using Microsoft.OpenApi.Models;
using Volo.Abp;
using Volo.Abp.Studio;
using Volo.Abp.Account;
using Volo.Abp.Account.Web;
using Volo.Abp.AspNetCore.MultiTenancy;
using Volo.Abp.AspNetCore.Mvc;
using Volo.Abp.Autofac;
using Volo.Abp.Localization;
using Volo.Abp.Modularity;
using Volo.Abp.UI.Navigation.Urls;
using Volo.Abp.VirtualFileSystem;
using Volo.Abp.AspNetCore.Mvc.UI.Bundling;
using Volo.Abp.AspNetCore.Mvc.UI.Theme.Shared;
using Volo.Abp.AspNetCore.Mvc.UI.Theme.LeptonXLite;
using Volo.Abp.AspNetCore.Mvc.UI.Theme.LeptonXLite.Bundling;
using Microsoft.AspNetCore.Hosting;
using Volo.Abp.AspNetCore.Serilog;
using Volo.Abp.Identity;
using Volo.Abp.OpenIddict;
using Volo.Abp.Swashbuckle;
using Volo.Abp.Studio.Client.AspNetCore;
using Volo.Abp.Security.Claims;
using Volo.Abp.Auditing;
using NextB1Entegrasyon_UK.Entegrasyon;
using NextB1Entegrasyon_UK.Swagger;

namespace NextB1Entegrasyon_UK;

[DependsOn(
    typeof(NextB1Entegrasyon_UKHttpApiModule),
    typeof(AbpStudioClientAspNetCoreModule),
    typeof(AbpAspNetCoreMvcUiLeptonXLiteThemeModule),
    typeof(AbpAutofacModule),
    typeof(AbpAspNetCoreMultiTenancyModule),
    typeof(NextB1Entegrasyon_UKApplicationModule),
    typeof(NextB1Entegrasyon_UKEntityFrameworkCoreModule),
    typeof(AbpAccountWebOpenIddictModule),
    typeof(AbpSwashbuckleModule),
    typeof(AbpAspNetCoreSerilogModule)
    )]
public class NextB1Entegrasyon_UKHttpApiHostModule : AbpModule
{
    public override void PreConfigureServices(ServiceConfigurationContext context)
    {
        var hostingEnvironment = context.Services.GetHostingEnvironment();
        var configuration = context.Services.GetConfiguration();

        PreConfigure<OpenIddictBuilder>(builder =>
        {
            builder.AddValidation(options =>
            {
                options.AddAudiences("NextB1Entegrasyon_UK");
                options.UseLocalServer();
                options.UseAspNetCore();
            });
        });

        // NextB1 (ABP 7) ile aynı davranış: token imza/şifreleme için ABP'nin otomatik ürettiği
        // sertifika her ortamda kullanılır; openiddict.pfx / sertifika parmak izi gerekmez.
        // IIS'te uygulama havuzunda "Load User Profile = True" olmalı (sertifika profilde saklanır).
        if (!hostingEnvironment.IsDevelopment())
        {
            PreConfigure<OpenIddictServerBuilder>(serverBuilder =>
            {
                serverBuilder.SetIssuer(new Uri(configuration["AuthServer:Authority"]!));
            });
        }
    }

    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        var configuration = context.Services.GetConfiguration();
        var hostingEnvironment = context.Services.GetHostingEnvironment();

        if (!configuration.GetValue<bool>("App:DisablePII"))
        {
            Microsoft.IdentityModel.Logging.IdentityModelEventSource.ShowPII = true;
            Microsoft.IdentityModel.Logging.IdentityModelEventSource.LogCompleteSecurityArtifact = true;
        }

        if (!configuration.GetValue<bool>("AuthServer:RequireHttpsMetadata"))
        {
            Configure<OpenIddictServerAspNetCoreOptions>(options =>
            {
                options.DisableTransportSecurityRequirement = true;
            });
            
            Configure<ForwardedHeadersOptions>(options =>
            {
                options.ForwardedHeaders = ForwardedHeaders.XForwardedProto;
            });
        }

        ConfigureAuthentication(context);
        ConfigureUrls(configuration);
        ConfigureBundles();
        ConfigureConventionalControllers();
        ConfigureHealthChecks(context);
        ConfigureSwagger(context, configuration);
        ConfigureVirtualFileSystem(context);
        ConfigureCors(context, configuration);
        ConfigureEntegrasyon(context, configuration);
        ConfigureRateLimit(context, configuration);
    }

    /// <summary>
    /// /api: firma (client_id) başına dakikada N istek + aynı anda en fazla M istek (fazlası sıraya girer).
    /// /connect/token: IP başına dakikada N istek (secret/şifre denemesine karşı).
    /// Sınırlar appsettings "RateLimit" bölümünden okunur. Aşılırsa 429 + Retry-After döner.
    /// </summary>
    private void ConfigureRateLimit(ServiceConfigurationContext context, IConfiguration configuration)
    {
        var ayar = configuration.GetSection("RateLimit");
        var apiDakikadaIstek = ayar.GetValue("ApiDakikadaIstek", 60);
        var apiEsZamanliIstek = ayar.GetValue("ApiEsZamanliIstek", 2);
        var apiKuyruk = ayar.GetValue("ApiKuyruk", 10);
        var tokenDakikadaIstek = ayar.GetValue("TokenDakikadaIstek", 10);

        context.Services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;

            // Dakikalık sınırlar: /api firma bazında, /connect/token IP bazında.
            var dakikalik = PartitionedRateLimiter.Create<HttpContext, string>(http =>
            {
                if (ApiYolu(http.Request.Path))
                {
                    return RateLimitPartition.GetFixedWindowLimiter("api:" + IstemciAnahtari(http), _ => new FixedWindowRateLimiterOptions
                    {
                        PermitLimit = apiDakikadaIstek,
                        Window = TimeSpan.FromMinutes(1),
                        QueueLimit = 0
                    });
                }

                if (TokenYolu(http.Request.Path))
                {
                    return RateLimitPartition.GetFixedWindowLimiter("token:" + IpAnahtari(http), _ => new FixedWindowRateLimiterOptions
                    {
                        PermitLimit = tokenDakikadaIstek,
                        Window = TimeSpan.FromMinutes(1),
                        QueueLimit = 0
                    });
                }

                return RateLimitPartition.GetNoLimiter("serbest");
            });

            // Eş zamanlılık: aynı firmanın en fazla M isteği aynı anda proc'u çalıştırır, fazlası sırada bekler.
            var esZamanli = PartitionedRateLimiter.Create<HttpContext, string>(http =>
                ApiYolu(http.Request.Path)
                    ? RateLimitPartition.GetConcurrencyLimiter("api:" + IstemciAnahtari(http), _ => new ConcurrencyLimiterOptions
                    {
                        PermitLimit = apiEsZamanliIstek,
                        QueueLimit = apiKuyruk,
                        QueueProcessingOrder = QueueProcessingOrder.OldestFirst
                    })
                    : RateLimitPartition.GetNoLimiter("serbest"));

            options.GlobalLimiter = PartitionedRateLimiter.CreateChained(dakikalik, esZamanli);

            options.OnRejected = async (rejected, ct) =>
            {
                if (rejected.Lease.TryGetMetadata(MetadataName.RetryAfter, out var retryAfter))
                {
                    rejected.HttpContext.Response.Headers.RetryAfter = ((int)Math.Ceiling(retryAfter.TotalSeconds)).ToString();
                }

                // Gövde yazılır; aksi hâlde UseErrorPage (/connect/token'da açık) 429'u /Error yönlendirmesine çevirir.
                await rejected.HttpContext.Response.WriteAsJsonAsync(new
                {
                    error = new
                    {
                        code = "TooManyRequests",
                        message = "Too many requests. Please retry after the time given in the Retry-After header."
                    }
                }, ct);
            };
        });
    }

    // Token'lı istekte firma (client_id), token'sız istekte IP adresi.
    private static string IstemciAnahtari(HttpContext http) =>
        http.User.FindFirst("client_id")?.Value
        ?? http.User.FindFirst("azp")?.Value
        ?? IpAnahtari(http);

    private static bool TokenYolu(PathString path) => path.StartsWithSegments("/connect/token");

    private static string IpAnahtari(HttpContext http) =>
        "ip:" + (http.Connection.RemoteIpAddress?.ToString() ?? "bilinmiyor");

    private void ConfigureEntegrasyon(ServiceConfigurationContext context, IConfiguration configuration)
    {
        Configure<EntegrasyonAyarlari>(configuration.GetSection("Entegrasyon"));

        // Firmaların veri çekme (GET) çağrıları da AbpAuditLogs'a yazılsın: hangi client ne zaman neyi çekti.
        Configure<AbpAuditingOptions>(options =>
        {
            options.IsEnabledForGetRequests = true;
        });

        // NextB1'deki Swagger token koruması: /swagger'a admin rollü token olmadan girilemez.
        // Middleware Development dışında devreye girer (OnApplicationInitialization).
        context.Services.Configure<MySwaggerOptions>(configuration.GetSection(MySwaggerOptions.SectionName));
        context.Services.AddSingleton<SwaggerTokenValidator>();
    }

    private void ConfigureAuthentication(ServiceConfigurationContext context)
    {
        context.Services.ForwardIdentityAuthenticationForBearer(OpenIddictValidationAspNetCoreDefaults.AuthenticationScheme);
        context.Services.Configure<AbpClaimsPrincipalFactoryOptions>(options =>
        {
            options.IsDynamicClaimsEnabled = true;
        });

        // Token'sız /api isteği giriş çerezine düşer; tarayıcı gibi /Account/Login'e yönlendirmek yerine
        // dış firmanın anlayacağı 401 / 403 dönülür. Diğer yollarda (giriş sayfası vb.) yönlendirme aynen kalır.
        context.Services.ConfigureApplicationCookie(options =>
        {
            options.Events.OnRedirectToLogin = ctx =>
            {
                if (ApiYolu(ctx.Request.Path))
                {
                    ctx.Response.StatusCode = StatusCodes.Status401Unauthorized;
                }
                else
                {
                    ctx.Response.Redirect(ctx.RedirectUri);
                }
                return Task.CompletedTask;
            };

            options.Events.OnRedirectToAccessDenied = ctx =>
            {
                if (ApiYolu(ctx.Request.Path))
                {
                    ctx.Response.StatusCode = StatusCodes.Status403Forbidden;
                }
                else
                {
                    ctx.Response.Redirect(ctx.RedirectUri);
                }
                return Task.CompletedTask;
            };
        });
    }

    private static bool ApiYolu(PathString path) => path.StartsWithSegments("/api");

    private void ConfigureUrls(IConfiguration configuration)
    {
        Configure<AppUrlOptions>(options =>
        {
            options.Applications["MVC"].RootUrl = configuration["App:SelfUrl"];
            options.RedirectAllowedUrls.AddRange(configuration["App:RedirectAllowedUrls"]?.Split(',') ?? Array.Empty<string>());
        });
    }

    private void ConfigureBundles()
    {
        Configure<AbpBundlingOptions>(options =>
        {
            options.StyleBundles.Configure(
                LeptonXLiteThemeBundles.Styles.Global,
                bundle =>
                {
                    bundle.AddFiles("/global-styles.css");
                }
            );

            options.ScriptBundles.Configure(
                LeptonXLiteThemeBundles.Scripts.Global,
                bundle =>
                {
                    bundle.AddFiles("/global-scripts.js");
                }
            );
        });
    }


    private void ConfigureVirtualFileSystem(ServiceConfigurationContext context)
    {
        var hostingEnvironment = context.Services.GetHostingEnvironment();

        if (hostingEnvironment.IsDevelopment())
        {
            Configure<AbpVirtualFileSystemOptions>(options =>
            {
                options.FileSets.ReplaceEmbeddedByPhysical<NextB1Entegrasyon_UKDomainSharedModule>(Path.Combine(hostingEnvironment.ContentRootPath, $"..{Path.DirectorySeparatorChar}NextB1Entegrasyon_UK.Domain.Shared"));
                options.FileSets.ReplaceEmbeddedByPhysical<NextB1Entegrasyon_UKDomainModule>(Path.Combine(hostingEnvironment.ContentRootPath, $"..{Path.DirectorySeparatorChar}NextB1Entegrasyon_UK.Domain"));
                options.FileSets.ReplaceEmbeddedByPhysical<NextB1Entegrasyon_UKApplicationContractsModule>(Path.Combine(hostingEnvironment.ContentRootPath, $"..{Path.DirectorySeparatorChar}NextB1Entegrasyon_UK.Application.Contracts"));
                options.FileSets.ReplaceEmbeddedByPhysical<NextB1Entegrasyon_UKApplicationModule>(Path.Combine(hostingEnvironment.ContentRootPath, $"..{Path.DirectorySeparatorChar}NextB1Entegrasyon_UK.Application"));
            });
        }
    }

    private void ConfigureConventionalControllers()
    {
        Configure<AbpAspNetCoreMvcOptions>(options =>
        {
            options.ConventionalControllers.Create(typeof(NextB1Entegrasyon_UKApplicationModule).Assembly);
        });
    }

    private static void ConfigureSwagger(ServiceConfigurationContext context, IConfiguration configuration)
    {
        context.Services.AddAbpSwaggerGenWithOidc(
            configuration["AuthServer:Authority"]!,
            ["NextB1Entegrasyon_UK"],
            [AbpSwaggerOidcFlows.AuthorizationCode],
            null,
            options =>
            {
                options.SwaggerDoc("v1", new OpenApiInfo { Title = "NextB1Entegrasyon_UK API", Version = "v1" });
                // Swagger'da sadece bizim uçlarımız (Application katmanı: urun, firma-yonetim) görünür.
                // ABP modüllerinin uçları (tenant, identity, feature, account...) çalışmaya devam eder, sadece listelenmez.
                var uygulamaAssembly = typeof(NextB1Entegrasyon_UKApplicationModule).Assembly;
                options.DocInclusionPredicate((docName, description) =>
                    description.ActionDescriptor is Microsoft.AspNetCore.Mvc.Controllers.ControllerActionDescriptor action
                    && action.ControllerTypeInfo.Assembly == uygulamaAssembly);
                options.CustomSchemaIds(type => type.FullName);
            });
    }

    private void ConfigureCors(ServiceConfigurationContext context, IConfiguration configuration)
    {
        context.Services.AddCors(options =>
        {
            options.AddDefaultPolicy(builder =>
            {
                builder
                    .WithOrigins(
                        configuration["App:CorsOrigins"]?
                            .Split(",", StringSplitOptions.RemoveEmptyEntries)
                            .Select(o => o.Trim().RemovePostFix("/"))
                            .ToArray() ?? Array.Empty<string>()
                    )
                    .WithAbpExposedHeaders()
                    .SetIsOriginAllowedToAllowWildcardSubdomains()
                    .AllowAnyHeader()
                    .AllowAnyMethod()
                    .AllowCredentials();
            });
        });
    }

    private void ConfigureHealthChecks(ServiceConfigurationContext context)
    {
        context.Services.AddNextB1Entegrasyon_UKHealthChecks();
    }

    public override void OnApplicationInitialization(ApplicationInitializationContext context)
    {
        var app = context.GetApplicationBuilder();
        var env = context.GetEnvironment();

        app.UseForwardedHeaders();

        if (env.IsDevelopment())
        {
            app.UseDeveloperExceptionPage();
        }

        app.UseAbpRequestLocalization();

        if (!env.IsDevelopment())
        {
            // Hata sayfası sadece tarayıcı sayfaları için. /api'de UseErrorPage gövdesiz 401/403'ü
            // "/Error?httpStatusCode=401" yönlendirmesine (302) çeviriyordu; API durum kodunu olduğu gibi döner.
            app.UseWhen(ctx => !ApiYolu(ctx.Request.Path), errorApp => errorApp.UseErrorPage());

            // Swagger koruması: çerezdeki token'ı Authorization başlığına çevirdiği için
            // UseAuthentication'dan ÖNCE olmak zorunda.
            app.UseJwtCookieAuth();
        }

        app.UseRouting();
        app.MapAbpStaticAssets();
        app.UseAbpStudioLink();
        app.UseAbpSecurityHeaders();
        app.UseCors();
        // /connect/token isteğini OpenIddict UseAuthentication içinde yanıtlayıp bitirir;
        // bu yüzden token ucunun sınırı (IP bazlı) kimlik doğrulamadan ÖNCE uygulanır.
        app.UseWhen(ctx => TokenYolu(ctx.Request.Path), tokenApp => tokenApp.UseRateLimiter());

        app.UseAuthentication();
        app.UseAbpOpenIddictValidation();

        // Kimlik doğrulamadan SONRA: firma (client_id) bilgisi ancak token çözülünce belli olur.
        app.UseWhen(ctx => !TokenYolu(ctx.Request.Path), apiApp => apiApp.UseRateLimiter());

        if (MultiTenancyConsts.IsEnabled)
        {
            app.UseMultiTenancy();
        }

        app.UseUnitOfWork();
        app.UseDynamicClaims();
        app.UseAuthorization();

        app.UseSwagger();
        app.UseAbpSwaggerUI(options =>
        {
            options.SwaggerEndpoint("/swagger/v1/swagger.json", "NextB1Entegrasyon_UK API");

            var configuration = context.ServiceProvider.GetRequiredService<IConfiguration>();
            options.OAuthClientId(configuration["AuthServer:SwaggerClientId"]);
        });
        app.UseAuditing();
        app.UseAbpSerilogEnrichers();
        app.UseConfiguredEndpoints();
    }
}
