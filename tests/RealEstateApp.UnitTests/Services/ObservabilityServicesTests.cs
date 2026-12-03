using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using FluentAssertions;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using RealEstateApp.Core.Application.DTOs.Payment;
using RealEstateApp.Infrastructure.Shared.Services;
using Xunit;

namespace RealEstateApp.UnitTests.Services
{
    public class ObservabilityServicesTests
    {
        private sealed class FakeLogger<T> : ILogger<T>
        {
            public List<(LogLevel Level, string Message, string? StateText)> Entries { get; } = new();

            public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

            public bool IsEnabled(LogLevel logLevel) => true;

            public void Log<TState>(
                LogLevel logLevel,
                EventId eventId,
                TState state,
                Exception? exception,
                Func<TState, Exception?, string> formatter)
            {
                var message = formatter(state, exception);
                Entries.Add((logLevel, message, state?.ToString()));
            }
        }

        [Fact]
        public async Task EmailService_ConstructorSinParametrosYConConfiguration_DebenSerRetrocompatibles()
        {
            // Arrange
            var emptyConfig = new ConfigurationBuilder().Build();
            var sinArgs = new EmailService();
            var soloConfig = new EmailService(emptyConfig);

            // Act
            Func<Task> actSinArgs = () => sinArgs.SendAsync("cliente@test.com", "Asunto", "Contenido");
            Func<Task> actSoloConfig = () => soloConfig.SendAsync("cliente@test.com", "Asunto", "Contenido");

            // Assert
            await actSinArgs.Should().NotThrowAsync();
            await actSoloConfig.Should().NotThrowAsync();
        }

        [Fact]
        public async Task EmailService_SendAsync_DebeRegistrarWarningSinLanzarExcepcion_CuandoConfigurationEsNula()
        {
            // Arrange
            var logger = new FakeLogger<EmailService>();
            var sut = new EmailService(configuration: null, logger: logger);

            // Act
            Func<Task> act = () => sut.SendAsync("cliente@test.com", "Bienvenida", "Hola");

            // Assert
            await act.Should().NotThrowAsync();
            logger.Entries.Should().Contain(e => e.Level == LogLevel.Warning);
        }

        [Fact]
        public async Task EmailService_SendAsync_DebeRegistrarWarningSinLanzarExcepcion_CuandoFaltaConfiguracionSmtp()
        {
            // Arrange
            var emptyConfig = new ConfigurationBuilder().Build();
            var logger = new FakeLogger<EmailService>();
            var sut = new EmailService(emptyConfig, logger);

            // Act
            Func<Task> act = () => sut.SendAsync("agente@test.com", "Notificación", "Nueva oferta");

            // Assert
            await act.Should().NotThrowAsync();
            logger.Entries.Should().Contain(e => e.Level == LogLevel.Warning);
        }

        [Theory]
        [InlineData("no-es-numero")]
        [InlineData("0")]
        [InlineData("-587")]
        [InlineData("70000")]
        [InlineData("")]
        public async Task EmailService_SendAsync_DebeRegistrarWarningSinExponerSecretos_CuandoSmtpPortEsInvalido(string invalidPort)
        {
            // Arrange
            const string smtpSecret = "SmtpSuperSecretPassword!99";
            var config = new ConfigurationBuilder()
                .AddInMemoryCollection(new Dictionary<string, string?>
                {
                    ["Smtp:Host"] = "smtp.example.com",
                    ["Smtp:Port"] = invalidPort,
                    ["Smtp:User"] = "noreply@example.com",
                    ["Smtp:Pass"] = smtpSecret
                })
                .Build();

            var logger = new FakeLogger<EmailService>();
            var sut = new EmailService(config, logger);

            // Act
            Func<Task> act = () => sut.SendAsync("usuario@test.com", "Alerta", "Mensaje");

            // Assert
            await act.Should().NotThrowAsync();
            logger.Entries.Should().Contain(e => e.Level == LogLevel.Warning);
            logger.Entries.Select(e => e.Message).Should().AllSatisfy(msg =>
                msg.Should().NotContain(smtpSecret));
        }

