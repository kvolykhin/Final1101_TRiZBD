using System;
using System.Collections.Generic;

namespace ChudoObuvApp.Models;

public partial class Product
{
    public int ProductId { get; set; }

    public int CategoryId { get; set; }

    public int SubcategoryId { get; set; }

    public int ManufacturerId { get; set; }

    public string Name { get; set; } = null!;

    public string? ImagePath { get; set; }

    public string Composition { get; set; } = null!;

    public string Description { get; set; } = null!;

    public decimal Price { get; set; }

    public virtual Category Category { get; set; } = null!;

    public virtual Manufacturer Manufacturer { get; set; } = null!;

    public virtual ICollection<ProductStock> ProductStocks { get; set; } = new List<ProductStock>();

    public virtual Subcategory Subcategory { get; set; } = null!;
}
