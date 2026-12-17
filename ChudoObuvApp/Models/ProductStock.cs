using System;
using System.Collections.Generic;

namespace ChudoObuvApp.Models;

public partial class ProductStock
{
    public int StockId { get; set; }

    public int ProductId { get; set; }

    public int SizeId { get; set; }

    public int AvailableQuantity { get; set; }

    public virtual ICollection<OrderItem> OrderItems { get; set; } = new List<OrderItem>();

    public virtual Product Product { get; set; } = null!;

    public virtual Size Size { get; set; } = null!;
}
