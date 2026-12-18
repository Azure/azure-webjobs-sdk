// Copyright (c) .NET Foundation. All rights reserved.
// Licensed under the MIT License. See License.txt in the project root for license information.

using Azure.Core;
using System;
using System.Collections.Generic;
using System.Security.Authentication;
using System.Threading;
using System.Threading.Tasks;
using Moq;
using Xunit;

namespace Microsoft.Azure.WebJobs.Logging.ApplicationInsights.Tests
{
    public class TokenCredentialOptionsTests
    {
        [Theory]
        [InlineData("InstrumentationKey=somekey;AADAudience=https://monitor.example", "https://monitor.example/.default")]
        [InlineData(" aadAudience = https://monitor.example/ ;InstrumentationKey=somekey", "https://monitor.example//.default")]
        public async Task AudienceCredential_ChangesOnlyScope(string connectionString, string expectedScope)
        {
            using var cancellationSource = new CancellationTokenSource();
            var cancellationToken = cancellationSource.Token;
            var request = new TokenRequestContext(new[] { "https://monitor.azure.com//.default" }, "request-id", "claims", "tenant", isCaeEnabled: true);
            var token = new AccessToken("test-token", DateTimeOffset.UtcNow.AddMinutes(5));
            var innerCredential = new Mock<TokenCredential>(MockBehavior.Strict);
            innerCredential.Setup(c => c.GetToken(It.Is<TokenRequestContext>(r => Matches(r, request, expectedScope)), cancellationToken)).Returns(token);
            innerCredential.Setup(c => c.GetTokenAsync(It.Is<TokenRequestContext>(r => Matches(r, request, expectedScope)), cancellationToken)).Returns(new ValueTask<AccessToken>(token));

            var credential = AudienceTokenCredential.ForConnectionString(innerCredential.Object, connectionString);

            Assert.Equal(token, credential.GetToken(request, cancellationToken));
            Assert.Equal(token, await credential.GetTokenAsync(request, cancellationToken));
        }

        [Theory]
        [InlineData(null)]
        [InlineData("InstrumentationKey=somekey;NotAADAudience=https://monitor.example")]
        [InlineData("InstrumentationKey=somekey;AADAudience=  ")]
        public void AudienceCredential_LeavesCredentialUnchangedWithoutAudience(string connectionString)
        {
            var credential = Mock.Of<TokenCredential>();

            Assert.Same(credential, AudienceTokenCredential.ForConnectionString(credential, connectionString));
        }

        private static bool Matches(TokenRequestContext actual, TokenRequestContext original, string expectedScope)
        {
            return actual.Scopes.Length == 1
                && actual.Scopes[0] == expectedScope
                && actual.ParentRequestId == original.ParentRequestId
                && actual.Claims == original.Claims
                && actual.TenantId == original.TenantId
                && actual.IsCaeEnabled == original.IsCaeEnabled;
        }

        [Fact]
        public void TestCreateTokenCredential()
        {
            var options = TokenCredentialOptions.ParseAuthenticationString($"Authorization=AAD;ClientId={Guid.NewGuid()}");
            var credential = options.CreateTokenCredential();
            Assert.NotNull(credential);
        }

        [Fact]
        public void TestParseAuthenticationString()
        {
            var clientId = Guid.NewGuid().ToString();
            var options = TokenCredentialOptions.ParseAuthenticationString($"Authorization=AAD;ClientId={clientId}");
            Assert.Equal(clientId, options.ClientId);
        }

        [Fact]
        public void TestParseAuthenticationStringWithEmptyValue()
        {
            var clientId = Guid.NewGuid().ToString();
            ArgumentNullException argumentNullException = Assert.Throws<ArgumentNullException>(()=> TokenCredentialOptions.ParseAuthenticationString(""));
            Assert.Equal("applicationInsightsAuthenticationString", argumentNullException.ParamName);
        }

        [Fact]
        public void TestParseAuthenticationStringWithInvalidAuthorization()
        {
            var clientId = Guid.NewGuid().ToString();
            InvalidCredentialException argumentNullException = Assert.Throws<InvalidCredentialException>(() => TokenCredentialOptions.ParseAuthenticationString($"Authorization=AAD1"));
            Assert.Equal("Credential supplied is not valid for the authorization mechanism being used in ApplicationInsights.", argumentNullException.Message);
        }

        [Fact]
        public void TestParseAuthenticationStringWithNoAuthorization()
        {
            var clientId = Guid.NewGuid().ToString();
            InvalidCredentialException argumentNullException = Assert.Throws<InvalidCredentialException>(() => TokenCredentialOptions.ParseAuthenticationString($"Auth123=AAD"));
            Assert.Equal("Authorization key is missing in the authentication string for ApplicationInsights.", argumentNullException.Message);
        }

        [Fact]
        public void TestParseAuthenticationStringWithInvalidClientId()
        {
            var clientId = Guid.NewGuid().ToString();
            FormatException argumentNullException = Assert.ThrowsAny<FormatException>(() => TokenCredentialOptions.ParseAuthenticationString($"Authorization=AAD;ClientId=123"));
            Assert.Equal("The Application Insights AuthenticationString ClientId is not a valid GUID.", argumentNullException.Message);
        }

        [Fact]
        public void TestParseAuthenticationStringWithEmptyToken()
        {
            var clientId = Guid.NewGuid().ToString();
            var options = TokenCredentialOptions.ParseAuthenticationString($"Authorization=AAD;;ClientId={clientId}");
            Assert.Equal(clientId, options.ClientId);
        }

        [Fact]
        public void TestParseAuthenticationStringWithDuplicateKeys()
        {
            var options = TokenCredentialOptions.ParseAuthenticationString("Authorization=AAD;Authorization=AAD;");
            Assert.Null(options.ClientId);
        }

        [Fact]
        public void TestParseAuthenticationStringWithCase()
        {
            var clientId = Guid.NewGuid().ToString();
            var options = TokenCredentialOptions.ParseAuthenticationString($"authoRization=AAD ;; ClIentId = {clientId} ");
            Assert.Equal(clientId, options.ClientId);
        }

        [Fact]
        public void TestParseAuthenticationStringWithWhiteSpace()
        {
            var clientId = Guid.NewGuid().ToString();
            var options = TokenCredentialOptions.ParseAuthenticationString($"Authorization=AAD; ClientId={clientId} ");            
            Assert.Equal(clientId, options.ClientId);
        }
    }
}