namespace RainShineStore.Catalog.Api.Model
{
    /// <summary>Full catalog snapshot returned by GET /api/catalog/sync/snapshot.</summary>
    public class CatalogSyncSnapshot
    {
        public DateTime GeneratedAt { get; set; }
        public int TotalCount { get; set; }
        public List<CatalogSyncItem> Items { get; set; } = [];
    }

    /// <summary>Flat projection of a catalog item used by the sync snapshot endpoint.</summary>
    public class CatalogSyncItem
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Description { get; set; }
        public decimal Price { get; set; }
        public decimal SalePrice { get; set; }
        public bool IsOnSale { get; set; }
        public string PictureUrl { get; set; }
        public string PictureFileName { get; set; }
        public int CatalogTypeId { get; set; }
        public int CatalogBrandId { get; set; }
        public int AvailableStock { get; set; }
        public int RestockThreshold { get; set; }
        public int MaxStockThreshold { get; set; }
        public DateTime DateAdded { get; set; }
        public int OrderCount { get; set; }
    }

}
