using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Media.Imaging;
using Microsoft.EntityFrameworkCore;
using ChudoObuvApp.Data;
using ChudoObuvApp.Models;

namespace ChudoObuvApp
{
    public partial class ProductDetailWindow : Window
    {
        private readonly ProductCardModel product;
        private List<ProductStockItem> availableStocks = new List<ProductStockItem>();

        public ProductDetailWindow(ProductCardModel selectedProduct)
        {
            InitializeComponent();
            product = selectedProduct;
            LoadDetails();
        }

        private void LoadDetails()
        {
            TitleText.Text = product.HeaderTitle;
            CategoryText.Text = $"Категория: {product.CategoryName}";
            PriceText.Text = product.HasDiscount
                ? $"Цена со скидкой 25%: {product.FinalPrice:N2} ₽ (было {product.BasePrice:N2} ₽)"
                : $"Цена: {product.FinalPrice:N2} ₽";
            CompositionText.Text = $"Состав: {product.Composition}";
            DescriptionText.Text = $"Описание: {product.Description}";

            if (File.Exists(product.ImagePath))
            {
                ProductImage.Source = new BitmapImage(new Uri(product.ImagePath));
            }

            List<string> allSizes = new List<string>();
            using (AppDbContext db = new AppDbContext())
            {
                var stocks = db.ProductStocks
                    .Include(s => s.Size)
                    .Where(s => s.ProductId == product.ProductId)
                    .OrderBy(s => s.Size.SizeValue)
                    .ToList();

                foreach (var s in stocks)
                {
                    allSizes.Add($"{s.Size.SizeValue:0.#}");
                    if (s.AvailableQuantity > 0)
                    {
                        availableStocks.Add(new ProductStockItem
                        {
                            StockId = s.StockId,
                            SizeValue = s.Size.SizeValue,
                            AvailableQuantity = s.AvailableQuantity
                        });
                    }
                }
            }

            AllSizesText.Text = $"Размерный ряд: {string.Join(", ", allSizes)}";
            AvailSizesText.Text = availableStocks.Count > 0
                ? $"Доступные для заказа размеры: {string.Join(", ", availableStocks.Select(x => $"{x.SizeValue:0.#}"))}"
                : "Доступные для заказа размеры: нет в наличии";

            SizeCombo.ItemsSource = availableStocks.Select(x => x.DisplayText).ToList();
            if (availableStocks.Count > 0)
            {
                SizeCombo.SelectedIndex = 0;
            }
        }

        private void AddButton_Click(object sender, RoutedEventArgs e)
        {
            if (SizeCombo.SelectedIndex < 0)
            {
                MessageBox.Show("Выберите доступный размер.", "Предупреждение", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (!int.TryParse(QtyBox.Text.Trim(), out int qty) || qty <= 0)
            {
                MessageBox.Show("Введите корректное положительное число пар.", "Ошибка ввода", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            ProductStockItem stock = availableStocks[SizeCombo.SelectedIndex];
            if (qty > stock.AvailableQuantity)
            {
                MessageBox.Show($"Недостаточно товара. Доступно: {stock.AvailableQuantity} пар.", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            if (AppSession.TargetOrderIdForAdd.HasValue)
            {
                int orderId = AppSession.TargetOrderIdForAdd.Value;
                using (AppDbContext db = new AppDbContext())
                {
                    db.OrderItems.Add(new OrderItem
                    {
                        OrderId = orderId,
                        StockId = stock.StockId,
                        Quantity = qty,
                        UnitPrice = product.FinalPrice
                    });

                    var dbStock = db.ProductStocks.First(s => s.StockId == stock.StockId);
                    dbStock.AvailableQuantity -= qty;
                    db.SaveChanges();
                }

                MessageBox.Show($"Позиция добавлена в заказ №{orderId}.", "Успех", MessageBoxButton.OK, MessageBoxImage.Information);
                this.Close();
                return;
            }

            CartItem existing = AppSession.Cart.FirstOrDefault(x => x.StockId == stock.StockId);
            if (existing != null)
            {
                if (existing.Quantity + qty > stock.AvailableQuantity)
                {
                    MessageBox.Show("Суммарное количество в корзине превышает остаток.", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                    return;
                }
                existing.Quantity += qty;
            }
            else
            {
                AppSession.Cart.Add(new CartItem
                {
                    StockId = stock.StockId,
                    ProductTitle = product.HeaderTitle,
                    SizeValue = stock.SizeValue,
                    Quantity = qty,
                    UnitPrice = product.FinalPrice
                });
            }

            MessageBox.Show("Товар добавлен в заказ.", "Информация", MessageBoxButton.OK, MessageBoxImage.Information);
            this.Close();
        }

        private void BackButton_Click(object sender, RoutedEventArgs e)
        {
            this.Close();
        }
    }
}