        [Fact]
        public async Task PaymentService_ConstructorSinParametros_DebeSerRetrocompatible()
        {
            // Arrange
            var sut = new PaymentService();
            var request = new PaymentRequest
            {
                Amount = 15000m,
                Currency = "DOP",
                Description = "Separación propiedad",
                ClienteId = "cliente-1",
                PropertyId = 10
            };

            // Act
            var paymentResult = await sut.ProcessPaymentAsync(request);
            var refundResult = await sut.RefundPaymentAsync(paymentResult.TransactionId);

            // Assert
            paymentResult.Should().NotBeNull();
            paymentResult.Success.Should().BeTrue();
            refundResult.Should().NotBeNull();
            refundResult.Success.Should().BeTrue();
        }

        [Fact]
        public async Task PaymentService_ProcessPaymentAsync_DebeRetornarRespuestaExitosaYRegistrarLogInformationSinSecretos()
        {
            // Arrange
            var logger = new FakeLogger<PaymentService>();
            var sut = new PaymentService(logger);
            var request = new PaymentRequest
            {
                Amount = 25000.50m,
                Currency = "DOP",
                Description = "Separación apartamento torre norte",
                ClienteId = "cli-007",
                PropertyId = 42
            };

            // Act
            var response = await sut.ProcessPaymentAsync(request);

            // Assert
            response.Should().NotBeNull();
            response.Success.Should().BeTrue();
            response.HasError.Should().BeFalse();
            response.Error.Should().BeNullOrEmpty();
            response.Amount.Should().Be(25000.50m);
            response.TransactionId.Should().NotBeNullOrWhiteSpace();
            response.Message.Should().NotBeNullOrWhiteSpace();
            response.ProcessedAt.Should().NotBe(default);

            logger.Entries.Should().Contain(e => e.Level == LogLevel.Information);
            logger.Entries.Select(e => e.Message).Should().AllSatisfy(msg =>
            {
                msg.Should().NotBeNullOrWhiteSpace();
                msg.Should().NotContainEquivalentOf("Password");
                msg.Should().NotContainEquivalentOf("ApiKey");
                msg.Should().NotContainEquivalentOf("Bearer");
            });
        }

        [Fact]
        public async Task PaymentService_RefundPaymentAsync_DebeRetornarRespuestaExitosaYRegistrarLogInformation()
        {
            // Arrange
            var logger = new FakeLogger<PaymentService>();
            var sut = new PaymentService(logger);
            const string transactionId = "TXN-OBS-20261203";

            // Act
            var response = await sut.RefundPaymentAsync(transactionId);

            // Assert
            response.Should().NotBeNull();
            response.Success.Should().BeTrue();
            response.HasError.Should().BeFalse();
            response.Error.Should().BeNullOrEmpty();
            response.TransactionId.Should().NotBeNullOrWhiteSpace();
            response.Message.Should().NotBeNullOrWhiteSpace();
            response.ProcessedAt.Should().NotBe(default);

            logger.Entries.Should().Contain(e => e.Level == LogLevel.Information);
            logger.Entries.Should().Contain(e =>
                e.Level == LogLevel.Information &&
                e.Message.Contains(transactionId, StringComparison.Ordinal));
        }

        [Fact]
        public async Task PaymentService_ConLoggerNulo_NoDebeLanzarExcepcionAlProcesarNiReembolsar()
        {
            // Arrange
            var sut = new PaymentService(logger: null);
            var request = new PaymentRequest
            {
                Amount = 5000m,
                Currency = "USD",
                Description = "Depósito inicial",
                ClienteId = "cli-008",
                PropertyId = 99
            };

            // Act
            var payment = await sut.ProcessPaymentAsync(request);
            var refund = await sut.RefundPaymentAsync(payment.TransactionId);

            // Assert
            payment.Success.Should().BeTrue();
            refund.Success.Should().BeTrue();
        }
    }
}
