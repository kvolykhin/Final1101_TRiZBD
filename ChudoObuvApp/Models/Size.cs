using System;
using System.Collections.Generic;

namespace ChudoObuvApp.Models;

public partial class Size
{
    public int SizeId { get; set; }

    public decimal SizeValue { get; set; }

    public virtual ICollection<ProductStock> ProductStocks { get; set; } = new List<ProductStock>();
}
