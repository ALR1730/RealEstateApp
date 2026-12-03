using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Web;
using FluentAssertions;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Moq;
using RealEstateApp.Core.Application.Settings;
using RealEstateApp.Core.Domain.Exceptions;
using RealEstateApp.Infrastructure.Shared;
using RealEstateApp.Infrastructure.Shared.Services;
using Xunit;

namespace RealEstateApp.UnitTests.Services
{
    /// <summary>
    /// Pruebas TDD (Fase Red) para el sub-bloque 2.3:
    /// StorageSettings, CloudFileStorageService (S3/R2 SigV4 + Presigned URLs <= 15 min),
    /// FileStorageService.GetPresignedReadUrlAsync y ServiceRegistration.ResolveFileStorageService.
    /// </summary>
    public class CloudFileStorageServiceTests : IDisposable
    {
        private readonly string _tempRoot;

        public CloudFileStorageServiceTests()
        {
            _tempRoot = Path.Combine(Path.GetTempPath(), $"CloudStorageTests_{Guid.NewGuid()}");
            Directory.CreateDirectory(_tempRoot);
        }

        public void Dispose()
        {
            if (Directory.Exists(_tempRoot))
            {
                Directory.Delete(_tempRoot, recursive: true);
            }
        }

        // ==================== StorageSettings & Constantes ====================

        [Fact]
        public void StorageSettings_ValoresPorDefecto_DebenCumplirContratoSeguro()
        {
            // Arrange & Act
            var settings = new StorageSettings();

            // Assert
            settings.Provider.Should().Be("Local");
            settings.Endpoint.Should().BeEmpty();
            settings.Region.Should().Be("auto");
            settings.PublicBucket.Should().BeEmpty();
            settings.PrivateBucket.Should().BeEmpty();
            settings.PublicBaseUrl.Should().BeEmpty();
            settings.AccessKeyId.Should().BeEmpty();
            settings.SecretAccessKey.Should().BeEmpty();
            settings.AllowLocalFallbackInProduction.Should().BeFalse();
            settings.PresignedUrlTtlMinutes.Should().Be(15);
        }

        [Theory]
        [InlineData("property-documents", true)]
        [InlineData("PROPERTY-DOCUMENTS", true)]
        [InlineData("verifications", true)]
        [InlineData("Verifications", true)]
        [InlineData("properties", false)]
        [InlineData("profiles", false)]
        [InlineData("other", false)]
        [InlineData("", false)]
        public void IsPrivateContainer_DebeIdentificarContenedoresSensiblesCaseInsensitive(
            string containerName,
            bool expectedPrivate)
        {
            // Arrange & Act
            var isPrivate = CloudFileStorageService.IsPrivateContainer(containerName);

            // Assert
            CloudFileStorageService.MaxPresignedTtlSeconds.Should().Be(900);
            CloudFileStorageService.PrivateKeyScheme.Should().Be("private://");
            isPrivate.Should().Be(expectedPrivate);
        }

        // ==================== Constructor ====================

        [Theory]
        [InlineData("", "AKIA_TEST", "SECRET_TEST", "pub-bucket", "priv-bucket")]
        [InlineData("   ", "AKIA_TEST", "SECRET_TEST", "pub-bucket", "priv-bucket")]
        [InlineData("https://r2.example.com", "", "SECRET_TEST", "pub-bucket", "priv-bucket")]
        [InlineData("https://r2.example.com", "AKIA_TEST", "", "pub-bucket", "priv-bucket")]
        [InlineData("https://r2.example.com", "AKIA_TEST", "SECRET_TEST", "", "")]
        public void Constructor_DebeLanzarInvalidOperationException_CuandoFaltaConfiguracionObligatoria(
            string endpoint,
            string accessKeyId,
            string secretAccessKey,
            string publicBucket,
            string privateBucket)
        {
            // Arrange
            var settings = new StorageSettings
            {
                Provider = "R2",
                Endpoint = endpoint,
                AccessKeyId = accessKeyId,
                SecretAccessKey = secretAccessKey,
                PublicBucket = publicBucket,
                PrivateBucket = privateBucket
            };

            // Act
            Action act = () => _ = new CloudFileStorageService(settings);

            // Assert
            act.Should().Throw<InvalidOperationException>();
        }

