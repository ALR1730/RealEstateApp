using System;
using System.Collections.Generic;

namespace RealEstateApp.Core.Application.DTOs.Subscription
{
    public class AgentSubscriptionResponse
    {
        public int Id { get; set; }
        public string AgentId { get; set; } = string.Empty;
        public int SubscriptionPlanId { get; set; }
        public Guid PlanPublicId { get; set; }
        public string PlanName { get; set; } = string.Empty;
        public decimal MonthlyPrice { get; set; }
        public int MaxActiveProperties { get; set; }
        public int MaxFeaturedProperties { get; set; }
        public bool Allows3DTours { get; set; }
        public bool AllowsVideo { get; set; }
        public decimal? CommissionPercentage { get; set; }

        public DateTime StartDate { get; set; }
        public DateTime? EndDate { get; set; }
        public bool IsActive { get; set; }
        public bool AutoRenew { get; set; }
    }

    public class AgentSubscriptionDashboardResponse
    {
        public AgentSubscriptionResponse? CurrentSubscription { get; set; }
        public List<SubscriptionPlanResponse> AvailablePlans { get; set; } = new();
        public int CurrentActivePropertiesCount { get; set; }
        public int MaxAllowedProperties { get; set; }
        public bool CanCreateMoreProperties => CurrentActivePropertiesCount < MaxAllowedProperties;
    }
}
