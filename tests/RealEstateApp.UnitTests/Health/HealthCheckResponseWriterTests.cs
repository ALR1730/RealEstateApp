using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using RealEstateApp.Presentation.WebApi.Health;
using Xunit;

namespace RealEstateApp.UnitTests.Health
{
    public class HealthCheckResponseWriterTests
    {
        private static DefaultHttpContext CreateHttpContext()
        {
            var httpContext = new DefaultHttpContext();
            httpContext.Response.Body = new MemoryStream();
            return httpContext;
        }

        private static async Task<(string RawBody, JsonDocument Document)> ReadBodyAsync(HttpContext context)
        {
            context.Response.Body.Seek(0, SeekOrigin.Begin);
            using var reader = new StreamReader(context.Response.Body);
            var rawBody = await reader.ReadToEndAsync();
            rawBody.Should().NotBeNullOrWhiteSpace();
            return (rawBody, JsonDocument.Parse(rawBody));
        }

        [Fact]
        public async Task WriteResponseAsync_DebeEstablecerContentTypeJsonUtf8_CuandoEscribeRespuesta()
        {
            // Arrange
            var httpContext = CreateHttpContext();
            var report = new HealthReport(
                new Dictionary<string, HealthReportEntry>(),
                TimeSpan.FromMilliseconds(5));

            // Act
            await HealthCheckResponseWriter.WriteResponseAsync(httpContext, report);

            // Assert
            httpContext.Response.ContentType.Should().Be("application/json; charset=utf-8");
        }

        [Fact]
        public async Task WriteResponseAsync_DebeSerializarJsonCamelCaseConDatosEsperados_CuandoChecksSonSaludables()
        {
            // Arrange
            var httpContext = CreateHttpContext();
            var checkDuration = TimeSpan.FromMilliseconds(12.3456);
            var totalDuration = TimeSpan.FromMilliseconds(15.6789);
            var entries = new Dictionary<string, HealthReportEntry>
            {
                ["database"] = new HealthReportEntry(
                    status: HealthStatus.Healthy,
                    description: "PostgreSQL operativo",
                    duration: checkDuration,
                    exception: null,
                    data: null)
            };
            var report = new HealthReport(entries, totalDuration);

            var before = DateTime.UtcNow;

            // Act
            await HealthCheckResponseWriter.WriteResponseAsync(httpContext, report);

            var after = DateTime.UtcNow;

            // Assert
            var (_, doc) = await ReadBodyAsync(httpContext);
            using (doc)
            {
                var root = doc.RootElement;

                root.GetProperty("status").GetString().Should().Be("Healthy");
                root.GetProperty("totalDurationMs").GetDouble().Should().Be(Math.Round(totalDuration.TotalMilliseconds, 2));

                root.TryGetProperty("Status", out _).Should().BeFalse("el payload debe usar camelCase");
                root.TryGetProperty("TotalDurationMs", out _).Should().BeFalse("el payload debe usar camelCase");
                root.TryGetProperty("Checks", out _).Should().BeFalse("el payload debe usar camelCase");

                var timestampRaw = root.GetProperty("timestampUtc").GetString();
                DateTimeOffset.TryParse(timestampRaw, out var timestamp).Should().BeTrue();
                timestamp.UtcDateTime.Should()
                    .BeOnOrAfter(before.AddSeconds(-5))
                    .And.BeOnOrBefore(after.AddSeconds(5));

                var checks = root.GetProperty("checks");
                checks.ValueKind.Should().Be(JsonValueKind.Array);
                checks.GetArrayLength().Should().Be(1);

                var dbCheck = checks.EnumerateArray().Single();
                dbCheck.GetProperty("name").GetString().Should().Be("database");
                dbCheck.GetProperty("status").GetString().Should().Be("Healthy");
                dbCheck.GetProperty("durationMs").GetDouble().Should().Be(Math.Round(checkDuration.TotalMilliseconds, 2));
                dbCheck.GetProperty("description").GetString().Should().Be("PostgreSQL operativo");
            }
        }

