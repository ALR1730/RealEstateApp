namespace RealEstateApp.Core.Application.Settings
{
    /// <summary>
    /// Configuración de pasarela de pagos y verificación de webhooks (sección "Payments").
    /// </summary>
    public class PaymentSettings
    {
        public string Provider { get; set; } = "Simulator";
        public string StripeSecretKey { get; set; } = string.Empty;
        public string StripeWebhookSecret { get; set; } = string.Empty;
        public string GenericWebhookSecret { get; set; } = string.Empty;
        public bool AllowDemoModeInProduction { get; set; } = false;
        public int WebhookToleranceSeconds { get; set; } = 300;
    }
}
