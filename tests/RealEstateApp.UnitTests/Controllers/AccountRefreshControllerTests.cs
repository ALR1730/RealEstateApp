using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Security.Claims;
using System.Text.Json;
using System.Threading.Tasks;
using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Infrastructure;
using Microsoft.Net.Http.Headers;
using Moq;
using RealEstateApp.Core.Application.DTOs.Account;
using RealEstateApp.Core.Application.Interfaces.Services;
using RealEstateApp.Core.Domain.Enums;
using RealEstateApp.Presentation.WebApi.Controllers.v1;
using Xunit;

namespace RealEstateApp.UnitTests.Controllers
{
    /// <summary>
    /// Pruebas TDD (Fase Red) para endpoints y manejo de cookies HttpOnly
    /// de Refresh Token Rotation en AccountController y AuthenticationResponse.
    /// </summary>
    public class AccountRefreshControllerTests
    {
        private readonly Mock<IAccountService> _accountServiceMock;
        private readonly Mock<IUserActivityService> _userActivityServiceMock;

        public AccountRefreshControllerTests()
        {
            _accountServiceMock = new Mock<IAccountService>();
            _userActivityServiceMock = new Mock<IUserActivityService>();
        }

        private AccountController CreateControllerWithHttpContext(
            string? refreshCookie = null,
            string? authenticatedUserId = null)
        {
            var httpContext = new DefaultHttpContext();
            httpContext.Request.Scheme = "https";
            httpContext.Request.IsHttps = true;
            httpContext.Request.Host = new HostString("api.realestateapp.test");

            if (!string.IsNullOrEmpty(refreshCookie))
            {
                httpContext.Request.Headers.Cookie =
                    $"{AccountController.RefreshTokenCookieName}={refreshCookie}";
            }

            if (!string.IsNullOrEmpty(authenticatedUserId))
            {
                var identity = new ClaimsIdentity(
                    new[] { new Claim(ClaimTypes.NameIdentifier, authenticatedUserId) },
                    "TestAuth");
                httpContext.User = new ClaimsPrincipal(identity);
            }

            return new AccountController(_accountServiceMock.Object, _userActivityServiceMock.Object)
            {
                ControllerContext = new ControllerContext
                {
                    HttpContext = httpContext
                }
            };
        }

        private static IList<SetCookieHeaderValue> ParseSetCookies(HttpContext httpContext)
        {
            var values = httpContext.Response.Headers.SetCookie;
            if (values.Count == 0)
            {
                return Array.Empty<SetCookieHeaderValue>();
            }

            return SetCookieHeaderValue.ParseList(values.OfType<string>().ToArray());
        }

        [Fact]
        public void RefreshTokenCookieName_ShouldBeExpectedConstant()
        {
            AccountController.RefreshTokenCookieName.Should().Be("realestate_refresh_token");
        }

        [Fact]
        public void AuthenticationResponse_JsonSerialization_ShouldIgnoreRefreshTokenInternalProperties()
        {
            // Arrange
            var response = new AuthenticationResponse
            {
                Id = "user-1",
                UserName = "agent1",
                Email = "agent1@realestate.test",
                Roles = new List<string> { Roles.Agent.ToString() },
                IsVerified = true,
                HasError = false,
                JWToken = "public-access-jwt",
                RefreshToken = "secret-refresh-token-must-never-serialize",
                RefreshTokenExpiresAt = DateTime.UtcNow.AddDays(7),
                RefreshTokenReuseDetected = true
            };

            // Act
            var jsonDefault = JsonSerializer.Serialize(response);
            var jsonCamelCase = JsonSerializer.Serialize(response, new JsonSerializerOptions
            {
                PropertyNamingPolicy = JsonNamingPolicy.CamelCase
            });

            // Assert
            foreach (var json in new[] { jsonDefault, jsonCamelCase })
            {
                json.Should().Contain("public-access-jwt");
                json.Should().NotContain("secret-refresh-token-must-never-serialize");
                json.Should().NotContain("RefreshToken");
                json.Should().NotContain("refreshToken");
                json.Should().NotContain("RefreshTokenExpiresAt");
                json.Should().NotContain("refreshTokenExpiresAt");
                json.Should().NotContain("RefreshTokenReuseDetected");
                json.Should().NotContain("refreshTokenReuseDetected");
            }
        }

        [Fact]
        public void AccountController_RefreshAndRevokeActions_ShouldExposeExpectedPostRoutes()
        {
            // Arrange
            var refreshMethod = typeof(AccountController).GetMethod(nameof(AccountController.RefreshAsync));
            var revokeMethod = typeof(AccountController).GetMethod(nameof(AccountController.RevokeAsync));

            // Assert
            refreshMethod.Should().NotBeNull();
            var refreshPost = refreshMethod!.GetCustomAttribute<HttpPostAttribute>();
            refreshPost.Should().NotBeNull();
            refreshPost!.Template.Should().Be("refresh");

            revokeMethod.Should().NotBeNull();
            var revokePost = revokeMethod!.GetCustomAttribute<HttpPostAttribute>();
            revokePost.Should().NotBeNull();
            revokePost!.Template.Should().Be("revoke");
        }

