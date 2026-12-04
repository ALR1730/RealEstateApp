using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Security.Claims;
using System.Text;
using System.Threading.Tasks;
using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Moq;
using RealEstateApp.Core.Application.DTOs.Account;
using RealEstateApp.Core.Application.Interfaces.Repositories;
using RealEstateApp.Core.Application.Interfaces.Services;
using RealEstateApp.Core.Application.Services;
using RealEstateApp.Core.Domain.Constants;
using RealEstateApp.Core.Domain.Entities;
using RealEstateApp.Core.Domain.Exceptions;
using RealEstateApp.Presentation.WebApi.Controllers.v1;
using Xunit;

namespace RealEstateApp.UnitTests.Services
{
    /// <summary>
    /// Pruebas TDD (Fase Red) para el sub-bloque 2.3:
    /// Acceso privado con Presigned URLs (TTL <= 15 min) y control anti-BOLA/IDOR
    /// en PropertyDocumentService, DocumentsController y AgentVerificationService.
    /// </summary>
    public class PrivatePresignedAccessTests
    {
        private static readonly TimeSpan ExpectedPresignedTtl = TimeSpan.FromMinutes(15);

        private readonly Mock<IPropertyDocumentRepository> _documentRepoMock;
        private readonly Mock<IPropertyRepository> _propertyRepoMock;
        private readonly Mock<IAgentVerificationRepository> _verificationRepoMock;
        private readonly Mock<IFileStorageService> _fileStorageMock;
        private readonly Mock<IAccountService> _accountServiceMock;
        private readonly PropertyDocumentService _documentService;
        private readonly AgentVerificationService _verificationService;

        public PrivatePresignedAccessTests()
        {
            _documentRepoMock = new Mock<IPropertyDocumentRepository>();
            _propertyRepoMock = new Mock<IPropertyRepository>();
            _verificationRepoMock = new Mock<IAgentVerificationRepository>();
            _fileStorageMock = new Mock<IFileStorageService>();
            _accountServiceMock = new Mock<IAccountService>();

            _accountServiceMock
                .Setup(a => a.GetUsersByIdsAsync(It.IsAny<IEnumerable<string>>()))
                .ReturnsAsync(new Dictionary<string, AccountUserDto>());

            _documentService = new PropertyDocumentService(
                _documentRepoMock.Object,
                _propertyRepoMock.Object,
                _fileStorageMock.Object,
                _accountServiceMock.Object);

            _verificationService = new AgentVerificationService(
                _verificationRepoMock.Object,
                _fileStorageMock.Object,
                _accountServiceMock.Object);
        }

        // ==================== PropertyDocumentService.GetDownloadUrlAsync ====================

        [Fact]
        public async Task PropertyDocumentService_GetDownloadUrlAsync_DebeLanzarNotFoundException_CuandoDocumentoNoExiste()
        {
            // Arrange
            _documentRepoMock.Setup(r => r.GetByIdAsync(404)).ReturnsAsync((PropertyDocument?)null);

            // Act
            Func<Task> act = () => _documentService.GetDownloadUrlAsync(404, "agent-1", isAdmin: false);

            // Assert
            await act.Should().ThrowAsync<NotFoundException>();
            _fileStorageMock.Verify(
                f => f.GetPresignedReadUrlAsync(It.IsAny<string>(), It.IsAny<TimeSpan?>()),
                Times.Never);
        }

        [Fact]
        public async Task PropertyDocumentService_GetDownloadUrlAsync_DebeLanzarValidationException_CuandoUsuarioNoEsPropietarioUploaderNiAdmin()
        {
            // Arrange
            var property = new Property { Id = 10, AgentId = "agent-owner", Name = "Villa", Code = "VLA001" };
            var document = new PropertyDocument
            {
                Id = 25,
                PropertyId = 10,
                Property = property,
                UploadedBy = "agent-uploader",
                FileUrl = "private://priv-bucket/property-documents/titulo.pdf"
            };

            _documentRepoMock.Setup(r => r.GetByIdAsync(25)).ReturnsAsync(document);
            _propertyRepoMock.Setup(r => r.GetByIdAsync(10)).ReturnsAsync(property);

            // Act
            Func<Task> act = () => _documentService.GetDownloadUrlAsync(25, "agent-attacker", isAdmin: false);

            // Assert
            await act.Should().ThrowAsync<ValidationException>();
            _fileStorageMock.Verify(
                f => f.GetPresignedReadUrlAsync(It.IsAny<string>(), It.IsAny<TimeSpan?>()),
                Times.Never);
        }

