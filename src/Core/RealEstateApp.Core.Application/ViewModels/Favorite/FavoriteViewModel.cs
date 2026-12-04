using System;
using System.Text.Json.Serialization;

namespace RealEstateApp.Core.Application.ViewModels.Favorite
{
    /// <summary>
    /// ViewModel para mostrar inmuebles favoritos del cliente.
    /// Incluye datos resueltos de la propiedad para evitar consultas adicionales.
    /// </summary>
    public class FavoriteViewModel
    {
        [JsonIgnore]
        public int Id { get; set; }
        public Guid PublicId { get; set; }
        public string ClienteId { get; set; } = string.Empty;

        // Datos de la propiedad
        [JsonIgnore]
        public int PropertyId { get; set; }
        public Guid PropertyPublicId { get; set; }
        public string PropertyCode { get; set; } = string.Empty;
        public decimal PropertyPrice { get; set; }
        public string PropertyTypeName { get; set; } = string.Empty;
        public int PropertyRooms { get; set; }
        public int PropertyBathrooms { get; set; }
        public decimal PropertySizeInMeters { get; set; }
        public string PropertyStatus { get; set; } = string.Empty;
        public bool IsFinanciable { get; set; }
        public string? PropertyMainImage { get; set; }
    }
}