        [Theory]
        [InlineData("pub-only", "")]
        [InlineData("", "priv-only")]
        public void Constructor_DebeAceptarConfiguracion_CuandoExisteAlMenosUnBucket(
            string publicBucket,
            string privateBucket)
        {
            // Arrange
            var settings = CreateValidSettings(publicBucket: publicBucket, privateBucket: privateBucket);

            // Act
            Action act = () => _ = new CloudFileStorageService(settings);

            // Assert
            act.Should().NotThrow();
        }

        // ==================== UploadFileAsync ====================

        [Theory]
        [InlineData("")]
        [InlineData("   ")]
        [InlineData("..")]
        [InlineData("../escape")]
        [InlineData("..\\escape")]
        [InlineData("sub/folder")]
        [InlineData("sub\\folder")]
        [InlineData("container$invalido")]
        public async Task UploadFileAsync_DebeLanzarValidationException_CuandoContainerNameEsInvalido(string invalidContainer)
        {
            // Arrange
            var handler = new StubHttpMessageHandler();
            var sut = CreateSut(CreateValidSettings(), handler);
            using var stream = new MemoryStream(Encoding.UTF8.GetBytes("%PDF-1.4\ncontenido"));

            // Act
            Func<Task> act = () => sut.UploadFileAsync(stream, "documento.pdf", invalidContainer);

            // Assert
            await act.Should().ThrowAsync<ValidationException>();
            handler.Requests.Should().BeEmpty();
        }

        [Theory]
        [InlineData("property-documents")]
        [InlineData("PROPERTY-DOCUMENTS")]
        [InlineData("verifications")]
        [InlineData("Verifications")]
        public async Task UploadFileAsync_ContenedorPrivado_DebeSubirABucketPrivadoConFirmaSigV4YRetornarEsquemaPrivate(
            string privateContainer)
        {
            // Arrange
            var handler = new StubHttpMessageHandler();
            var settings = CreateValidSettings(
                publicBucket: "real-estate-public",
                privateBucket: "real-estate-private",
                publicBaseUrl: "https://cdn.realestate.test");
            var sut = CreateSut(settings, handler);
            using var stream = new MemoryStream(Encoding.UTF8.GetBytes("%PDF-1.4\nprivado"));

            // Act
            var result = await sut.UploadFileAsync(stream, "titulo_propiedad.pdf", privateContainer);

            // Assert
            result.Should().StartWith($"{CloudFileStorageService.PrivateKeyScheme}{settings.PrivateBucket}/");
            result.Should().NotStartWith("http://");
            result.Should().NotStartWith("https://");
            result.Should().NotContain(settings.PublicBaseUrl);

            var request = handler.Requests.Should().ContainSingle().Subject;
            request.Method.Should().Be(HttpMethod.Put);
            request.RequestUri.Should().NotBeNull();
            request.RequestUri!.AbsoluteUri.Should().Contain(settings.PrivateBucket);
            request.AuthorizationScheme.Should().Be("AWS4-HMAC-SHA256");
            request.AuthorizationParameter.Should().Contain("Credential=");
            request.AuthorizationParameter.Should().Contain("SignedHeaders=");
            request.AuthorizationParameter.Should().Contain("Signature=");
        }

