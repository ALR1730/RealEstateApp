using System;
using System.IO;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using FluentAssertions;
using Microsoft.AspNetCore.Http;
using RealEstateApp.Presentation.WebApi.Middleware;
using Xunit;

namespace RealEstateApp.UnitTests.Middleware
{
    public class CorrelationIdMiddlewareTests
    {
        private static DefaultHttpContext CreateHttpContext(string path = "/api/v1/properties")
        {
            var httpContext = new DefaultHttpContext();
            httpContext.Response.Body = new MemoryStream();
            httpContext.Request.Path = path;
            return httpContext;
        }

        [Fact]
        public void Constantes_DebenTenerValoresEsperados()
        {
            // Assert
            CorrelationIdMiddleware.HeaderName.Should().Be("X-Correlation-Id");
            CorrelationIdMiddleware.MaxHeaderLength.Should().Be(64);
        }

        [Theory]
        [InlineData("req-12345")]
        [InlineData("abc.def_ghi-0123")]
        [InlineData("  corr-id-trimmed  ")]
        [InlineData("A1_b2.C3-d4")]
        public void ResolveCorrelationId_DebeAceptarYLimpiarHeaderValido_CuandoCumpleFormatoYLongitud(string incomingHeader)
        {
            // Act
            var result = CorrelationIdMiddleware.ResolveCorrelationId(incomingHeader);

            // Assert
            result.Should().Be(incomingHeader.Trim());
        }

        [Fact]
        public void ResolveCorrelationId_DebeAceptarHeaderDeLongitudExactaMaxima_CuandoTiene64CaracteresValidos()
        {
            // Arrange
            var maxLengthHeader = new string('a', CorrelationIdMiddleware.MaxHeaderLength);

            // Act
            var result = CorrelationIdMiddleware.ResolveCorrelationId(maxLengthHeader);

            // Assert
            result.Should().Be(maxLengthHeader);
            result.Length.Should().Be(64);
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("   ")]
        [InlineData("\t\r\n")]
        public void ResolveCorrelationId_DebeGenerarNuevoGuidHex_CuandoHeaderEsNuloOVacio(string? incomingHeader)
        {
            // Act
            var result = CorrelationIdMiddleware.ResolveCorrelationId(incomingHeader);

            // Assert
            result.Should().HaveLength(32);
            Regex.IsMatch(result, "^[0-9a-fA-F]{32}$").Should().BeTrue();
            Guid.TryParseExact(result, "N", out _).Should().BeTrue();
        }

        [Fact]
        public void ResolveCorrelationId_DebeGenerarNuevoGuidHex_CuandoHeaderExcedeLongitudMaxima()
        {
            // Arrange
            var oversizedHeader = new string('x', CorrelationIdMiddleware.MaxHeaderLength + 1);

            // Act
            var result = CorrelationIdMiddleware.ResolveCorrelationId(oversizedHeader);

            // Assert
            result.Should().NotBe(oversizedHeader);
            result.Should().HaveLength(32);
            Guid.TryParseExact(result, "N", out _).Should().BeTrue();
        }

        [Theory]
        [InlineData("corr\r\nX-Injected: evil")]
        [InlineData("corr\n{\"injected\":true}")]
        [InlineData("corr with spaces")]
        [InlineData("<script>alert(1)</script>")]
        [InlineData("id;DROP TABLE Users;--")]
        [InlineData("../../etc/passwd")]
        [InlineData("id$special@char")]
        [InlineData("id\0nullbyte")]
        public void ResolveCorrelationId_DebeRechazarInputsMaliciososYGenerarGuidSeguro_CuandoContieneCaracteresNoPermitidos(string maliciousHeader)
        {
            // Act
            var result = CorrelationIdMiddleware.ResolveCorrelationId(maliciousHeader);

            // Assert
            result.Should().NotBe(maliciousHeader);
            result.Should().HaveLength(32);
            Regex.IsMatch(result, "^[0-9a-fA-F]{32}$").Should().BeTrue();
            result.Should().NotContainAny("\r", "\n", " ", "<", ">", "/", "\\", ";", "\0");
        }

