using System;
using System.Collections.Generic;
using System.Text;


namespace RoyalCottage_DTO
{
    public class CottageImageDTO
    {
        public int Id { get; set; }

        public int CottageId { get; set; }

        public string ImageUrl { get; set; } = string.Empty;

        public bool IsPrimary { get; set; }

        public int DisplayOrder { get; set; }
    }
}