        [Theory]
        [InlineData("properties")]
        [InlineData("profiles")]
        public async Task UploadFileAsync_ContenedorPublico_DebeUsarPublicBucketYRetornarPublicBaseUrl_CuandoEstaConfigurado(
            string publicContainer)
        {
            // Arrange
            var handler = new StubHttpMessageHandler();
            var settings = CreateValidSettings(
                publicBucket: "real-estate-public",
                privateBucket: "real-estate-private",
                publicBaseUrl: "https://cdn.realestate.test/");
            var sut = CreateSut(settings, handler);
            using var stream = new MemoryStream(new byte[] { 0xFF, 0xD8, 0xFF, 0xE0 });

            // Act
            var result = await sut.UploadFileAsync(stream, "fachada.jpg", publicContainer);

            // Assert
            result.Should().StartWith("https://cdn.realestate.test/");
            result.Should().NotStartWith(CloudFileStorageService.PrivateKeyScheme);

            var request = handler.Requests.Should().ContainSingle().Subject;
            request.Method.Should().Be(HttpMethod.Put);
            request.RequestUri!.AbsoluteUri.Should().Contain(settings.PublicBucket);
            request.AuthorizationScheme.Should().Be("AWS4-HMAC-SHA256");
        }

        [Fact]
        public async Task UploadFileAsync_ContenedorPublico_DebeRetornarEndpointYBucket_CuandoPublicBaseUrlEstaVacio()
        {
            // Arrange
            var handler = new StubHttpMessageHandler();
            var settings = CreateValidSettings(
                endpoint: "https://s3.r2.test/",
                publicBucket: "real-estate-public",
                privateBucket: "real-estate-private",
                publicBaseUrl: "");
            var sut = CreateSut(settings, handler);
            using var stream = new MemoryStream(new byte[] { 0xFF, 0xD8, 0xFF, 0xE0 });

            // Act
            var result = await sut.UploadFileAsync(stream, "avatar.jpg", "profiles");

            // Assert
            result.Should().StartWith("https://s3.r2.test/real-estate-public/");
        }

        [Theory]
        [InlineData(HttpStatusCode.InternalServerError)]
        [InlineData(HttpStatusCode.Forbidden)]
        public async Task UploadFileAsync_DebeLanzarInvalidOperationException_CuandoEndpointRetornaErrorHttp(
            HttpStatusCode errorStatus)
        {
            // Arrange
            var handler = new StubHttpMessageHandler(errorStatus);
            var sut = CreateSut(CreateValidSettings(), handler);
            using var stream = new MemoryStream(Encoding.UTF8.GetBytes("%PDF-1.4\nerror"));

            // Act
            Func<Task> act = () => sut.UploadFileAsync(stream, "doc.pdf", "property-documents");

            // Assert
            await act.Should().ThrowAsync<InvalidOperationException>();
        }

        // ==================== DeleteFileAsync ====================

        [Theory]
        [InlineData("archivo.pdf", "")]
        [InlineData("archivo.pdf", "../escape")]
        [InlineData("archivo.pdf", "sub/folder")]
        [InlineData("", "property-documents")]
        [InlineData("   ", "property-documents")]
        [InlineData("../secreto.pdf", "property-documents")]
        [InlineData("properties/../../secreto.pdf", "properties")]
        [InlineData("..\\secreto.pdf", "properties")]
        public async Task DeleteFileAsync_DebeLanzarValidationException_CuandoContainerNameOFileUrlEsInvalido(
            string fileUrl,
            string containerName)
        {
            // Arrange
            var handler = new StubHttpMessageHandler();
            var sut = CreateSut(CreateValidSettings(), handler);

            // Act
            Func<Task> act = () => sut.DeleteFileAsync(fileUrl, containerName);

            // Assert
            await act.Should().ThrowAsync<ValidationException>();
            handler.Requests.Should().BeEmpty();
        }

        [Fact]
        public async Task DeleteFileAsync_DebeEnviarPeticionDeleteFirmadaSigV4_CuandoEsKeyPrivada()
        {
            // Arrange
            var handler = new StubHttpMessageHandler();
            var settings = CreateValidSettings(privateBucket: "r2-private");
            var sut = CreateSut(settings, handler);

            // Act
            await sut.DeleteFileAsync("private://r2-private/property-documents/doc-123.pdf", "property-documents");

            // Assert
            var request = handler.Requests.Should().ContainSingle().Subject;
            request.Method.Should().Be(HttpMethod.Delete);
            request.RequestUri!.AbsoluteUri.Should().Contain("r2-private");
            request.RequestUri.AbsoluteUri.Should().Contain("property-documents/doc-123.pdf");
            request.AuthorizationScheme.Should().Be("AWS4-HMAC-SHA256");
        }

