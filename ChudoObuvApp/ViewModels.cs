using System;
using System.Collections.Generic;
using System.Windows.Media;
using ChudoObuvApp.Models;

namespace ChudoObuvApp.Models
{
    public partial class User
    {
        public string FullName
        {
            get { return $"{LastName} {FirstName} {MiddleName}".Trim(); }
        }
    }
}

namespace ChudoObuvApp
{
    public static class AppSession
    {
        public static User CurrentUser { get; set; }
        public static List<CartItem> Cart { get; set; } = new List<CartItem>();
        public static int? TargetOrderIdForAdd { get; set; }
    }

    public class ProductCardModel
    {
        public int ProductId { get; set; }
        public string CategoryName { get; set; }
        public string ManufacturerName { get; set; }
        public string Name { get; set; }
        public string ImagePath { get; set; }
        public string Composition { get; set; }
        public string Description { get; set; }
        public decimal BasePrice { get; set; }
        public decimal FinalPrice { get; set; }
        public bool HasDiscount { get; set; }
        public int TotalQuantity { get; set; }

        public string HeaderTitle
        {
            get { return $"{ManufacturerName} | {Name}"; }
        }

        public string QuantityStatusText
        {
            get { return TotalQuantity > 5 ? "Количество: много" : "Количество: мало"; }
        }

        public string PriceDisplayText
        {
            get
            {
                if (HasDiscount)
                {
                    return $"Цена: {FinalPrice:N2} ₽\n(скидка 25%)";
                }
                return $"Цена: {FinalPrice:N2} ₽";
            }
        }

        public Brush CardBackground
        {
            get
            {
                if (TotalQuantity <= 3)
                {
                    return (Brush)new BrushConverter().ConvertFromString("#ff8080");
                }
                return Brushes.White;
            }
        }
    }

    public class ProductStockItem
    {
        public int StockId { get; set; }
        public decimal SizeValue { get; set; }
        public int AvailableQuantity { get; set; }

        public string DisplayText
        {
            get { return $"Размер {SizeValue:0.#} (в наличии: {AvailableQuantity} шт.)"; }
        }
    }

    public class CartItem
    {
        public int StockId { get; set; }
        public string ProductTitle { get; set; }
        public decimal SizeValue { get; set; }
        public int Quantity { get; set; }
        public decimal UnitPrice { get; set; }

        public decimal TotalPrice
        {
            get { return Quantity * UnitPrice; }
        }
    }

    public class OrderSummaryModel
    {
        public int OrderId { get; set; }
        public DateTime OrderDate { get; set; }
        public string ClientFullName { get; set; }
        public decimal TotalAmount { get; set; }
    }

    public class OrderDetailRow
    {
        public int OrderItemId { get; set; }
        public string ModelDisplay { get; set; }
        public decimal SizeValue { get; set; }
        public int Quantity { get; set; }
        public decimal UnitPrice { get; set; }
        public decimal RowTotal { get; set; }
    }
}
