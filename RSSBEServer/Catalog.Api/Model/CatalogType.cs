using System.ComponentModel.DataAnnotations;

namespace RainShineStore.Catalog.Api.Model
{
    public class CatalogType
    {
        public int Id { get; set; }

        [Required]
        public string Type { get; set; }
    }

}