        // ==================== Presigned URLs (SigV4 & TTL <= 15 min) ====================

        [Theory]
        [InlineData("")]
        [InlineData("   ")]
        [InlineData("../secret.pdf")]
        [InlineData("..\\secret.pdf")]
        [InlineData("private://priv-bucket/../secret.pdf")]
        [InlineData("https://r2.test/bucket/../../secret.pdf")]
        public async Task GetPresignedReadUrlAsync_DebeLanzarValidationException_CuandoKeyEsVaciaOContienePathTraversal(
            string maliciousKey)
        {
            // Arrange
            var sut = CreateSut(CreateValidSettings(), new StubHttpMessageHandler());

            // Act
            Func<Task> act = () => sut.GetPresignedReadUrlAsync(maliciousKey, TimeSpan.FromMinutes(5));

            // Assert
            await act.Should().ThrowAsync<ValidationException>();
        }

        [Theory]
        [InlineData(0)]
        [InlineData(-1)]
        [InlineData(-300)]
        [InlineData(901)]
        [InlineData(1800)]
        public async Task GetPresignedReadUrlAsync_DebeLanzarValidationException_CuandoTtlFueraDeRangoPermitido(int ttlSeconds)
        {
            // Arrange
            var sut = CreateSut(CreateValidSettings(), new StubHttpMessageHandler());

            // Act
            Func<Task> act = () => sut.GetPresignedReadUrlAsync(
                "private://priv-bucket/property-documents/contrato.pdf",
                TimeSpan.FromSeconds(ttlSeconds));

            // Assert
            await act.Should().ThrowAsync<ValidationException>();
        }

        [Fact]
        public void GeneratePresignedReadUrl_DebeGenerarUrlFirmadaSigV4Valida_ParaArchivoPrivado()
        {
            // Arrange
            var settings = CreateValidSettings(
                endpoint: "https://account123.r2.cloudflarestorage.com",
                region: "auto",
                publicBucket: "pub-bucket",
                privateBucket: "priv-bucket",
                accessKeyId: "AKIA_R2_KEY",
                secretAccessKey: "SUPER_SECRET_R2_KEY");
            var sut = CreateSut(settings, new StubHttpMessageHandler());
            var utcNow = new DateTime(2026, 12, 3, 18, 30, 0, DateTimeKind.Utc);

            // Act
            var signedUrl = sut.GeneratePresignedReadUrl(
                "private://priv-bucket/property-documents/escritura-01.pdf",
                TimeSpan.FromMinutes(5),
                utcNow);

            // Assert
            Uri.TryCreate(signedUrl, UriKind.Absolute, out var uri).Should().BeTrue();
            uri!.Scheme.Should().Be("https");
            uri.AbsolutePath.Should().Contain("/priv-bucket/property-documents/escritura-01.pdf");

            var query = HttpUtility.ParseQueryString(uri.Query);
            query["X-Amz-Algorithm"].Should().Be("AWS4-HMAC-SHA256");
            query["X-Amz-Credential"].Should().Contain("AKIA_R2_KEY/20261203/auto/s3/aws4_request");
            query["X-Amz-Date"].Should().Be("20261203T183000Z");
            query["X-Amz-Expires"].Should().Be("300");
            query["X-Amz-SignedHeaders"].Should().Be("host");
            query["X-Amz-Signature"].Should().MatchRegex("^[0-9a-f]{64}$");
        }