        [Fact]
        public async Task AuthenticateAsync_ValidCredentialsWithHttpContext_ShouldSetHttpOnlyCookieAndReturnOk()
        {
            // Arrange
            var controller = CreateControllerWithHttpContext();
            var request = new AuthenticationRequest { Email = "agent@realestate.test", Password = "Password123!" };
            var authResponse = new AuthenticationResponse
            {
                Id = "agent-1",
                Email = request.Email,
                UserName = "agent",
                Roles = new List<string> { Roles.Agent.ToString() },
                IsVerified = true,
                HasError = false,
                JWToken = "short-lived-jwt",
                RefreshToken = "opaque-refresh-token-rt1",
                RefreshTokenExpiresAt = DateTime.UtcNow.AddDays(7)
            };

            _accountServiceMock.Setup(s => s.AuthenticateAsync(request)).ReturnsAsync(authResponse);

            // Act
            var result = await controller.AuthenticateAsync(request);

            // Assert
            var okResult = result.Should().BeOfType<OkObjectResult>().Subject;
            okResult.Value.Should().BeEquivalentTo(authResponse);

            var cookies = ParseSetCookies(controller.HttpContext);
            var refreshCookie = cookies.Should()
                .ContainSingle(c => c.Name.Value == AccountController.RefreshTokenCookieName)
                .Subject;

            refreshCookie.Value.Value.Should().Be("opaque-refresh-token-rt1");
            refreshCookie.HttpOnly.Should().BeTrue();
        }

        [Fact]
        public async Task AuthenticateAsync_WithoutHttpContext_ShouldNotThrowAndReturnOk()
        {
            // Arrange
            var controller = new AccountController(_accountServiceMock.Object, _userActivityServiceMock.Object);
            var request = new AuthenticationRequest { Email = "agent@realestate.test", Password = "Password123!" };
            var authResponse = new AuthenticationResponse
            {
                Id = "agent-1",
                Email = request.Email,
                JWToken = "short-lived-jwt",
                RefreshToken = "opaque-refresh-token-rt1",
                RefreshTokenExpiresAt = DateTime.UtcNow.AddDays(7),
                HasError = false
            };

            _accountServiceMock.Setup(s => s.AuthenticateAsync(request)).ReturnsAsync(authResponse);

            // Act
            var result = await controller.AuthenticateAsync(request);

            // Assert
            result.Should().BeOfType<OkObjectResult>();
        }

        [Fact]
        public async Task AuthenticateAsync_InvalidCredentials_ShouldNotSetCookieAndReturnBadRequest()
        {
            // Arrange
            var controller = CreateControllerWithHttpContext();
            var request = new AuthenticationRequest { Email = "bad@realestate.test", Password = "wrong" };
            _accountServiceMock.Setup(s => s.AuthenticateAsync(request))
                .ReturnsAsync(new AuthenticationResponse { HasError = true, Error = "Credenciales inválidas" });

            // Act
            var result = await controller.AuthenticateAsync(request);

            // Assert
            result.Should().BeOfType<BadRequestObjectResult>();
            ParseSetCookies(controller.HttpContext).Should().BeEmpty();
        }

        [Fact]
        public async Task RefreshAsync_MissingCookie_ShouldDeleteCookieAndReturn401Unauthorized()
        {
            // Arrange
            var controller = CreateControllerWithHttpContext(refreshCookie: null);

            // Act
            var result = await controller.RefreshAsync();

            // Assert
            var statusResult = result.Should().BeAssignableTo<IStatusCodeActionResult>().Subject;
            statusResult.StatusCode.Should().Be(StatusCodes.Status401Unauthorized);

            _accountServiceMock.Verify(s => s.RefreshTokenAsync(It.IsAny<string>()), Times.Never);

            var cookies = ParseSetCookies(controller.HttpContext);
            var deletedCookie = cookies.Should()
                .ContainSingle(c => c.Name.Value == AccountController.RefreshTokenCookieName)
                .Subject;
            deletedCookie.Value.Value.Should().BeNullOrEmpty();
            deletedCookie.Expires.Should().NotBeNull();
            deletedCookie.Expires!.Value.Should().BeBefore(DateTimeOffset.UtcNow);
        }

