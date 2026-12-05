using System.Net;
using GZCTF.Models.Internal;
using GZCTF.Services.Sso;
using Microsoft.Extensions.Options;

namespace GZCTF.Extensions.Startup;

internal static class SsoExtension
{
    extension(IServiceCollection services)
    {
        /// <summary>
        /// Registers the comMonitor SSO exchange client and account services.
        /// </summary>
        internal void AddSsoServices(IConfiguration configuration)
        {
            services.AddHttpClient(SsoExchangeClient.HttpClientName, (provider, client) =>
                {
                    var config = provider.GetRequiredService<IOptionsSnapshot<SsoConfig>>().Value;
                    client.Timeout = TimeSpan.FromSeconds(config.ExchangeTimeoutSeconds);
                })
                .ConfigurePrimaryHttpMessageHandler(provider =>
                {
                    var config = provider.GetRequiredService<IOptionsSnapshot<SsoConfig>>().Value;
                    var handler = new HttpClientHandler();

                    if (config.AllowInsecureTls)
                        handler.ServerCertificateCustomValidationCallback =
                            HttpClientHandler.DangerousAcceptAnyServerCertificateValidator;

                    return handler;
                });

            services.AddScoped<ISsoExchangeClient, SsoExchangeClient>();
            services.AddScoped<ISsoAccountService, SsoAccountService>();
            services.AddScoped<ISsoEntryTicketService, SsoEntryTicketService>();
        }
    }

    extension(IServiceProvider services)
    {
        /// <summary>
        /// Whether local password login should be refused for the given user.
        /// </summary>
        internal bool IsLocalLoginBlocked(Role? role)
        {
            var global = services.GetRequiredService<IOptionsSnapshot<GlobalConfig>>().Value;

            // Emergency override: keep an administrator able to sign in when comMonitor
            // is unavailable. Read from configuration, never from the database.
            var emergency = services.GetRequiredService<IConfiguration>()
                .GetValue<bool>("GZCTF_ALLOW_LOCAL_ADMIN_LOGIN")
                || services.GetRequiredService<IConfiguration>()
                    .GetValue<bool>("ALLOW_LOCAL_ADMIN_LOGIN");

            if (role == Role.Admin)
                return global.DisableAdminLocalLogin && !emergency;

            return global.SsoOnlyLogin || !global.LocalLoginEnabled;
        }
    }
}