        [Theory]
        [InlineData(1, "1")]
        [InlineData(900, "900")]
        [InlineData(null, "900")]
        public void GeneratePresignedReadUrl_DebeRespetarLimitesExactosYDefaultDe15Minutos(
            int? ttlSeconds,
            string expectedExpires)
        {
            // Arrange
            var settings = CreateValidSettings(presignedUrlTtlMinutes: 15);
            var sut = CreateSut(settings, new StubHttpMessageHandler());
            var utcNow = new DateTime(2026, 12, 3, 12, 0, 0, DateTimeKind.Utc);
            TimeSpan? ttl = ttlSeconds.HasValue ? TimeSpan.FromSeconds(ttlSeconds.Value) : null;

            // Act
            var signedUrl = sut.GeneratePresignedReadUrl(
                "private://priv-bucket/verifications/cedula.jpg",
                ttl,
                utcNow);

            // Assert
            var query = HttpUtility.ParseQueryString(new Uri(signedUrl).Query);
            query["X-Amz-Expires"].Should().Be(expectedExpires);
            int.Parse(query["X-Amz-Expires"]!).Should().BeLessThanOrEqualTo(CloudFileStorageService.MaxPresignedTtlSeconds);
        }

        [Fact]
        public void GeneratePresignedReadUrl_DebeSerDeterministaYCambiarFirmaSiCambiaSecretoOInstante()
        {
            // Arrange
            var utcNow = new DateTime(2026, 12, 3, 14, 0, 0, DateTimeKind.Utc);
            var key = "private://priv-bucket/property-documents/titulo.pdf";
            var ttl = TimeSpan.FromMinutes(10);

            var sutA = CreateSut(CreateValidSettings(secretAccessKey: "SECRET_A"), new StubHttpMessageHandler());
            var sutB = CreateSut(CreateValidSettings(secretAccessKey: "SECRET_B"), new StubHttpMessageHandler());

            // Act
            var urlA1 = sutA.GeneratePresignedReadUrl(key, ttl, utcNow);
            var urlA2 = sutA.GeneratePresignedReadUrl(key, ttl, utcNow);
            var urlLater = sutA.GeneratePresignedReadUrl(key, ttl, utcNow.AddSeconds(1));
            var urlB = sutB.GeneratePresignedReadUrl(key, ttl, utcNow);

            // Assert
            urlA1.Should().Be(urlA2);
            urlA1.Should().NotBe(urlLater);
            urlA1.Should().NotBe(urlB);
        }

        // ==================== FileStorageService (Desarrollo Local) ====================

        [Theory]
        [InlineData("", 300)]
        [InlineData("   ", 300)]
        [InlineData("../secret.txt", 300)]
        [InlineData("..\\secret.txt", 300)]
        [InlineData("/../../appsettings.json", 300)]
        [InlineData("properties/foto.jpg", 0)]
        [InlineData("properties/foto.jpg", -1)]
        [InlineData("properties/foto.jpg", 901)]
        [InlineData("properties/foto.jpg", 1200)]
        public async Task FileStorageService_GetPresignedReadUrlAsync_DebeLanzarValidationException_CuandoTtlOKeyEsInvalido(
            string fileKeyOrUrl,
            int ttlSeconds)
        {
            // Arrange
            var sut = new FileStorageService(_tempRoot);

            // Act
            Func<Task> act = () => sut.GetPresignedReadUrlAsync(fileKeyOrUrl, TimeSpan.FromSeconds(ttlSeconds));

            // Assert
            await act.Should().ThrowAsync<ValidationException>();
        }

        [Theory]
        [InlineData("properties/fachada.jpg", "properties/fachada.jpg")]
        [InlineData("/uploads/property-documents/contrato.pdf", "/uploads/property-documents/contrato.pdf")]
        [InlineData("uploads\\verifications\\cedula.jpg", "uploads/verifications/cedula.jpg")]
        public async Task FileStorageService_GetPresignedReadUrlAsync_DebeRetornarUrlRelativaNormalizada_CuandoParametrosSonValidos(
            string inputKey,
            string expectedSuffix)
        {
            // Arrange
            var sut = new FileStorageService(_tempRoot);

            // Act
            var result = await sut.GetPresignedReadUrlAsync(inputKey, TimeSpan.FromMinutes(15));

            // Assert
            result.Should().StartWith("/");
            result.Should().NotContain("\\");
            result.Should().NotContain("..");
            result.Should().EndWith(expectedSuffix);
        }