        [Fact]
        public async Task PropertyDocumentService_GetDownloadUrlAsync_DebeRetornarPresignedUrlConTtl15Min_CuandoEsAgentePropietario()
        {
            // Arrange
            const string rawPrivateKey = "private://priv-bucket/property-documents/titulo.pdf";
            const string expectedSignedUrl = "https://r2.test/priv-bucket/property-documents/titulo.pdf?X-Amz-Expires=900";
            var property = new Property { Id = 10, AgentId = "agent-owner", Name = "Villa", Code = "VLA001" };
            var document = new PropertyDocument
            {
                Id = 26,
                PropertyId = 10,
                Property = property,
                UploadedBy = "otro-uploader",
                FileUrl = rawPrivateKey
            };

            _documentRepoMock.Setup(r => r.GetByIdAsync(26)).ReturnsAsync(document);
            _propertyRepoMock.Setup(r => r.GetByIdAsync(10)).ReturnsAsync(property);
            _fileStorageMock
                .Setup(f => f.GetPresignedReadUrlAsync(rawPrivateKey, ExpectedPresignedTtl))
                .ReturnsAsync(expectedSignedUrl);

            // Act
            var url = await _documentService.GetDownloadUrlAsync(26, "agent-owner", isAdmin: false);

            // Assert
            url.Should().Be(expectedSignedUrl);
            _fileStorageMock.Verify(
                f => f.GetPresignedReadUrlAsync(rawPrivateKey, ExpectedPresignedTtl),
                Times.Once);
        }

        [Fact]
        public async Task PropertyDocumentService_GetDownloadUrlAsync_DebeRetornarPresignedUrlConTtl15Min_CuandoEsUploader()
        {
            // Arrange
            const string rawPrivateKey = "private://priv-bucket/property-documents/plano.pdf";
            const string expectedSignedUrl = "https://r2.test/priv-bucket/property-documents/plano.pdf?X-Amz-Expires=900";
            var property = new Property { Id = 10, AgentId = "agent-owner", Name = "Villa", Code = "VLA001" };
            var document = new PropertyDocument
            {
                Id = 27,
                PropertyId = 10,
                Property = property,
                UploadedBy = "agent-uploader",
                FileUrl = rawPrivateKey
            };

            _documentRepoMock.Setup(r => r.GetByIdAsync(27)).ReturnsAsync(document);
            _propertyRepoMock.Setup(r => r.GetByIdAsync(10)).ReturnsAsync(property);
            _fileStorageMock
                .Setup(f => f.GetPresignedReadUrlAsync(rawPrivateKey, ExpectedPresignedTtl))
                .ReturnsAsync(expectedSignedUrl);

            // Act
            var url = await _documentService.GetDownloadUrlAsync(27, "agent-uploader", isAdmin: false);

            // Assert
            url.Should().Be(expectedSignedUrl);
            _fileStorageMock.Verify(
                f => f.GetPresignedReadUrlAsync(rawPrivateKey, ExpectedPresignedTtl),
                Times.Once);
        }

        [Fact]
        public async Task PropertyDocumentService_GetDownloadUrlAsync_DebeRetornarPresignedUrlConTtl15Min_CuandoEsAdmin()
        {
            // Arrange
            const string rawPrivateKey = "private://priv-bucket/property-documents/contrato.pdf";
            const string expectedSignedUrl = "https://r2.test/priv-bucket/property-documents/contrato.pdf?X-Amz-Expires=900";
            var property = new Property { Id = 10, AgentId = "agent-owner", Name = "Villa", Code = "VLA001" };
            var document = new PropertyDocument
            {
                Id = 28,
                PropertyId = 10,
                Property = property,
                UploadedBy = "agent-owner",
                FileUrl = rawPrivateKey
            };

            _documentRepoMock.Setup(r => r.GetByIdAsync(28)).ReturnsAsync(document);
            _propertyRepoMock.Setup(r => r.GetByIdAsync(10)).ReturnsAsync(property);
            _fileStorageMock
                .Setup(f => f.GetPresignedReadUrlAsync(rawPrivateKey, ExpectedPresignedTtl))
                .ReturnsAsync(expectedSignedUrl);

            // Act
            var url = await _documentService.GetDownloadUrlAsync(28, "admin-99", isAdmin: true);

            // Assert
            url.Should().Be(expectedSignedUrl);
            _fileStorageMock.Verify(
                f => f.GetPresignedReadUrlAsync(rawPrivateKey, ExpectedPresignedTtl),
                Times.Once);
        }

