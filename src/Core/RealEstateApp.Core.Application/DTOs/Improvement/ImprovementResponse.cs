namespace RealEstateApp.Core.Application.DTOs.Improvement
{
    /// <summary>
    /// ViewModel de lectura para mejoras.
    /// </summary>
    public class ImprovementResponse
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
    }
}