        // ==================== ServiceRegistration.ResolveFileStorageService ====================

        [Fact]
        public void ResolveFileStorageService_DebeRetornarCloudFileStorageService_CuandoConfiguracionStorageEstaCompleta()
        {
            // Arrange
            var config = BuildConfig(new Dictionary<string, string?>
            {
                ["ASPNETCORE_ENVIRONMENT"] = "Production",
                ["Storage:Provider"] = "R2",
                ["Storage:Endpoint"] = "https://acct.r2.cloudflarestorage.com",
                ["Storage:Region"] = "auto",
                ["Storage:PublicBucket"] = "pub-bucket",
                ["Storage:PrivateBucket"] = "priv-bucket",
                ["Storage:AccessKeyId"] = "AKIA_KEY",
                ["Storage:SecretAccessKey"] = "SECRET_KEY"
            });

            // Act
            var service = ServiceRegistration.ResolveFileStorageService(config, _tempRoot);

            // Assert
            service.Should().BeOfType<CloudFileStorageService>();
        }

        [Fact]
        public void ResolveFileStorageService_DebeSoportarVariablesFallbackR2YStorage_EnProduccion()
        {
            // Arrange
            var config = BuildConfig(new Dictionary<string, string?>
            {
                ["ASPNETCORE_ENVIRONMENT"] = "Production",
                ["R2_ENDPOINT"] = "https://acct.r2.cloudflarestorage.com",
                ["R2_ACCESS_KEY_ID"] = "AKIA_FALLBACK",
                ["R2_SECRET_ACCESS_KEY"] = "SECRET_FALLBACK",
                ["STORAGE_PRIVATE_BUCKET"] = "priv-fallback-bucket"
            });

            // Act
            var service = ServiceRegistration.ResolveFileStorageService(config, _tempRoot);

            // Assert
            service.Should().BeOfType<CloudFileStorageService>();
        }

        [Theory]
        [InlineData("Development")]
        [InlineData("Testing")]
        public void ResolveFileStorageService_DebeRetornarFileStorageService_EnDevelopmentOTestingSinS3(string environment)
        {
            // Arrange
            var config = BuildConfig(new Dictionary<string, string?>
            {
                ["ASPNETCORE_ENVIRONMENT"] = environment
            });

            // Act
            var service = ServiceRegistration.ResolveFileStorageService(config, _tempRoot);

            // Assert
            service.Should().BeOfType<FileStorageService>();
        }

        [Theory]
        [InlineData("Production")]
        [InlineData("Staging")]
        public void ResolveFileStorageService_DebeLanzarInvalidOperationException_EnProductionOStagingSinS3YFallbackDeshabilitado(
            string environment)
        {
            // Arrange
            var config = BuildConfig(new Dictionary<string, string?>
            {
                ["ASPNETCORE_ENVIRONMENT"] = environment,
                ["Storage:AllowLocalFallbackInProduction"] = "false"
            });

            // Act
            Action act = () => _ = ServiceRegistration.ResolveFileStorageService(config, _tempRoot);

            // Assert
            act.Should().Throw<InvalidOperationException>();
        }

        [Theory]
        [InlineData("Storage:AllowLocalFallbackInProduction")]
        [InlineData("ALLOW_LOCAL_STORAGE_FALLBACK")]
        public void ResolveFileStorageService_DebeRegistrarWarningYRetornarFileStorageService_CuandoFallbackEnProduccionEstaHabilitado(
            string fallbackKey)
        {
            // Arrange
            var config = BuildConfig(new Dictionary<string, string?>
            {
                ["ASPNETCORE_ENVIRONMENT"] = "Production",
                [fallbackKey] = "true"
            });
            var loggerFactory = new InMemoryLoggerFactory();

            // Act
            var service = ServiceRegistration.ResolveFileStorageService(
                config,
                _tempRoot,
                httpClientFactory: null,
                loggerFactory: loggerFactory);

            // Assert
            service.Should().BeOfType<FileStorageService>();
            loggerFactory.Entries.Should().Contain(e => e.Level == LogLevel.Warning);
        }

