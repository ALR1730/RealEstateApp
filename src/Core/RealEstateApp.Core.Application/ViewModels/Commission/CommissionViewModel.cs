using System;
using System.Text.Json.Serialization;

namespace RealEstateApp.Core.Application.ViewModels.Commission
{
    public class CommissionViewModel
    {
        [JsonIgnore]
        public int Id { get; set; }
        public Guid PublicId { get; set; }
        public string AgentId { get; set; } = string.Empty;
        public string? AgentName { get; set; }

        [JsonIgnore]
        public int PropertyId { get; set; }
        public Guid PropertyPublicId { get; set; }
        public string? PropertyCode { get; set; }
        public string? PropertyName { get; set; }

        [JsonIgnore]
        public int OfferId { get; set; }
        public Guid OfferPublicId { get; set; }
        public decimal SalePrice { get; set; }
        public decimal Rate { get; set; }
        public decimal Amount { get; set; }
        public string Status { get; set; } = string.Empty;
        public DateTime Created { get; set; }
    }
}