        // ==================== PropertyDocumentService.UploadAsync & GetByPropertyIdAsync ====================

        [Fact]
        public async Task PropertyDocumentService_UploadAsync_DebeGuardarKeyPrivadaEnBdYRetornarPresignedUrl()
        {
            // Arrange
            const string storedPrivateKey = "private://priv-bucket/property-documents/doc-1.pdf";
            const string signedUrl = "https://r2.test/priv-bucket/property-documents/doc-1.pdf?X-Amz-Expires=900";
            var property = new Property { Id = 5, AgentId = "agent-1", Name = "Casa", Code = "CSA001" };

            _propertyRepoMock.Setup(r => r.GetByIdAsync(5)).ReturnsAsync(property);
            _fileStorageMock
                .Setup(f => f.UploadFileAsync(It.IsAny<Stream>(), "contrato.pdf", "property-documents"))
                .ReturnsAsync(storedPrivateKey);
            _fileStorageMock
                .Setup(f => f.GetPresignedReadUrlAsync(storedPrivateKey, It.IsAny<TimeSpan?>()))
                .ReturnsAsync(signedUrl);
            _documentRepoMock
                .Setup(r => r.AddAsync(It.IsAny<PropertyDocument>()))
                .ReturnsAsync((PropertyDocument d) => { d.Id = 99; return d; });

            using var stream = new MemoryStream(Encoding.UTF8.GetBytes("%PDF-1.4\ncontenido"));

            // Act
            var result = await _documentService.UploadAsync(
                5,
                DocumentTypeConstants.ContratoVenta,
                "agent-1",
                stream,
                "contrato.pdf",
                "application/pdf");

            // Assert
            _documentRepoMock.Verify(
                r => r.AddAsync(It.Is<PropertyDocument>(d => d.FileUrl == storedPrivateKey)),
                Times.Once);
            result.FileUrl.Should().Be(signedUrl);
        }

        [Fact]
        public async Task PropertyDocumentService_GetByPropertyIdAsync_DebeResolverPresignedUrl_CuandoStorageRetornaNoVacio()
        {
            // Arrange
            const string rawKey = "private://priv-bucket/property-documents/titulo.pdf";
            const string signedUrl = "https://r2.test/priv-bucket/property-documents/titulo.pdf?X-Amz-Expires=900";
            var property = new Property { Id = 5, AgentId = "agent-1", Name = "Casa", Code = "CSA001" };

            _propertyRepoMock.Setup(r => r.GetByIdAsync(5)).ReturnsAsync(property);
            _documentRepoMock.Setup(r => r.GetByPropertyIdAsync(5))
                .ReturnsAsync(new List<PropertyDocument>
                {
                    new()
                    {
                        Id = 1,
                        PropertyId = 5,
                        Property = property,
                        DocumentType = DocumentTypeConstants.Titulo,
                        OriginalFileName = "titulo.pdf",
                        FileUrl = rawKey,
                        UploadedBy = "agent-1"
                    }
                });
            _fileStorageMock
                .Setup(f => f.GetPresignedReadUrlAsync(rawKey, It.IsAny<TimeSpan?>()))
                .ReturnsAsync(signedUrl);

            // Act
            var result = await _documentService.GetByPropertyIdAsync(5, "agent-1", isAdmin: false);

            // Assert
            result.Should().ContainSingle().Which.FileUrl.Should().Be(signedUrl);
        }

