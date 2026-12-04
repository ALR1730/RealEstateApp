using System;
using System.Collections.Generic;
using System.Security.Claims;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Moq;
using RealEstateApp.Core.Application.Interfaces.Services;
using RealEstateApp.Core.Domain.Entities;
using RealEstateApp.Presentation.WebApi.Controllers.v1;
using Xunit;

namespace RealEstateApp.UnitTests.Controllers
{
    public class AppointmentsControllerTests
    {
        private readonly Mock<IAppointmentService> _appointmentServiceMock;
        private readonly Mock<IPublicIdResolver> _publicIdResolverMock;
        private readonly AppointmentsController _sut;

        public AppointmentsControllerTests()
        {
            _appointmentServiceMock = new Mock<IAppointmentService>();
            _publicIdResolverMock = new Mock<IPublicIdResolver>();
            _sut = new AppointmentsController(_appointmentServiceMock.Object, _publicIdResolverMock.Object);
        }

        private void SetAuthenticatedUser(string userId, params string[] roles)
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

            _sut.ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext { User = principal }
            };
        }

        [Fact]
        public async Task CompleteAppointmentAsync_ShouldReturnUnauthorized_WhenUserIsNotAuthenticated()
        {
            // Arrange
            _sut.ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext()
            };

            // Act
            var result = await _sut.CompleteAppointmentAsync(Guid.CreateVersion7(), "Notas de prueba");

            // Assert
            result.Should().BeOfType<UnauthorizedResult>();
        }

        [Fact]
        public async Task CompleteAppointmentAsync_ShouldInvokeServiceAndReturnOk_WhenAgentIsAuthenticated()
        {
            // Arrange
            const string agentId = "agent-xyz-123";
            const int appointmentId = 42;
            var appointmentPublicId = Guid.CreateVersion7();
            const string notes = "Cliente satisfecho con la visita.";
            SetAuthenticatedUser(agentId, "Agent");

            _publicIdResolverMock
                .Setup(r => r.ResolveIdAsync<PropertyAppointment>(appointmentPublicId, It.IsAny<CancellationToken>()))
                .ReturnsAsync(appointmentId);

            _appointmentServiceMock
                .Setup(s => s.CompleteAppointmentAsync(appointmentId, agentId, notes))
                .Returns(Task.CompletedTask);

            // Act
            var result = await _sut.CompleteAppointmentAsync(appointmentPublicId, notes);

            // Assert
            result.Should().BeOfType<OkObjectResult>();
            _appointmentServiceMock.Verify(s => s.CompleteAppointmentAsync(appointmentId, agentId, notes), Times.Once);
        }
    }
}
