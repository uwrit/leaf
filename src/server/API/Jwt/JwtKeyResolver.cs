// Copyright (c) 2022, UW Medicine Research IT, University of Washington
// Developed by Nic Dobbins and Cliff Spital, CRIO Sean Mooney
// This Source Code Form is subject to the terms of the Mozilla Public
// License, v. 2.0. If a copy of the MPL was not distributed with this
// file, You can obtain one at http://mozilla.org/MPL/2.0/.
using System;
using System.Linq;
using System.IdentityModel.Tokens.Jwt;
using Microsoft.IdentityModel.Tokens;
using System.Collections.Generic;
using Model.Network;
using Model.Options;
using Services.Network;
using Microsoft.Extensions.Logging;
using System.Security.Cryptography.X509Certificates;
using Microsoft.Extensions.Options;

namespace API.Jwt
{
    public class JwtKeyResolver : IJwtKeyResolver
    {
        readonly JwtVerifyingOptions jwtOpts;
        readonly INetworkInterrogatorCacheReader cache;
        readonly NetworkEndpointConcurrentQueueSet refresh;
        readonly ILogger<JwtKeyResolver> log;

        public JwtKeyResolver(
            IOptions<JwtVerifyingOptions> options,
            INetworkInterrogatorCacheReader cache,
            NetworkEndpointConcurrentQueueSet refresh,
            ILogger<JwtKeyResolver> logger)
        {
            jwtOpts = options.Value;
            this.cache = cache;
            this.refresh = refresh;
            log = logger;
        }

        public IEnumerable<SecurityKey> ResolveKey(
            string token,
            SecurityToken securityToken,
            string kid,
            TokenValidationParameters validationParameters)
        {
            if (!TokenIsValid(token, kid, securityToken))
            {
                return null;
            }

            if (kid == jwtOpts.KeyId && securityToken.Issuer == jwtOpts.Issuer)
            {
                return new SecurityKey[] { new X509SecurityKey(X509CertificateLoader.LoadCertificate(jwtOpts.Certificate)) };
            }
            var ne = cache.GetInterrogatorOrDefault(securityToken.Issuer);
            if (ne == null)
            {
                log.LogWarning("Rejected JWT: its issuer is not this node or a known interrogator, or it was signed with another key. Issuer:{Issuer} KeyId:{KeyId}", securityToken.Issuer, kid);
                return null;
            }

            if (ne.KeyId == kid)
            {
                return new SecurityKey[] { new X509SecurityKey(X509CertificateLoader.LoadCertificate(ne.Certificate)) };
            }

            // The partner may have a new signing key: BackgroundCertificateSynchronizer fetches its certificate.
            if (refresh.TryEnqueue(ne))
            {
                log.LogInformation("JWT signed with an unknown key for an interrogator. Queued its certificate for refresh. Issuer:{Issuer} KeyId:{KeyId}", ne.Issuer, kid);
            }
            return null;
        }

        bool TokenIsValid(string token, string kid, SecurityToken secToken)
        {
            var iss = secToken?.Issuer ?? "";
            var ok = kid != null && !string.IsNullOrEmpty(iss);
            if (!ok)
            {
                log.LogInformation("Received malformed JWT");
            }

            return ok;
        }
    }
}