        [Fact]
        public async Task PropertyDocumentService_GetByPropertyIdAsync_DebeConservarUrlOriginal_CuandoPresignedRetornaVacio()
        {
            // Arrange
            const string rawUrl = "/uploads/property-documents/titulo.pdf";
            var property = new Property { Id = 5, AgentId = "agent-1", Name = "Casa", Code = "CSA001" };

            _propertyRepoMock.Setup(r => r.GetByIdAsync(5)).ReturnsAsync(property);
            _documentRepoMock.Setup(r => r.GetByPropertyIdAsync(5))
                .ReturnsAsync(new List<PropertyDocument>
                {
                    new()
                    {
                        Id = 1,
                        PropertyId = 5,
                        Property = property,
                        DocumentType = DocumentTypeConstants.Titulo,
                        OriginalFileName = "titulo.pdf",
                        FileUrl = rawUrl,
                        UploadedBy = "agent-1"
                    }
                });
            _fileStorageMock
                .Setup(f => f.GetPresignedReadUrlAsync(rawUrl, It.IsAny<TimeSpan?>()))
                .ReturnsAsync(string.Empty);

            // Act
            var result = await _documentService.GetByPropertyIdAsync(5, "agent-1", isAdmin: false);

            // Assert
            result.Should().ContainSingle().Which.FileUrl.Should().Be(rawUrl);
        }

        // ==================== DocumentsController.GetDownloadUrl ====================

        [Fact]
        public void DocumentsController_GetDownloadUrl_DebeExponerRutaHttpGetEsperada()
        {
            // Arrange
            var method = typeof(DocumentsController).GetMethod(nameof(DocumentsController.GetDownloadUrl));

            // Assert
            method.Should().NotBeNull();
            var httpGetAttr = method!.GetCustomAttribute<HttpGetAttribute>();
            httpGetAttr.Should().NotBeNull();
            httpGetAttr!.Template.Should().Be("{publicId:guid}/download-url");
        }

        [Fact]
        public async Task DocumentsController_GetDownloadUrl_DebeRetornar200ConUrlYExpiresInSeconds900_CuandoAutorizado()
        {
            // Arrange
            var documentPublicId = Guid.CreateVersion7();
            const string signedUrl = "https://r2.test/priv-bucket/doc.pdf?X-Amz-Expires=900";
            var resolverMock = new Mock<IPublicIdResolver>();
            resolverMock
                .Setup(r => r.ResolveIdAsync<PropertyDocument>(documentPublicId, It.IsAny<CancellationToken>()))
                .ReturnsAsync(42);

            var docServiceMock = new Mock<IPropertyDocumentService>();
            docServiceMock
                .Setup(s => s.GetDownloadUrlAsync(42, "agent-1", false))
                .ReturnsAsync(signedUrl);

            var controller = new DocumentsController(docServiceMock.Object, resolverMock.Object)
            {
                ControllerContext = CreateControllerContext("agent-1", "Agent")
            };

            // Act
            var actionResult = await controller.GetDownloadUrl(documentPublicId);

            // Assert
            var okResult = actionResult.Should().BeOfType<OkObjectResult>().Subject;
            okResult.StatusCode.Should().Be(StatusCodes.Status200OK);
            okResult.Value.Should().NotBeNull();

            var payloadType = okResult.Value!.GetType();
            var urlValue = payloadType.GetProperty("url")?.GetValue(okResult.Value) as string;
            var expiresValue = payloadType.GetProperty("expiresInSeconds")?.GetValue(okResult.Value);

            urlValue.Should().Be(signedUrl);
            expiresValue.Should().Be(900);
        }

        [Fact]
        public async Task DocumentsController_GetDownloadUrl_DebeRetornar403_CuandoServicioLanzaValidationException()
        {
            // Arrange
            var documentPublicId = Guid.CreateVersion7();
            var resolverMock = new Mock<IPublicIdResolver>();
            resolverMock
                .Setup(r => r.ResolveIdAsync<PropertyDocument>(documentPublicId, It.IsAny<CancellationToken>()))
                .ReturnsAsync(42);

            var docServiceMock = new Mock<IPropertyDocumentService>();
            docServiceMock
                .Setup(s => s.GetDownloadUrlAsync(42, "agent-attacker", false))
                .ThrowsAsync(new ValidationException("No tiene permisos para acceder a este documento."));

            var controller = new DocumentsController(docServiceMock.Object, resolverMock.Object)
            {
                ControllerContext = CreateControllerContext("agent-attacker", "Agent")
            };

            // Act
            var actionResult = await controller.GetDownloadUrl(documentPublicId);

            // Assert
            var statusCode = actionResult switch
            {
                ObjectResult obj => obj.StatusCode,
                StatusCodeResult sc => sc.StatusCode,
                ForbidResult => StatusCodes.Status403Forbidden,
                _ => null
            };
            statusCode.Should().Be(StatusCodes.Status403Forbidden);
        }

