using System;
using System.Collections.Generic;
using System.Reflection;
using System.Security.Claims;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using Moq;
using RealEstateApp.Core.Application.Interfaces.Services;
using RealEstateApp.Core.Application.ViewModels.Account;
using RealEstateApp.Core.Application.ViewModels.LeadPipeline;
using RealEstateApp.Core.Domain.Entities;
using RealEstateApp.Core.Domain.Exceptions;
using RealEstateApp.Presentation.WebApi.Controllers.v1;
using Xunit;

namespace RealEstateApp.UnitTests.Controllers
{
    public class ComplianceAndSecurityFixesTests
    {
        private static ControllerContext CreateControllerContext(string userId, params string[] roles)
        {
            var claims = new List<Claim>
            {
                new Claim(ClaimTypes.NameIdentifier, userId)
            };

            foreach (var role in roles)
            {
                claims.Add(new Claim(ClaimTypes.Role, role));
            }

            var identity = new ClaimsIdentity(claims, "TestAuth");
            var principal = new ClaimsPrincipal(identity);
            var httpContext = new DefaultHttpContext { User = principal };
            httpContext.Request.Scheme = "https";
            httpContext.Request.Host = new HostString("api.realestateapp.test");

            return new ControllerContext
            {
                HttpContext = httpContext
            };
        }

        [Fact]
        public async Task LeadsController_GetById_DebeRetornarForbid_CuandoLeadPerteneceAOtroAgente()
        {
            // Arrange
            var leadPublicId = Guid.CreateVersion7();
            var resolverMock = new Mock<IPublicIdResolver>();
            resolverMock.Setup(r => r.ResolveIdAsync<LeadPipeline>(leadPublicId, It.IsAny<CancellationToken>())).ReturnsAsync(10);

            var leadServiceMock = new Mock<ILeadPipelineService>();
            leadServiceMock.Setup(s => s.GetByIdAsync(10))
                .ReturnsAsync(new LeadPipelineDto { Id = 10, PublicId = leadPublicId, AgentId = "agent-owner", LeadName = "Prospecto A" });

            var controller = new LeadsController(leadServiceMock.Object, resolverMock.Object)
            {
                ControllerContext = CreateControllerContext("agent-attacker", "Agent")
            };

            // Act
            var result = await controller.GetById(leadPublicId);

            // Assert
            result.Should().BeOfType<ForbidResult>();
        }

        [Fact]
        public async Task LeadsController_Update_DebeRetornarForbid_CuandoLeadPerteneceAOtroAgente()
        {
            // Arrange
            var leadPublicId = Guid.CreateVersion7();
            var resolverMock = new Mock<IPublicIdResolver>();
            resolverMock.Setup(r => r.ResolveIdAsync<LeadPipeline>(leadPublicId, It.IsAny<CancellationToken>())).ReturnsAsync(11);

            var leadServiceMock = new Mock<ILeadPipelineService>();
            leadServiceMock.Setup(s => s.GetByIdAsync(11))
                .ReturnsAsync(new LeadPipelineDto { Id = 11, PublicId = leadPublicId, AgentId = "agent-owner", LeadName = "Prospecto B" });

            var controller = new LeadsController(leadServiceMock.Object, resolverMock.Object)
            {
                ControllerContext = CreateControllerContext("agent-attacker", "Agent")
            };

            // Act
            var result = await controller.Update(leadPublicId, new UpdateLeadRequest { LeadName = "Modificado" });

            // Assert
            result.Should().BeOfType<ForbidResult>();
            leadServiceMock.Verify(s => s.UpdateAsync(It.IsAny<int>(), It.IsAny<UpdateLeadRequest>()), Times.Never);
        }

        [Fact]
        public async Task LeadsController_Delete_DebeRetornarForbid_CuandoLeadPerteneceAOtroAgente()
        {
            // Arrange
            var leadPublicId = Guid.CreateVersion7();
            var resolverMock = new Mock<IPublicIdResolver>();
            resolverMock.Setup(r => r.ResolveIdAsync<LeadPipeline>(leadPublicId, It.IsAny<CancellationToken>())).ReturnsAsync(12);

            var leadServiceMock = new Mock<ILeadPipelineService>();
            leadServiceMock.Setup(s => s.GetByIdAsync(12))
                .ReturnsAsync(new LeadPipelineDto { Id = 12, PublicId = leadPublicId, AgentId = "agent-owner", LeadName = "Prospecto C" });

            var controller = new LeadsController(leadServiceMock.Object, resolverMock.Object)
            {
                ControllerContext = CreateControllerContext("agent-attacker", "Agent")
            };

            // Act
            var result = await controller.Delete(leadPublicId);

            // Assert
            result.Should().BeOfType<ForbidResult>();
            leadServiceMock.Verify(s => s.DeleteAsync(It.IsAny<int>()), Times.Never);
        }

