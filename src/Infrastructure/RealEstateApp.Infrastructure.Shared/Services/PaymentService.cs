using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using RealEstateApp.Core.Application.DTOs.Payment;
using RealEstateApp.Core.Application.Interfaces.Services;

namespace RealEstateApp.Infrastructure.Shared.Services
{
    /// <summary>
    /// Simulador de pasarela de pagos para desarrollo.
    /// En producción, reemplazar con un SDK real (Stripe, PayPal, etc.).
    /// Procesa el cobro del MontoSeparacion al aceptar/proponer una separación.
    /// </summary>
    public class PaymentService : IPaymentService
    {
        private readonly ILogger<PaymentService> _logger;

        public PaymentService(ILogger<PaymentService>? logger = null)
        {
            _logger = logger ?? NullLogger<PaymentService>.Instance;
        }

        /// <summary>
        /// Simula el procesamiento de un pago.
        /// Siempre retorna éxito en modo desarrollo.
        /// </summary>
        public Task<PaymentResponse> ProcessPaymentAsync(PaymentRequest request)
        {
            var response = new PaymentResponse
            {
                Success = true,
                TransactionId = $"TXN-{Guid.NewGuid():N}".ToUpper()[..20],
                Message = $"Pago de separación procesado exitosamente por {request.Amount:C} {request.Currency}",
                ProcessedAt = DateTime.UtcNow,
                Amount = request.Amount,
                HasError = false
            };

            _logger.LogInformation(
                "Pago simulado procesado. TransactionId: {TransactionId}, Amount: {Amount}, Currency: {Currency}, ClientId: {ClientId}, PropertyId: {PropertyId}",
                response.TransactionId,
                request.Amount,
                request.Currency,
                request.ClienteId,
                request.PropertyId);

            return Task.FromResult(response);
        }

        /// <summary>
        /// Simula el reembolso de una transacción.
        /// </summary>
        public Task<PaymentResponse> RefundPaymentAsync(string transactionId)
        {
            var response = new PaymentResponse
            {
                Success = true,
                TransactionId = transactionId,
                Message = $"Reembolso procesado exitosamente para la transacción {transactionId}",
                ProcessedAt = DateTime.UtcNow,
                HasError = false
            };

            _logger.LogInformation(
                "Reembolso simulado procesado. TransactionId: {TransactionId}",
                transactionId);

            return Task.FromResult(response);
        }
    }
}
