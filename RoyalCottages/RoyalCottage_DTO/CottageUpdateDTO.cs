using Microsoft.AspNetCore.Http;
using System.ComponentModel.DataAnnotations;

namespace RoyalCottage_DTO
{
    public class CottageUpdateDTO
    {
        [Required]
        public int Id { get; set; }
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

        // Additional images to upload
        public List<IFormFile> Images { get; set; } = new();

        // Existing gallery images to remove
        public List<int> ImageIdsToDelete { get; set; } = new();

        // Existing gallery image to make primary
        public int? PrimaryImageId { get; set; }

        // Index of a newly uploaded image to make primary
        public int? PrimaryImageIndex { get; set; }

        public List<CottageImageDTO> ExistingImages { get; set; } = new();

        // Amenities submitted as JSON through multipart/form-data
        public string AmenitiesJson { get; set; } = "[]";
    }
}