        [Fact]
        public async Task RefreshAsync_InvalidOrReusedToken_ShouldDeleteCookieAndReturn401Unauthorized()
        {
            // Arrange
            const string staleCookie = "reused-rt1";
            var controller = CreateControllerWithHttpContext(refreshCookie: staleCookie);

            _accountServiceMock.Setup(s => s.RefreshTokenAsync(staleCookie))
                .ReturnsAsync(new AuthenticationResponse
                {
                    HasError = true,
                    Error = "Token revocado por reutilización.",
                    RefreshTokenReuseDetected = true
                });

            // Act
            var result = await controller.RefreshAsync();

            // Assert
            var statusResult = result.Should().BeAssignableTo<IStatusCodeActionResult>().Subject;
            statusResult.StatusCode.Should().Be(StatusCodes.Status401Unauthorized);

            var cookies = ParseSetCookies(controller.HttpContext);
            var deletedCookie = cookies.Should()
                .ContainSingle(c => c.Name.Value == AccountController.RefreshTokenCookieName)
                .Subject;
            deletedCookie.Value.Value.Should().BeNullOrEmpty();
            deletedCookie.Expires.Should().NotBeNull();
            deletedCookie.Expires!.Value.Should().BeBefore(DateTimeOffset.UtcNow);
        }

        [Fact]
        public async Task RefreshAsync_ValidCookie_ShouldRotateHttpOnlyCookieAndReturn200OkWithoutExposingRefreshTokenInJson()
        {
            // Arrange
            const string currentCookie = "valid-rt1";
            const string rotatedCookie = "rotated-rt2";
            var controller = CreateControllerWithHttpContext(refreshCookie: currentCookie);

            var rotatedResponse = new AuthenticationResponse
            {
                Id = "user-99",
                Email = "client@realestate.test",
                UserName = "client99",
                Roles = new List<string> { Roles.Client.ToString() },
                IsVerified = true,
                HasError = false,
                JWToken = "fresh-access-jwt-15m",
                RefreshToken = rotatedCookie,
                RefreshTokenExpiresAt = DateTime.UtcNow.AddDays(7)
            };

            _accountServiceMock.Setup(s => s.RefreshTokenAsync(currentCookie))
                .ReturnsAsync(rotatedResponse);

            // Act
            var result = await controller.RefreshAsync();

            // Assert
            var okResult = result.Should().BeOfType<OkObjectResult>().Subject;
            var payloadJson = JsonSerializer.Serialize(okResult.Value);
            payloadJson.Should().Contain("fresh-access-jwt-15m");
            payloadJson.Should().NotContain(rotatedCookie);

            var cookies = ParseSetCookies(controller.HttpContext);
            var updatedCookie = cookies.Should()
                .ContainSingle(c => c.Name.Value == AccountController.RefreshTokenCookieName)
                .Subject;
            updatedCookie.Value.Value.Should().Be(rotatedCookie);
            updatedCookie.HttpOnly.Should().BeTrue();
        }

        [Fact]
        public async Task RevokeAsync_WithCookieAndUser_ShouldRevokeTokensDeleteCookieAndReturn200Ok()
        {
            // Arrange
            const string rawCookie = "active-rt1";
            const string userId = "user-42";
            var controller = CreateControllerWithHttpContext(
                refreshCookie: rawCookie,
                authenticatedUserId: userId);

            _accountServiceMock.Setup(s => s.RevokeRefreshTokenAsync(rawCookie, userId))
                .ReturnsAsync(true);

            // Act
            var result = await controller.RevokeAsync();

            // Assert
            var statusResult = result.Should().BeAssignableTo<IStatusCodeActionResult>().Subject;
            statusResult.StatusCode.Should().Be(StatusCodes.Status200OK);

            _accountServiceMock.Verify(s => s.RevokeRefreshTokenAsync(rawCookie, userId), Times.Once);

            var cookies = ParseSetCookies(controller.HttpContext);
            var deletedCookie = cookies.Should()
                .ContainSingle(c => c.Name.Value == AccountController.RefreshTokenCookieName)
                .Subject;
            deletedCookie.Value.Value.Should().BeNullOrEmpty();
            deletedCookie.Expires.Should().NotBeNull();
            deletedCookie.Expires!.Value.Should().BeBefore(DateTimeOffset.UtcNow);
        }

        [Fact]
        public async Task RevokeAsync_WithoutCookieAndWithAuthenticatedUser_ShouldRevokeByUserIdAndClearCookie()
        {
            // Arrange
            const string userId = "user-77";
            var controller = CreateControllerWithHttpContext(
                refreshCookie: null,
                authenticatedUserId: userId);

            _accountServiceMock.Setup(s => s.RevokeRefreshTokenAsync(It.Is<string>(t => string.IsNullOrEmpty(t)), userId))
                .ReturnsAsync(true);

            // Act
            var result = await controller.RevokeAsync();

            // Assert
            var statusResult = result.Should().BeAssignableTo<IStatusCodeActionResult>().Subject;
            statusResult.StatusCode.Should().Be(StatusCodes.Status200OK);

            _accountServiceMock.Verify(
                s => s.RevokeRefreshTokenAsync(It.Is<string>(t => string.IsNullOrEmpty(t)), userId),
                Times.Once);

            var cookies = ParseSetCookies(controller.HttpContext);
            cookies.Should().ContainSingle(c =>
                c.Name.Value == AccountController.RefreshTokenCookieName &&
                string.IsNullOrEmpty(c.Value.Value));
        }
    }
}