        [Fact]
        public void ResolveCorrelationId_DebeGenerarIdentificadoresDistintos_EnLlamadasConsecutivasSinHeader()
        {
            // Act
            var first = CorrelationIdMiddleware.ResolveCorrelationId(null);
            var second = CorrelationIdMiddleware.ResolveCorrelationId(null);

            // Assert
            first.Should().NotBe(second);
        }

        [Fact]
        public async Task InvokeAsync_DebePropagarCorrelationIdValidoEnTraceIdentifierYResponseHeader_CuandoVieneEnRequest()
        {
            // Arrange
            var httpContext = CreateHttpContext("/api/v1/offers");
            const string incomingId = "trace-client_001.abc";
            httpContext.Request.Headers[CorrelationIdMiddleware.HeaderName] = $"  {incomingId}  ";

            string? traceIdDuranteNext = null;
            string? responseHeaderDuranteNext = null;
            var nextInvoked = false;

            var middleware = new CorrelationIdMiddleware(next: ctx =>
            {
                nextInvoked = true;
                traceIdDuranteNext = ctx.TraceIdentifier;
                responseHeaderDuranteNext = ctx.Response.Headers[CorrelationIdMiddleware.HeaderName].ToString();
                return Task.CompletedTask;
            });

            // Act
            await middleware.InvokeAsync(httpContext);

            // Assert
            nextInvoked.Should().BeTrue();
            traceIdDuranteNext.Should().Be(incomingId);
            responseHeaderDuranteNext.Should().Be(incomingId);
            httpContext.TraceIdentifier.Should().Be(incomingId);
            httpContext.Response.Headers[CorrelationIdMiddleware.HeaderName].ToString().Should().Be(incomingId);
        }

        [Fact]
        public async Task InvokeAsync_DebeGenerarYAsignarCorrelationId_CuandoRequestNoIncluyeHeader()
        {
            // Arrange
            var httpContext = CreateHttpContext("/api/v1/properties");
            var nextInvoked = false;

            var middleware = new CorrelationIdMiddleware(next: _ =>
            {
                nextInvoked = true;
                return Task.CompletedTask;
            });

            // Act
            await middleware.InvokeAsync(httpContext);

            // Assert
            nextInvoked.Should().BeTrue();
            var correlationId = httpContext.TraceIdentifier;
            correlationId.Should().HaveLength(32);
            Guid.TryParseExact(correlationId, "N", out _).Should().BeTrue();
            httpContext.Response.Headers[CorrelationIdMiddleware.HeaderName].ToString().Should().Be(correlationId);
        }

        [Fact]
        public async Task InvokeAsync_DebeSanitizarReemplazandoHeaderMalicioso_CuandoRequestIncluyeHeaderInvalido()
        {
            // Arrange
            var httpContext = CreateHttpContext("/api/v1/auth/login");
            const string maliciousHeader = "evil\r\nSet-Cookie: session=hacked";
            httpContext.Request.Headers[CorrelationIdMiddleware.HeaderName] = maliciousHeader;

            var middleware = new CorrelationIdMiddleware(next: _ => Task.CompletedTask);

            // Act
            await middleware.InvokeAsync(httpContext);

            // Assert
            var assignedId = httpContext.TraceIdentifier;
            assignedId.Should().NotBe(maliciousHeader);
            assignedId.Should().HaveLength(32);
            Guid.TryParseExact(assignedId, "N", out _).Should().BeTrue();
            httpContext.Response.Headers[CorrelationIdMiddleware.HeaderName].ToString().Should().Be(assignedId);
        }

        [Fact]
        public async Task InvokeAsync_DebeMantenerCorrelationIdYPropagarExcepcion_CuandoNextFalla()
        {
            // Arrange
            var httpContext = CreateHttpContext("/api/v1/boom");
            const string incomingId = "corr-error-99";
            httpContext.Request.Headers[CorrelationIdMiddleware.HeaderName] = incomingId;

            var middleware = new CorrelationIdMiddleware(
                next: _ => throw new InvalidOperationException("error simulado"));

            // Act
            Func<Task> act = () => middleware.InvokeAsync(httpContext);

            // Assert
            await act.Should().ThrowAsync<InvalidOperationException>().WithMessage("error simulado");
            httpContext.TraceIdentifier.Should().Be(incomingId);
            httpContext.Response.Headers[CorrelationIdMiddleware.HeaderName].ToString().Should().Be(incomingId);
        }
    }
}
