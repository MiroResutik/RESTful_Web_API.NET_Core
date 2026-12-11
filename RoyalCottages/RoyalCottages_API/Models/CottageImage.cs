
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace RoyalCottages_API.Models
{
    public class CottageImage
    {
        [Key]
        public int Id { get; set; }

        [Required]
        public int CottageId { get; set; }

        [Required]
        [MaxLength(1000)]
        public string ImageUrl { get; set; } = string.Empty;

        public bool IsPrimary { get; set; } = false;

        public int DisplayOrder { get; set; } = 0;

        public DateTime CreatedDate { get; set; } = DateTime.UtcNow;

        [ForeignKey(nameof(CottageId))]
        public Cottage Cottage { get; set; } = null!;
    }
}
