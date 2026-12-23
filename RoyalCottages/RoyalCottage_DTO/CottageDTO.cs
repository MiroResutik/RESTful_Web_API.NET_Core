using System.ComponentModel.DataAnnotations;

namespace RoyalCottage_DTO
{
    public class CottageDTO
    {

        public int Id { get; set; }
        [Required]
        public required string Name { get; set; }
        public string? Details { get; set; }
        public double Rate { get; set; }
        public int SqMeters { get; set; }
        public int Occupancy { get; set; }
        // Main cottage image
        public string? ImageUrl { get; set; }

        // Complete cottage image gallery
        public List<CottageImageDTO> Images { get; set; } = new();

        // Cottage amenities
        public List<CottageAmenitiesDTO> Amenities { get; set; } = new();

    }
}