        [Fact]
        public async Task DocumentsController_GetDownloadUrl_DebeRetornar404_CuandoServicioLanzaNotFoundException()
        {
            // Arrange
            var documentPublicId = Guid.CreateVersion7();
            var resolverMock = new Mock<IPublicIdResolver>();
            resolverMock
                .Setup(r => r.ResolveIdAsync<PropertyDocument>(documentPublicId, It.IsAny<CancellationToken>()))
                .ReturnsAsync(999);

            var docServiceMock = new Mock<IPropertyDocumentService>();
            docServiceMock
                .Setup(s => s.GetDownloadUrlAsync(999, "admin-1", true))
                .ThrowsAsync(new NotFoundException("Documento no encontrado."));

            var controller = new DocumentsController(docServiceMock.Object, resolverMock.Object)
            {
                ControllerContext = CreateControllerContext("admin-1", "Admin")
            };

            // Act
            var actionResult = await controller.GetDownloadUrl(documentPublicId);

            // Assert
            actionResult.Should().Match<IActionResult>(
                r => r is NotFoundObjectResult || r is NotFoundResult);
        }

        // ==================== AgentVerificationService (KYC Presigned URLs) ====================

        [Fact]
        public async Task AgentVerificationService_GetByAgentIdAsync_DebeResolverUrlsFirmadasDeCedulaConTtl15Min()
        {
            // Arrange
            const string frontKey = "private://priv-bucket/verifications/front-1.jpg";
            const string backKey = "private://priv-bucket/verifications/back-1.jpg";
            const string signedFront = "https://r2.test/priv-bucket/verifications/front-1.jpg?X-Amz-Expires=900";
            const string signedBack = "https://r2.test/priv-bucket/verifications/back-1.jpg?X-Amz-Expires=900";

            _verificationRepoMock
                .Setup(r => r.GetByAgentIdAsync("agent-1"))
                .ReturnsAsync(new AgentVerification
                {
                    Id = 1,
                    AgentId = "agent-1",
                    Cedula = "402-0000000-1",
                    CedulaFrontImageUrl = frontKey,
                    CedulaBackImageUrl = backKey,
                    Status = VerificationStatus.Pending
                });

            _fileStorageMock
                .Setup(f => f.GetPresignedReadUrlAsync(frontKey, ExpectedPresignedTtl))
                .ReturnsAsync(signedFront);
            _fileStorageMock
                .Setup(f => f.GetPresignedReadUrlAsync(backKey, ExpectedPresignedTtl))
                .ReturnsAsync(signedBack);

            // Act
            var result = await _verificationService.GetByAgentIdAsync("agent-1");

            // Assert
            result.Should().NotBeNull();
            result!.FrontImageUrl.Should().Be(signedFront);
            result.BackImageUrl.Should().Be(signedBack);
            _fileStorageMock.Verify(f => f.GetPresignedReadUrlAsync(frontKey, ExpectedPresignedTtl), Times.Once);
            _fileStorageMock.Verify(f => f.GetPresignedReadUrlAsync(backKey, ExpectedPresignedTtl), Times.Once);
        }