        // ==================== Helpers ====================

        private static StorageSettings CreateValidSettings(
            string endpoint = "https://acct.r2.cloudflarestorage.com",
            string region = "auto",
            string publicBucket = "pub-bucket",
            string privateBucket = "priv-bucket",
            string publicBaseUrl = "",
            string accessKeyId = "AKIA_TEST",
            string secretAccessKey = "SECRET_TEST",
            int presignedUrlTtlMinutes = 15)
        {
            return new StorageSettings
            {
                Provider = "R2",
                Endpoint = endpoint,
                Region = region,
                PublicBucket = publicBucket,
                PrivateBucket = privateBucket,
                PublicBaseUrl = publicBaseUrl,
                AccessKeyId = accessKeyId,
                SecretAccessKey = secretAccessKey,
                PresignedUrlTtlMinutes = presignedUrlTtlMinutes
            };
        }

        private static CloudFileStorageService CreateSut(StorageSettings settings, StubHttpMessageHandler handler)
        {
            var factoryMock = new Mock<IHttpClientFactory>();
            factoryMock
                .Setup(f => f.CreateClient(It.IsAny<string>()))
                .Returns(() => new HttpClient(handler, disposeHandler: false));

            return new CloudFileStorageService(settings, factoryMock.Object);
        }

        private static IConfiguration BuildConfig(IDictionary<string, string?> values)
        {
            return new ConfigurationBuilder()
                .AddInMemoryCollection(values)
                .Build();
        }

        private sealed record CapturedHttpRequest(
            HttpMethod Method,
            Uri? RequestUri,
            string? AuthorizationScheme,
            string? AuthorizationParameter);

        private sealed class StubHttpMessageHandler : HttpMessageHandler
        {
            private readonly HttpStatusCode _responseCode;

            public StubHttpMessageHandler(HttpStatusCode responseCode = HttpStatusCode.OK)
            {
                _responseCode = responseCode;
            }

            public List<CapturedHttpRequest> Requests { get; } = new();

            protected override Task<HttpResponseMessage> SendAsync(
                HttpRequestMessage request,
                CancellationToken cancellationToken)
            {
                Requests.Add(new CapturedHttpRequest(
                    request.Method,
                    request.RequestUri,
                    request.Headers.Authorization?.Scheme,
                    request.Headers.Authorization?.Parameter));

                return Task.FromResult(new HttpResponseMessage(_responseCode));
            }
        }

        private sealed class InMemoryLoggerFactory : ILoggerFactory
        {
            public List<(LogLevel Level, string Category, string Message)> Entries { get; } = new();

            public void AddProvider(ILoggerProvider provider) { }

            public ILogger CreateLogger(string categoryName) => new CategoryLogger(categoryName, Entries);

            public void Dispose() { }

            private sealed class CategoryLogger : ILogger
            {
                private readonly string _categoryName;
                private readonly List<(LogLevel Level, string Category, string Message)> _entries;

                public CategoryLogger(
                    string categoryName,
                    List<(LogLevel Level, string Category, string Message)> entries)
                {
                    _categoryName = categoryName;
                    _entries = entries;
                }

                public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

                public bool IsEnabled(LogLevel logLevel) => true;

                public void Log<TState>(
                    LogLevel logLevel,
                    EventId eventId,
                    TState state,
                    Exception? exception,
                    Func<TState, Exception?, string> formatter)
                {
                    _entries.Add((logLevel, _categoryName, formatter(state, exception)));
                }
            }
        }
    }
}
