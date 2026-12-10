// Copyright (c) 2022, UW Medicine Research IT, University of Washington
// Developed by Nic Dobbins and Cliff Spital, CRIO Sean Mooney
// This Source Code Form is subject to the terms of the Mozilla Public
// License, v. 2.0. If a copy of the MPL was not distributed with this
// file, You can obtain one at http://mozilla.org/MPL/2.0/.
using System.IdentityModel.Tokens.Jwt;
using System.Linq;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using Model.Authorization;
using Model.Network;
using Model.Options;
using API.Jwt;
using AspNetAuthorizationOptions = Microsoft.AspNetCore.Authorization.AuthorizationOptions;

namespace API.Options
{
    public static partial class StartupExtensions
    {
        public static IServiceCollection ConfigureIdentityAccess(this IServiceCollection services)
        {
            services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer();

            // Configured from the app's own services, not a second service provider built here, so the
            // key resolver shares the endpoint cache and refresh queue that BackgroundCertificateSynchronizer
            // keeps up to date. A partner's new signing key is then picked up without a restart.
            services.AddOptions<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme)
                .Configure<IOptions<JwtVerifyingOptions>, INetworkInterrogatorCacheReader, IJwtKeyResolver>((opts, jwt, cache, resolver) =>
                {
                    var issuers = cache.Interrogators().Select(ne => ne.Issuer).ToList();
                    issuers.Add(jwt.Value.Issuer);

                    // Tokens are validated by ASP.NET Core's default JsonWebTokenHandler. Tests/JwtValidationTests
                    // checks that tokens from earlier Leaf releases and partner nodes read the same as before.
                    opts.TokenValidationParameters = new TokenValidationParameters
                    {
                        RequireExpirationTime = true,
                        RequireSignedTokens = true,
                        ValidateLifetime = true,
                        ValidIssuers = issuers,
                        ValidateIssuer = true,
                        ValidAudiences = issuers,
                        ValidateAudience = true,
                        IssuerSigningKeyResolver = resolver.ResolveKey
                    };
                });

            services.AddAuthorization();
            services.AddOptions<AspNetAuthorizationOptions>()
                .Configure<IOptions<JwtVerifyingOptions>>((opts, jwt) => AddPolicies(opts, jwt.Value.Issuer));

            return services;
        }

        static void AddPolicies(AspNetAuthorizationOptions opts, string issuer)
        {
            opts.AddPolicy(Role.Admin, policy =>
            {
                policy.RequireAuthenticatedUser();
                policy.RequireRole(Role.Admin);
                policy.RequireClaim(JwtRegisteredClaimNames.Iss, issuer);
            });

            opts.AddPolicy(Role.Super, policy =>
            {
                policy.RequireAuthenticatedUser();
                policy.RequireRole(Role.Super);
                policy.RequireClaim(JwtRegisteredClaimNames.Iss, issuer);
            });

            opts.AddPolicy(Access.Institutional, policy =>
            {
                policy.RequireAuthenticatedUser();
                policy.RequireClaim(JwtRegisteredClaimNames.Iss, issuer);
            });

            opts.AddPolicy(TokenType.Access, policy =>
            {
                policy.RequireAuthenticatedUser();
                policy.RequireClaim(TokenType.Key, TokenType.Access);
            });

            opts.AddPolicy(TokenType.Id, policy =>
            {
                policy.RequireAuthenticatedUser();
                policy.RequireClaim(TokenType.Key, TokenType.Id);
            });

            opts.AddPolicy(TokenType.Api, policy =>
            {
                policy.RequireAuthenticatedUser();
                policy.RequireClaim(TokenType.Key, TokenType.Api);
            });
        }
    }
}