        [Fact]
        public async Task AgentVerificationService_GetAllAsync_DebeResolverUrlsFirmadasDeCedulaConTtl15Min()
        {
            // Arrange
            const string frontKey = "private://priv-bucket/verifications/front-all.jpg";
            const string backKey = "private://priv-bucket/verifications/back-all.jpg";
            const string signedFront = "https://r2.test/signed/front-all.jpg";
            const string signedBack = "https://r2.test/signed/back-all.jpg";

            _verificationRepoMock
                .Setup(r => r.GetAllAsync())
                .ReturnsAsync(new List<AgentVerification>
                {
                    new()
                    {
                        Id = 2,
                        AgentId = "agent-2",
                        Cedula = "402-1111111-1",
                        CedulaFrontImageUrl = frontKey,
                        CedulaBackImageUrl = backKey,
                        Status = VerificationStatus.Approved
                    }
                });

            _fileStorageMock
                .Setup(f => f.GetPresignedReadUrlAsync(frontKey, ExpectedPresignedTtl))
                .ReturnsAsync(signedFront);
            _fileStorageMock
                .Setup(f => f.GetPresignedReadUrlAsync(backKey, ExpectedPresignedTtl))
                .ReturnsAsync(signedBack);

            // Act
            var result = await _verificationService.GetAllAsync();

            // Assert
            var item = result.Should().ContainSingle().Subject;
            item.FrontImageUrl.Should().Be(signedFront);
            item.BackImageUrl.Should().Be(signedBack);
        }

        [Fact]
        public async Task AgentVerificationService_GetPendingAsync_DebeResolverUrlsFirmadasDeCedulaConTtl15Min()
        {
            // Arrange
            const string frontKey = "private://priv-bucket/verifications/front-pending.jpg";
            const string backKey = "private://priv-bucket/verifications/back-pending.jpg";
            const string signedFront = "https://r2.test/signed/front-pending.jpg";
            const string signedBack = "https://r2.test/signed/back-pending.jpg";

            _verificationRepoMock
                .Setup(r => r.GetPendingVerificationsAsync())
                .ReturnsAsync(new List<AgentVerification>
                {
                    new()
                    {
                        Id = 3,
                        AgentId = "agent-3",
                        Cedula = "402-2222222-2",
                        CedulaFrontImageUrl = frontKey,
                        CedulaBackImageUrl = backKey,
                        Status = VerificationStatus.Pending
                    }
                });

            _fileStorageMock
                .Setup(f => f.GetPresignedReadUrlAsync(frontKey, ExpectedPresignedTtl))
                .ReturnsAsync(signedFront);
            _fileStorageMock
                .Setup(f => f.GetPresignedReadUrlAsync(backKey, ExpectedPresignedTtl))
                .ReturnsAsync(signedBack);

            // Act
            var result = await _verificationService.GetPendingAsync();

            // Assert
            var item = result.Should().ContainSingle().Subject;
            item.FrontImageUrl.Should().Be(signedFront);
            item.BackImageUrl.Should().Be(signedBack);
        }

        [Fact]
        public async Task AgentVerificationService_GetByAgentIdAsync_DebeConservarUrlsVaciasSinInvocarPresigned()
        {
            // Arrange
            _verificationRepoMock
                .Setup(r => r.GetByAgentIdAsync("agent-empty"))
                .ReturnsAsync(new AgentVerification
                {
                    Id = 4,
                    AgentId = "agent-empty",
                    Cedula = "402-3333333-3",
                    CedulaFrontImageUrl = string.Empty,
                    CedulaBackImageUrl = string.Empty,
                    Status = VerificationStatus.Pending
                });

            // Act
            var result = await _verificationService.GetByAgentIdAsync("agent-empty");

            // Assert
            result.Should().NotBeNull();
            result!.FrontImageUrl.Should().BeEmpty();
            result.BackImageUrl.Should().BeEmpty();
            _fileStorageMock.Verify(
                f => f.GetPresignedReadUrlAsync(It.IsAny<string>(), It.IsAny<TimeSpan?>()),
                Times.Never);
        }

        // ==================== Helpers ====================

        private static ControllerContext CreateControllerContext(string userId, params string[] roles)
        {
            var claims = new List<Claim> { new(ClaimTypes.NameIdentifier, userId) };
            foreach (var role in roles)
            {
                claims.Add(new Claim(ClaimTypes.Role, role));
            }

            var identity = new ClaimsIdentity(claims, "TestAuth");
            var httpContext = new DefaultHttpContext
            {
                User = new ClaimsPrincipal(identity)
            };

            return new ControllerContext { HttpContext = httpContext };
        }
    }
}
