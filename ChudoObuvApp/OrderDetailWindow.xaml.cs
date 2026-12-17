using System;
using System.IO;
using System.Linq;
using System.Windows;
using Microsoft.EntityFrameworkCore;
using ChudoObuvApp.Data;
using ChudoObuvApp.Models;

namespace ChudoObuvApp
{
    public partial class OrderDetailWindow : Window
    {
        private readonly int orderId;

        public OrderDetailWindow(int id)
        {
            InitializeComponent();
            orderId = id;
            HeaderText.Text = $"Состав заказа №{orderId}";
            LoadDetails();
        }

        private void LoadDetails()
        {
            bool isAdmin = AppSession.CurrentUser.Role?.RoleName == "Администратор";
            DateBox.IsReadOnly = !isAdmin;
            SaveDateButton.Visibility = isAdmin ? Visibility.Visible : Visibility.Collapsed;
            DeleteItemButton.Visibility = isAdmin ? Visibility.Visible : Visibility.Collapsed;

            using (AppDbContext db = new AppDbContext())
            {
                Order order = db.Orders
                    .Include(o => o.Client)
                    .Include(o => o.OrderItems).ThenInclude(i => i.Stock).ThenInclude(s => s.Product).ThenInclude(p => p.Manufacturer)
                    .Include(o => o.OrderItems).ThenInclude(i => i.Stock).ThenInclude(s => s.Size)
                    .FirstOrDefault(o => o.OrderId == orderId);

                if (order != null)
                {
                    ClientText.Text = $"Клиент: {order.Client.FullName}";
                    DateBox.Text = order.OrderDate.ToString("yyyy-MM-dd");

                    var rows = order.OrderItems.Select(i => new OrderDetailRow
                    {
                        OrderItemId = i.OrderItemId,
                        ModelDisplay = $"{i.Stock.Product.Name} ({i.Stock.Product.Manufacturer.ManufacturerName}), размер {i.Stock.Size.SizeValue:0.#}",
                        SizeValue = i.Stock.Size.SizeValue,
                        Quantity = i.Quantity,
                        UnitPrice = i.UnitPrice,
                        RowTotal = i.Quantity * i.UnitPrice
                    }).ToList();

                    ItemsGrid.ItemsSource = rows;
                    TotalText.Text = $"Итоговая сумма по заказу: {rows.Sum(x => x.RowTotal):N2} ₽";
                }
            }
        }

        private void SaveDate_Click(object sender, RoutedEventArgs e)
        {
            if (!DateOnly.TryParseExact(DateBox.Text.Trim(), "yyyy-MM-dd", out DateOnly newDate))
            {
                MessageBox.Show("Введите дату в формате ГГГГ-ММ-ДД.", "Ошибка формата", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            using (AppDbContext db = new AppDbContext())
            {
                var order = db.Orders.FirstOrDefault(o => o.OrderId == orderId);
                if (order != null)
                {
                    order.OrderDate = newDate;
                    db.SaveChanges();
                }
            }
            MessageBox.Show("Дата заказа обновлена.", "Сохранено", MessageBoxButton.OK, MessageBoxImage.Information);
        }

        private void AddItem_Click(object sender, RoutedEventArgs e)
        {
            string search = Microsoft.VisualBasic.Interaction.InputBox(
                "Введите часть наименования модели для поиска в каталоге:",
                "Выбор товара из каталога",
                "");

            string baseDir = AppDomain.CurrentDomain.BaseDirectory;
            string placeholder = Path.Combine(baseDir, "Resources", "picture.png");

            using (AppDbContext db = new AppDbContext())
            {
                var found = db.Products
                    .Include(p => p.Category)
                    .Include(p => p.Manufacturer)
                    .Include(p => p.ProductStocks)
                    .FirstOrDefault(p => p.Name.ToLower().Contains(search.Trim().ToLower()));

                if (found == null)
                {
                    MessageBox.Show("Товар с таким наименованием не найден.", "Информация", MessageBoxButton.OK, MessageBoxImage.Information);
                    return;
                }

                string imgPath = Path.Combine(baseDir, "Resources", "Images", found.ImagePath ?? "");
                ProductCardModel card = new ProductCardModel
                {
                    ProductId = found.ProductId,
                    CategoryName = found.Category.CategoryName,
                    ManufacturerName = found.Manufacturer.ManufacturerName,
                    Name = found.Name,
                    ImagePath = File.Exists(imgPath) ? imgPath : placeholder,
                    Composition = found.Composition,
                    Description = found.Description,
                    BasePrice = found.Price,
                    FinalPrice = found.Price,
                    TotalQuantity = found.ProductStocks.Sum(s => s.AvailableQuantity)
                };

                AppSession.TargetOrderIdForAdd = orderId;
                ProductDetailWindow detailWin = new ProductDetailWindow(card);
                detailWin.ShowDialog();
                AppSession.TargetOrderIdForAdd = null;
                LoadDetails();
            }
        }

        private void DeleteItem_Click(object sender, RoutedEventArgs e)
        {
            if (ItemsGrid.SelectedItem is OrderDetailRow selected)
            {
                if (MessageBox.Show("Удалить товарную позицию из заказа?", "Подтверждение", MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes)
                    return;

                using (AppDbContext db = new AppDbContext())
                {
                    var item = db.OrderItems.Include(i => i.Stock).FirstOrDefault(i => i.OrderItemId == selected.OrderItemId);
                    if (item != null)
                    {
                        item.Stock.AvailableQuantity += item.Quantity;
                        db.OrderItems.Remove(item);
                        db.SaveChanges();
                    }
                }
                LoadDetails();
            }
            else
            {
                MessageBox.Show("Выберите позицию для удаления.", "Предупреждение", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        private void BackButton_Click(object sender, RoutedEventArgs e)
        {
            this.Close();
        }
    }
}
