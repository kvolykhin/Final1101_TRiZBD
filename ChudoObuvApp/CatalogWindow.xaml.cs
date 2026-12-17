using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Input;
using Microsoft.EntityFrameworkCore;
using ChudoObuvApp.Data;
using ChudoObuvApp.Models;

namespace ChudoObuvApp
{
    public partial class CatalogWindow : Window
    {
        public CatalogWindow()
        {
            InitializeComponent();
            SetupUserAccess();
            LoadProducts();
        }

        private void SetupUserAccess()
        {
            if (AppSession.CurrentUser != null)
            {
                string role = AppSession.CurrentUser.Role?.RoleName ?? "";
                UserFioText.Text = $"{AppSession.CurrentUser.FullName} ({role})";
                FilterPanel.Visibility = Visibility.Visible;
                CartButton.Visibility = Visibility.Visible;
                UpdateCartButtonText();

                if (role == "Менеджер" || role == "Администратор")
                {
                    OrdersButton.Visibility = Visibility.Visible;
                }

                List<string> categories = new List<string> { "Все категории" };
                using (AppDbContext db = new AppDbContext())
                {
                    categories.AddRange(db.Categories.OrderBy(c => c.CategoryName).Select(c => c.CategoryName).ToList());
                }
                CategoryFilterBox.ItemsSource = categories;
                CategoryFilterBox.SelectedIndex = 0;
            }
            else
            {
                UserFioText.Text = "Неавторизованный пользователь";
                LogoutButton.Content = "Войти";
            }
        }

        public void UpdateCartButtonText()
        {
            CartButton.Content = $"Корзина ({AppSession.Cart.Sum(x => x.Quantity)})";
        }

        private void Filter_Changed(object sender, EventArgs e)
        {
            if (IsLoaded)
            {
                LoadProducts();
            }
        }

        public void LoadProducts()
        {
            string selectedCat = CategoryFilterBox.SelectedItem as string ?? "Все категории";
            string search = (SearchBox.Text ?? string.Empty).Trim().ToLower();
            string baseDir = AppDomain.CurrentDomain.BaseDirectory;
            string placeholder = Path.Combine(baseDir, "Resources", "picture.png");

            DateTime today = DateTime.Today;
            DateTime firstDayCurrent = new DateTime(today.Year, today.Month, 1);
            DateTime lastDayPrev = firstDayCurrent.AddDays(-1);
            DateOnly prevStart = DateOnly.FromDateTime(new DateTime(lastDayPrev.Year, lastDayPrev.Month, 1));
            DateOnly prevEnd = DateOnly.FromDateTime(lastDayPrev);

            List<ProductCardModel> cards = new List<ProductCardModel>();

            using (AppDbContext db = new AppDbContext())
            {
                IQueryable<Product> query = db.Products
                    .Include(p => p.Category)
                    .Include(p => p.Manufacturer)
                    .Include(p => p.ProductStocks);

                if (selectedCat != "Все категории")
                {
                    query = query.Where(p => p.Category.CategoryName == selectedCat);
                }

                if (!string.IsNullOrEmpty(search))
                {
                    query = query.Where(p => p.Name.ToLower().Contains(search) || p.Description.ToLower().Contains(search));
                }

                foreach (Product p in query.ToList())
                {
                    bool hasOrdersPrevMonth = db.OrderItems.Any(oi =>
                        oi.Stock.ProductId == p.ProductId &&
                        oi.Order.OrderDate >= prevStart &&
                        oi.Order.OrderDate <= prevEnd);

                    bool discount = !hasOrdersPrevMonth;
                    decimal finalPrice = discount ? Math.Round(p.Price * 0.75m, 2) : p.Price;
                    string imgPath = Path.Combine(baseDir, "Resources", "Images", p.ImagePath ?? "");

                    cards.Add(new ProductCardModel
                    {
                        ProductId = p.ProductId,
                        CategoryName = p.Category.CategoryName,
                        ManufacturerName = p.Manufacturer.ManufacturerName,
                        Name = p.Name,
                        ImagePath = File.Exists(imgPath) ? imgPath : placeholder,
                        Composition = p.Composition,
                        Description = p.Description,
                        BasePrice = p.Price,
                        FinalPrice = finalPrice,
                        HasDiscount = discount,
                        TotalQuantity = p.ProductStocks.Sum(s => s.AvailableQuantity)
                    });
                }
            }

            if (SortFilterBox.SelectedIndex == 1)
                cards = cards.OrderBy(x => x.FinalPrice).ToList();
            else if (SortFilterBox.SelectedIndex == 2)
                cards = cards.OrderByDescending(x => x.FinalPrice).ToList();

            ProductsListBox.ItemsSource = cards;
        }

        private void ProductsListBox_MouseDoubleClick(object sender, MouseButtonEventArgs e)
        {
            if (AppSession.CurrentUser == null)
            {
                MessageBox.Show("Для просмотра карточки и заказа выполните вход в систему.", "Информация", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            if (ProductsListBox.SelectedItem is ProductCardModel selected)
            {
                ProductDetailWindow detailWin = new ProductDetailWindow(selected);
                detailWin.ShowDialog();
                UpdateCartButtonText();
                LoadProducts();
            }
        }

        private void CartButton_Click(object sender, RoutedEventArgs e)
        {
            CartWindow cartWin = new CartWindow();
            cartWin.ShowDialog();
            UpdateCartButtonText();
            LoadProducts();
        }

        private void OrdersButton_Click(object sender, RoutedEventArgs e)
        {
            OrdersWindow ordersWin = new OrdersWindow();
            ordersWin.ShowDialog();
            LoadProducts();
        }

        private void LogoutButton_Click(object sender, RoutedEventArgs e)
        {
            AppSession.CurrentUser = null;
            AppSession.Cart.Clear();
            MainWindow loginWin = new MainWindow();
            loginWin.Show();
            this.Close();
        }
    }
}
