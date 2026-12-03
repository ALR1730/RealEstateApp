namespace RealEstateApp.Core.Application.DTOs.Payment
{
    /// <summary>
    /// Resultado de consulta de idempotencia para una petición identificada por clave, usuario y ruta.
    /// </summary>
    public class IdempotencyLookupResult
    {
        public bool Found { get; set; }
        public bool HasPayloadConflict { get; set; }
        public int StatusCode { get; set; }
        public string ResponsePayload { get; set; } = string.Empty;
    }
}
