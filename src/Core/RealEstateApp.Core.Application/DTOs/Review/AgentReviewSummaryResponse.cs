namespace RealEstateApp.Core.Application.DTOs.Review
{
    public class AgentReviewSummaryResponse
    {
        public int ReviewCount { get; set; }
        public double AverageRating { get; set; }
        public int FiveStars { get; set; }
        public int FourStars { get; set; }
        public int ThreeStars { get; set; }
        public int TwoStars { get; set; }
        public int OneStar { get; set; }
    }
}
