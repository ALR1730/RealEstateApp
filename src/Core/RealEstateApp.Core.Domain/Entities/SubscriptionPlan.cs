using System;
using System.Collections.Generic;
using RealEstateApp.Core.Domain.Common;

namespace RealEstateApp.Core.Domain.Entities
{
    /// <summary>
    /// Plan de suscripción para agentes inmobiliarios (Gratuito, Pro, Premium).
    /// </summary>
    public class SubscriptionPlan : AuditableBaseEntity, IHasPublicId
    {
        public Guid PublicId { get; set; } = Guid.CreateVersion7();
        public string Name { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public decimal MonthlyPrice { get; set; }
        public int MaxActiveProperties { get; set; }
        public int MaxFeaturedProperties { get; set; }
        public bool Allows3DTours { get; set; } = true;
        public bool AllowsVideo { get; set; } = true;
        public bool IsActive { get; set; } = true;

        /// <summary>
        /// Porcentaje de comisión del agente asociado a este plan (ej. 5.00 = 5%).
        /// Si es null o cero se usa el default global.
        /// </summary>
        public decimal? CommissionPercentage { get; set; }

        public ICollection<AgentSubscription>? Subscriptions { get; set; }
    }
}