        [Fact]
        public async Task LeadsController_GetById_DebeRetornarOk_CuandoLeadPerteneceAlAgenteAutenticado()
        {
            // Arrange
            var leadPublicId = Guid.CreateVersion7();
            var resolverMock = new Mock<IPublicIdResolver>();
            resolverMock.Setup(r => r.ResolveIdAsync<LeadPipeline>(leadPublicId, It.IsAny<CancellationToken>())).ReturnsAsync(15);

            var expectedLead = new LeadPipelineDto { Id = 15, PublicId = leadPublicId, AgentId = "agent-owner", LeadName = "Prospecto Propio" };
            var leadServiceMock = new Mock<ILeadPipelineService>();
            leadServiceMock.Setup(s => s.GetByIdAsync(15)).ReturnsAsync(expectedLead);

            var controller = new LeadsController(leadServiceMock.Object, resolverMock.Object)
            {
                ControllerContext = CreateControllerContext("agent-owner", "Agent")
            };

            // Act
            var result = await controller.GetById(leadPublicId);

            // Assert
            var okResult = result.Should().BeOfType<OkObjectResult>().Subject;
            okResult.Value.Should().BeEquivalentTo(expectedLead);
        }

        [Fact]
        public async Task DocumentsController_GetByProperty_DebeRetornar403Json_CuandoServiceLanzaValidationException()
        {
            // Arrange
            var propertyPublicId = Guid.CreateVersion7();
            var resolverMock = new Mock<IPublicIdResolver>();
            resolverMock.Setup(r => r.ResolveIdAsync<Property>(propertyPublicId, It.IsAny<CancellationToken>())).ReturnsAsync(7);

            var docServiceMock = new Mock<IPropertyDocumentService>();
            docServiceMock.Setup(s => s.GetByPropertyIdAsync(7, "agent-2", false))
                .ThrowsAsync(new ValidationException("No tiene permiso para consultar documentos de esta propiedad."));

            var controller = new DocumentsController(docServiceMock.Object, resolverMock.Object)
            {
                ControllerContext = CreateControllerContext("agent-2", "Agent")
            };

            // Act
            var result = await controller.GetByProperty(propertyPublicId);

            // Assert
            var statusResult = result.Should().BeOfType<ObjectResult>().Subject;
            statusResult.StatusCode.Should().Be(StatusCodes.Status403Forbidden);
        }

        [Fact]
        public async Task DocumentsController_Delete_DebeRetornar403Json_CuandoServiceLanzaValidationException()
        {
            // Arrange
            var documentPublicId = Guid.CreateVersion7();
            var resolverMock = new Mock<IPublicIdResolver>();
            resolverMock.Setup(r => r.ResolveIdAsync<PropertyDocument>(documentPublicId, It.IsAny<CancellationToken>())).ReturnsAsync(9);

            var docServiceMock = new Mock<IPropertyDocumentService>();
            docServiceMock.Setup(s => s.DeleteAsync(9, "agent-2", false))
                .ThrowsAsync(new ValidationException("No tiene permiso para eliminar este documento."));

            var controller = new DocumentsController(docServiceMock.Object, resolverMock.Object)
            {
                ControllerContext = CreateControllerContext("agent-2", "Agent")
            };

            // Act
            var result = await controller.Delete(documentPublicId);

            // Assert
            var statusResult = result.Should().BeOfType<ObjectResult>().Subject;
            statusResult.StatusCode.Should().Be(StatusCodes.Status403Forbidden);
        }

        [Fact]
        public void OffersController_AccionesDeOfertasRecibidas_DebenPermitirRolOwnerYAgent()
        {
            // Arrange
            var methodNames = new[]
            {
                nameof(OffersController.GetReceivedOffersAsync),
                nameof(OffersController.AcceptOfferAsync),
                nameof(OffersController.RejectOfferAsync),
                nameof(OffersController.CounterOfferAsync)
            };

            foreach (var methodName in methodNames)
            {
                // Act
                var method = typeof(OffersController).GetMethod(methodName);
                var authorizeAttr = method?.GetCustomAttribute<AuthorizeAttribute>();

                // Assert
                method.Should().NotBeNull($"el método {methodName} debe existir en OffersController");
                authorizeAttr.Should().NotBeNull($"el método {methodName} debe estar protegido con [Authorize]");
                var roles = authorizeAttr!.Roles!.Split(',');
                roles.Should().Contain(new[] { "Agent", "Owner" });
            }
        }

        [Fact]
        public async Task AccountController_ForgotPassword_DebeUsarFrontendUrlConfigurado_ComoOrigin()
        {
            // Arrange
            var accountServiceMock = new Mock<IAccountService>();
            var activityServiceMock = new Mock<IUserActivityService>();
            var configuration = new ConfigurationBuilder()
                .AddInMemoryCollection(new Dictionary<string, string?>
                {
                    ["FRONTEND_URL"] = "https://realestateapp-client.onrender.com/"
                })
                .Build();

            var request = new ForgotPasswordRequest { Email = "client@realestate.com" };
            accountServiceMock.Setup(s => s.ForgotPasswordAsync(request, It.IsAny<string>()))
                .ReturnsAsync("Enviado");

            var controller = new AccountController(accountServiceMock.Object, activityServiceMock.Object, configuration)
            {
                ControllerContext = CreateControllerContext("user-1", "Client")
            };

            // Act
            var result = await controller.ForgotPasswordAsync(request);

            // Assert
            result.Should().BeOfType<OkObjectResult>();
            accountServiceMock.Verify(
                s => s.ForgotPasswordAsync(request, "https://realestateapp-client.onrender.com"),
                Times.Once);
        }
    }
}
