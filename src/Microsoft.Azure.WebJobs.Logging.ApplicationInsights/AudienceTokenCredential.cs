// Copyright (c) .NET Foundation. All rights reserved.
// Licensed under the MIT License. See License.txt in the project root for license information.

using System;
using System.Threading;
using System.Threading.Tasks;
using Azure.Core;

namespace Microsoft.Azure.WebJobs.Logging.ApplicationInsights
{
    internal sealed class AudienceTokenCredential : TokenCredential
    {
        private readonly TokenCredential _credential;
        private readonly string[] _scopes;

        private AudienceTokenCredential(TokenCredential credential, string audience)
        {
            _credential = credential;
            _scopes = new[] { audience + "/.default" };
        }

        internal static TokenCredential ForConnectionString(TokenCredential credential, string connectionString)
        {
            if (connectionString != null)
            {
                foreach (string entry in connectionString.Split(';'))
                {
                    int separator = entry.IndexOf('=');
                    if (separator >= 0 && string.Equals(entry.Substring(0, separator).Trim(), "AADAudience", StringComparison.OrdinalIgnoreCase))
                    {
                        string audience = entry.Substring(separator + 1).Trim();
                        return audience.Length == 0 ? credential : new AudienceTokenCredential(credential, audience);
                    }
                }
            }

            return credential;
        }

        public override AccessToken GetToken(TokenRequestContext requestContext, CancellationToken cancellationToken)
        {
            return _credential.GetToken(WithAudience(requestContext), cancellationToken);
        }

        public override ValueTask<AccessToken> GetTokenAsync(TokenRequestContext requestContext, CancellationToken cancellationToken)
        {
            return _credential.GetTokenAsync(WithAudience(requestContext), cancellationToken);
        }

        private TokenRequestContext WithAudience(TokenRequestContext requestContext)
        {
            return new TokenRequestContext(
                scopes: _scopes,
                parentRequestId: requestContext.ParentRequestId,
                claims: requestContext.Claims,
                tenantId: requestContext.TenantId,
                isCaeEnabled: requestContext.IsCaeEnabled);
        }
    }
}