        [Theory]
        [InlineData(HealthStatus.Unhealthy, "Unhealthy")]
        [InlineData(HealthStatus.Degraded, "Degraded")]
        public async Task WriteResponseAsync_DebeOcultarExcepcionYDetallesSensibles_CuandoCheckNoEsHealthy(
            HealthStatus failingStatus,
            string expectedStatusText)
        {
            // Arrange
            var httpContext = CreateHttpContext();
            const string sensitiveConnectionInfo = "Host=prod-db.internal;Password=SuperSecret123!;User=postgres";
            var exception = new InvalidOperationException(
                $"Npgsql failed at 10.0.0.5 with {sensitiveConnectionInfo}");

            var entries = new Dictionary<string, HealthReportEntry>
            {
                ["database"] = new HealthReportEntry(
                    status: failingStatus,
                    description: $"Error conectando a {sensitiveConnectionInfo}",
                    duration: TimeSpan.FromMilliseconds(42.129),
                    exception: exception,
                    data: null),
                ["self"] = new HealthReportEntry(
                    status: HealthStatus.Healthy,
                    description: "API viva",
                    duration: TimeSpan.FromMilliseconds(1.234),
                    exception: null,
                    data: null)
            };
            var report = new HealthReport(entries, TimeSpan.FromMilliseconds(45.555));

            // Act
            await HealthCheckResponseWriter.WriteResponseAsync(httpContext, report);

            // Assert
            var (rawBody, doc) = await ReadBodyAsync(httpContext);
            using (doc)
            {
                rawBody.Should().NotContain("SuperSecret123!");
                rawBody.Should().NotContain("prod-db.internal");
                rawBody.Should().NotContain("10.0.0.5");
                rawBody.Should().NotContain("Npgsql");
                rawBody.Should().NotContain("InvalidOperationException");

                var root = doc.RootElement;
                root.GetProperty("status").GetString().Should().Be(expectedStatusText);

                var checks = root.GetProperty("checks").EnumerateArray().ToList();
                checks.Should().HaveCount(2);

                var dbCheck = checks.Single(c => c.GetProperty("name").GetString() == "database");
                dbCheck.GetProperty("status").GetString().Should().Be(expectedStatusText);
                dbCheck.GetProperty("description").GetString().Should().Be("Check failed");
                dbCheck.GetProperty("durationMs").GetDouble().Should().Be(42.13);

                var selfCheck = checks.Single(c => c.GetProperty("name").GetString() == "self");
                selfCheck.GetProperty("status").GetString().Should().Be("Healthy");
                selfCheck.GetProperty("description").GetString().Should().Be("API viva");
                selfCheck.GetProperty("durationMs").GetDouble().Should().Be(1.23);
            }
        }

        [Fact]
        public async Task WriteResponseAsync_DebeManejarReporteSinChecks_CuandoEntriesEstaVacio()
        {
            // Arrange
            var httpContext = CreateHttpContext();
            var report = new HealthReport(
                new Dictionary<string, HealthReportEntry>(),
                TimeSpan.Zero);

            // Act
            await HealthCheckResponseWriter.WriteResponseAsync(httpContext, report);

            // Assert
            var (_, doc) = await ReadBodyAsync(httpContext);
            using (doc)
            {
                var root = doc.RootElement;
                root.GetProperty("status").GetString().Should().Be("Healthy");
                root.GetProperty("totalDurationMs").GetDouble().Should().Be(0);
                var checks = root.GetProperty("checks");
                checks.ValueKind.Should().Be(JsonValueKind.Array);
                checks.GetArrayLength().Should().Be(0);
            }
        }

        [Fact]
        public async Task WriteResponseAsync_DebeManejarDescripcionNulaEnCheckSaludable_SinLanzarExcepcion()
        {
            // Arrange
            var httpContext = CreateHttpContext();
            var entries = new Dictionary<string, HealthReportEntry>
            {
                ["live"] = new HealthReportEntry(
                    status: HealthStatus.Healthy,
                    description: null,
                    duration: TimeSpan.FromMilliseconds(0.504),
                    exception: null,
                    data: null)
            };
            var report = new HealthReport(entries, TimeSpan.FromMilliseconds(0.504));

            // Act
            await HealthCheckResponseWriter.WriteResponseAsync(httpContext, report);

            // Assert
            var (_, doc) = await ReadBodyAsync(httpContext);
            using (doc)
            {
                var root = doc.RootElement;
                root.GetProperty("status").GetString().Should().Be("Healthy");
                var liveCheck = root.GetProperty("checks").EnumerateArray().Single();
                liveCheck.GetProperty("name").GetString().Should().Be("live");
                liveCheck.GetProperty("durationMs").GetDouble().Should().Be(0.5);
            }
        }
    }
}
