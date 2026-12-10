// Copyright (c) 2026, UW Medicine Research IT, University of Washington
// Developed by Nic Dobbins and Cliff Spital, CRIO Sean Mooney
// This Source Code Form is subject to the terms of the Mozilla Public
// License, v. 2.0. If a copy of the MPL was not distributed with this
// file, You can obtain one at http://mozilla.org/MPL/2.0/.
using System;
using System.IO;
using System.Linq;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using API.Authentication;
using API.Authorization;
using API.Jwt;
using API.Options;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Tokens;
using Model.Authentication;
using Model.Authorization;
using Model.Network;
using Model.Options;
using Tests.Util;
using Xunit;
using MsOptions = Microsoft.Extensions.Options.Options;

namespace Tests
{
    /// <summary>
    /// Sends tokens through the API's JWT bearer setup (ConfigureIdentityAccess) and records what the app
    /// sees afterwards in Snapshots/Jwt.*.txt: the claims, the authorization policy decisions and
    /// HttpUserContext. Covers tokens made by JwtProvider, chained the way the UI uses them (id token,
    /// then an access token built from the validated id token, then a refreshed access token); tokens
    /// from a partner node; tokens written by earlier Leaf releases; and tokens that must be rejected.
    /// </summary>
    public class JwtValidationTests
    {
        const string LocalIssuer = "urn:leaf:iss:local.test";
        const string PartnerIssuer = "urn:leaf:iss:partner.test";
        const string AttestationNonce = "5f0c1e9a-3b7d-4c2e-9a41-7d2b8e6f0a13";

        const RoleMask AllRoles = RoleMask.User | RoleMask.Admin | RoleMask.Super | RoleMask.Identified | RoleMask.Federated;

        static readonly string[] Policies =
        {
            Role.Admin, Role.Super, Access.Institutional, TokenType.Id, TokenType.Access, TokenType.Api
        };

        /// <summary>
        /// A Leaf node's key pair, set up the way ConfigureJwtOptions reads it from leaf.pfx and cert.pem.
        /// </summary>
        class Node
        {
            public JwtSigningOptions Signing { get; init; }
            public JwtVerifyingOptions Verifying { get; init; }

            public NetworkEndpoint AsEndpoint(bool isInterrogator = true) => new NetworkEndpoint
            {
                Name = Verifying.Issuer,
                Issuer = Verifying.Issuer,
                KeyId = Verifying.KeyId,
                Certificate = Verifying.Certificate,
                Address = new Uri("https://leaf.partner.test"),
                IsInterrogator = isInterrogator,
                IsResponder = true
            };
        }

