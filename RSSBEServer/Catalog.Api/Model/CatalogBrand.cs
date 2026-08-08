using System.ComponentModel.DataAnnotations;

namespace RainShineStore.Catalog.Api.Model
{
    public class CatalogBrand
    {
        public int Id { get; set; }

        [Required]
        public string Brand { get; set; }
    }
}
