using Microsoft.AspNetCore.Http;
using System.ComponentModel.DataAnnotations;

namespace RoyalCottage_DTO
{
    public class CottageCreateDTO
    {

        // DTO - Data Transfer Object - to transfer data between layers of the application
        [MaxLength(50)]
        [Required]
        public required string Name { get; set; }
        public string? Details { get; set; }
        public double Rate { get; set; }
        public int SqMeters { get; set; }
        public int Occupancy { get; set; }
        // Existing main image URL
        public string? ImageUrl { get; set; }

        // Existing single-image upload (backward compatibility)
        public IFormFile? Image { get; set; }

        // New multiple-image upload
        public List<IFormFile> Images { get; set; } = new();

        // Index of the uploaded image to use as the primary image
        public int PrimaryImageIndex { get; set; } = 0;

        // Amenities submitted as JSON through multipart/form-data
        public string AmenitiesJson { get; set; } = "[]";

    }
}