        static Node NewNode(string issuer)
        {
            using var rsa = RSA.Create(2048);
            var request = new CertificateRequest($"CN={issuer}", rsa, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
            using var cert = request.CreateSelfSigned(DateTimeOffset.UtcNow.AddDays(-1), DateTimeOffset.UtcNow.AddDays(1));
            var password = Guid.NewGuid().ToString();
            var pem = Encoding.ASCII.GetBytes(cert.ExportCertificatePem());

            return new Node
            {
                Signing = new JwtSigningOptions
                {
                    Issuer = issuer,
                    Secret = cert.Export(X509ContentType.Pkcs12, password),
                    Password = password
                },
                Verifying = new JwtVerifyingOptions
                {
                    Issuer = issuer,
                    Certificate = pem,
                    KeyId = new X509SecurityKey(cert).KeyId
                }
            };
        }

        class StubIdentityProvider : IFederatedIdentityProvider
        {
            public IScopedIdentity GetIdentity(HttpContext context) => new SAML2ScopedIdentity("alice@uw.test");
        }

        class StubEntitlementProvider : IFederatedEntitlementProvider
        {
            readonly Entitlement entitlement;
            public StubEntitlementProvider(Entitlement entitlement) { this.entitlement = entitlement; }
            public Entitlement GetEntitlement(HttpContext context, IScopedIdentity identity) => entitlement;
        }

        class NoLoginSaver : ILoginSaver
        {
            public Task SaveLogin(LoginEvent e) => Task.CompletedTask;
        }

        class Accessor : IHttpContextAccessor
        {
            public HttpContext HttpContext { get; set; }
        }

        static JwtProvider Provider(Node node, RoleMask mask, params string[] groups) => new JwtProvider(
            MsOptions.Create(node.Signing),
            MsOptions.Create(new Model.Options.AuthenticationOptions { Mechanism = AuthenticationMechanism.Saml2, SessionTimeoutMinutes = 480 }),
            MsOptions.Create(new LeafVersionOptions { Version = new Version(3, 12, 0) }),
            new StubIdentityProvider(),
            new StubEntitlementProvider(new Entitlement { Mask = mask, Groups = groups }),
            new NoLoginSaver());

        /// <summary>
        /// The API's authentication and authorization services for a node that trusts the given partners.
        /// </summary>
        static ServiceProvider Api(Node node, params NetworkEndpoint[] partners)
        {
            var services = new ServiceCollection();
            services.AddLogging();
            services.AddSingleton(MsOptions.Create(node.Verifying));
            // Registered with a factory, as AddNetworkCache does (it loads the endpoints from LeafDB).
            services.AddSingleton<INetworkEndpointCache>(_ => new NetworkEndpointCache(partners));
            services.AddSingleton<INetworkInterrogatorCacheReader, NetworkInterrogatorCacheReader>();
            services.AddSingleton<NetworkEndpointConcurrentQueueSet>();
            services.AddTransient<IJwtKeyResolver, JwtKeyResolver>();
            services.ConfigureIdentityAccess();
            return services.BuildServiceProvider();
        }

        /// <summary>
        /// Authenticates one request. Each request gets its own scope, as in ASP.NET Core: authentication
        /// handlers are scoped and keep the first result they compute.
        /// </summary>
        static async Task<AuthenticateResult> Authenticate(ServiceProvider api, string token)
        {
            using var scope = api.CreateScope();
            var context = new DefaultHttpContext { RequestServices = scope.ServiceProvider };
            context.Request.Headers.Authorization = $"Bearer {token}";
            return await context.AuthenticateAsync(JwtBearerDefaults.AuthenticationScheme);
        }

        static async Task<ClaimsPrincipal> Validate(ServiceProvider api, string token)
        {
            var result = await Authenticate(api, token);
            Assert.True(result.Succeeded, result.Failure?.ToString());
            return result.Principal;
        }

        static HttpContext AsCaller(ClaimsPrincipal user) => new DefaultHttpContext { User = user };

        static readonly Regex Guids = new Regex("[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}");
        static readonly string[] Times = { "iat", "exp", "nbf" };

        static string Normal(string value) => Guids.Replace(value ?? "(null)", "<guid>");

        static string Try(Func<object> get)
        {
            try
            {
                var value = get();
                return value is string[] values ? $"[{string.Join(", ", values)}]" : Normal(value?.ToString());
            }
            catch (Exception ex)
            {
                return $"throws {ex.GetType().Name}";
            }
        }

        /// <summary>
        /// Everything the app reads from a validated token, with times and nonces replaced by placeholders.
        /// </summary>
        static async Task<string> Describe(IServiceProvider api, ClaimsPrincipal user)
        {
            var sb = new StringBuilder();
            var identity = (ClaimsIdentity)user.Identity;
            sb.AppendLine($"identity: {identity.AuthenticationType}, name {identity.Name}, authenticated {identity.IsAuthenticated}");
            sb.AppendLine($"  name claim {identity.NameClaimType}");
            sb.AppendLine($"  role claim {identity.RoleClaimType}");

            sb.AppendLine("claims:");
            foreach (var c in user.Claims)
            {
                var value = Times.Contains(c.Type) && long.TryParse(c.Value, out _) ? "<time>" : Normal(c.Value);
                sb.AppendLine($"  {c.Type} = {value} ({c.ValueType}; {c.Issuer}; {c.OriginalIssuer})");
            }

            var authz = api.GetRequiredService<IAuthorizationService>();
            sb.AppendLine("policies:");
            foreach (var policy in Policies)
            {
                var allowed = (await authz.AuthorizeAsync(user, policy)).Succeeded;
                sb.AppendLine($"  {policy}: {(allowed ? "allowed" : "denied")}");
            }

            var ctx = new HttpUserContext(new Accessor { HttpContext = AsCaller(user) }, api.GetRequiredService<Microsoft.Extensions.Options.IOptions<JwtVerifyingOptions>>());
            sb.AppendLine("user context:");
            sb.AppendLine($"  Identity: {Try(() => ctx.Identity)}");
            sb.AppendLine($"  Issuer: {Try(() => ctx.Issuer)}");
            sb.AppendLine($"  UUID: {Try(() => ctx.UUID)}");
            sb.AppendLine($"  IsInstitutional: {Try(() => ctx.IsInstitutional)}");
            sb.AppendLine($"  IsAdmin: {Try(() => ctx.IsAdmin)}");
            sb.AppendLine($"  IsQuarantined: {Try(() => ctx.IsQuarantined)}");
            sb.AppendLine($"  Roles: {Try(() => ctx.Roles)}");
            sb.AppendLine($"  Groups: {Try(() => ctx.Groups)}");
            sb.AppendLine($"  IdNonce: {Try(() => ctx.IdNonce)}");
            sb.AppendLine($"  SessionType: {Try(() => ctx.SessionType)}");
            sb.AppendLine($"  SessionNonce: {Try(() => ctx.SessionNonce)}");
            sb.AppendLine($"  Identified: {Try(() => ctx.Identified)}");
            sb.AppendLine($"  AuthenticationMechanism: {Try(() => ctx.AuthenticationMechanism)}");
            return sb.ToString().TrimEnd();
        }

        static async Task<string> Outcome(ServiceProvider api, string token)
        {
            var result = await Authenticate(api, token);
            return result.Succeeded ? "accepted" : $"rejected, {result.Failure?.GetType().Name}";
        }

        static Attestation Research => new Attestation { SessionType = SessionType.Research, IsIdentified = true, Nonce = AttestationNonce };

        [Fact]
        public async Task Id_access_and_refreshed_tokens()
        {
            var local = NewNode(LocalIssuer);
            using var api = Api(local);
            var jwt = Provider(local, AllRoles, "researchers", "admins");

            var id = await Validate(api, await jwt.IdToken(new DefaultHttpContext()));
            Snapshot.Match("Jwt.IdToken", await Describe(api, id));

            var access = await Validate(api, jwt.AccessToken(AsCaller(id), Research));
            Snapshot.Match("Jwt.AccessToken", await Describe(api, access));

            var refreshed = await Validate(api, jwt.AccessToken(AsCaller(access)));
            Snapshot.Match("Jwt.RefreshedAccessToken", await Describe(api, refreshed));
        }

        [Fact]
        public async Task Tokens_for_a_user_without_roles_or_groups()
        {
            var local = NewNode(LocalIssuer);
            using var api = Api(local);
            var jwt = Provider(local, RoleMask.User);

            var id = await Validate(api, await jwt.IdToken(new DefaultHttpContext()));
            Snapshot.Match("Jwt.IdToken.NoRoles", await Describe(api, id));

            var qi = new Attestation { SessionType = SessionType.QualityImprovement, IsIdentified = true };
            var access = await Validate(api, jwt.AccessToken(AsCaller(id), qi));
            Snapshot.Match("Jwt.AccessToken.NoRoles.QualityImprovement", await Describe(api, access));
        }

        [Fact]
        public async Task Api_token()
        {
            var local = NewNode(LocalIssuer);
            using var api = Api(local);
            var token = await Validate(api, Provider(local, AllRoles).ApiToken());
            Snapshot.Match("Jwt.ApiToken", await Describe(api, token));
        }

        [Fact]
        public async Task Partner_access_token()
        {
            var local = NewNode(LocalIssuer);
            var partner = NewNode(PartnerIssuer);
            using var partnerApi = Api(partner);
            using var localApi = Api(local, partner.AsEndpoint());
            var jwt = Provider(partner, AllRoles, "researchers");

            var id = await Validate(partnerApi, await jwt.IdToken(new DefaultHttpContext()));
            var access = await Validate(localApi, jwt.AccessToken(AsCaller(id), Research));
            Snapshot.Match("Jwt.PartnerAccessToken", await Describe(localApi, access));
        }

        /// <summary>
        /// When a partner's token is signed with a key this node doesn't have, JwtKeyResolver queues the
        /// partner for BackgroundCertificateSynchronizer, which fetches the new certificate and puts the
        /// updated endpoint in the cache. The token should be accepted after that.
        /// </summary>
        [Fact]
        public async Task Partner_key_rotation()
        {
            var local = NewNode(LocalIssuer);
            var partner = NewNode(PartnerIssuer);
            var rotated = NewNode(PartnerIssuer);
            using var api = Api(local, partner.AsEndpoint());
            var token = Provider(rotated, AllRoles).ApiToken();
            var sb = new StringBuilder();

            sb.AppendLine($"before refresh: {await Outcome(api, token)}");

            var queued = api.GetRequiredService<NetworkEndpointConcurrentQueueSet>().Drain().Select(e => e.Issuer).ToArray();
            sb.AppendLine($"queued for refresh: {(queued.Any() ? string.Join(", ", queued) : "nothing")}");

            // What BackgroundCertificateSynchronizer does once it has the partner's new certificate.
            api.GetRequiredService<INetworkEndpointCache>().Put(rotated.AsEndpoint());
            sb.AppendLine($"after refresh: {await Outcome(api, token)}");

            Snapshot.Match("Jwt.PartnerKeyRotation", sb.ToString().TrimEnd());
        }

        [Fact]
        public async Task Rejections()
        {
            var local = NewNode(LocalIssuer);
            var partner = NewNode(PartnerIssuer);
            var stranger = NewNode("urn:leaf:iss:stranger.test");
            var sb = new StringBuilder();

            using var api = Api(local, partner.AsEndpoint());
            using var notInterrogator = Api(local, partner.AsEndpoint(isInterrogator: false));

            sb.AppendLine($"unknown issuer: {await Outcome(api, Provider(stranger, AllRoles).ApiToken())}");
            sb.AppendLine($"partner that is not an interrogator: {await Outcome(notInterrogator, Provider(partner, AllRoles).ApiToken())}");
            sb.AppendLine($"own issuer, other key: {await Outcome(api, Provider(NewNode(LocalIssuer), AllRoles).ApiToken())}");
            sb.AppendLine($"expired: {await Outcome(api, Provider(local, AllRoles).ApiToken(expireMinutes: -10))}");

            var parts = Provider(local, AllRoles).ApiToken().Split('.');
            var forged = Base64UrlEncoder.Encode($"{{\"token-type\":\"api-token\",\"iss\":\"{LocalIssuer}\",\"aud\":\"{LocalIssuer}\",\"exp\":2145830400}}");
            sb.AppendLine($"changed payload: {await Outcome(api, $"{parts[0]}.{forged}.{parts[2]}")}");
            sb.AppendLine($"unsigned: {await Outcome(api, $"{Base64UrlEncoder.Encode("{\"alg\":\"none\",\"typ\":\"JWT\"}")}.{parts[1]}.")}");
            sb.AppendLine($"not a token: {await Outcome(api, "not-a-token")}");

            Snapshot.Match("Jwt.Rejections", sb.ToString().TrimEnd());
        }

        class LegacyTokenFile
        {
            public string Issuer { get; set; }
            public string Certificate { get; set; }
            public LegacyTokenSet[] Tokens { get; set; }
        }

        class LegacyTokenSet
        {
            public string Library { get; set; }
            public string UsedBy { get; set; }
            public string Id { get; set; }
            public string Access { get; set; }
            public string Api { get; set; }
        }

        static readonly Lazy<LegacyTokenFile> legacy = new(() => JsonSerializer.Deserialize<LegacyTokenFile>(
            File.ReadAllText(Snapshot.ProjectFile("Fixtures", "LegacyLeafTokens.json")),
            new JsonSerializerOptions { PropertyNameCaseInsensitive = true }));

        static readonly Regex LeafVersionClaim = new Regex(@"(?m)^(  leaf-version = )\S+");

        /// <summary>
        /// Tokens written by earlier Leaf releases (see Fixtures/LegacyLeafTokens.json): by this node
        /// before an upgrade ("own"), or by a partner node that hasn't upgraded ("partner"). Every
        /// release's token must look the same to the app, apart from the leaf-version claim.
        /// </summary>
        [Theory]
        [InlineData("own", "id")]
        [InlineData("own", "access")]
        [InlineData("own", "api")]
        [InlineData("partner", "access")]
        [InlineData("partner", "api")]
        public async Task Tokens_from_earlier_releases(string whose, string kind)
        {
            var file = legacy.Value;
            var cert = X509Certificate2.CreateFromPem(file.Certificate);
            var writer = new Node
            {
                Verifying = new JwtVerifyingOptions
                {
                    Issuer = file.Issuer,
                    Certificate = Encoding.ASCII.GetBytes(file.Certificate),
                    KeyId = new X509SecurityKey(cert).KeyId
                }
            };
            using var api = whose == "own" ? Api(writer) : Api(NewNode(LocalIssuer), writer.AsEndpoint());

            string first = null;
            foreach (var set in file.Tokens)
            {
                var token = kind switch { "id" => set.Id, "access" => set.Access, _ => set.Api };
                var description = LeafVersionClaim.Replace(await Describe(api, await Validate(api, token)), "$1<leaf version>");
                first ??= description;
                Assert.True(first == description, $"System.IdentityModel.Tokens.Jwt {set.Library} token differs from {file.Tokens[0].Library}:\n{description}");
            }

            var libraries = string.Join(", ", file.Tokens.Select(t => t.Library));
            Snapshot.Match($"Jwt.EarlierReleases.{whose}.{kind}", $"same for tokens written by System.IdentityModel.Tokens.Jwt {libraries}\n{first}");
        }
    }
}
