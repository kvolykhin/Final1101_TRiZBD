using System;
using System.Linq;
using System.Windows;
using System.Windows.Input;
using Microsoft.EntityFrameworkCore;
using ChudoObuvApp.Data;
using ChudoObuvApp.Models;

namespace ChudoObuvApp
{
    public partial class OrdersWindow : Window
    {
        public OrdersWindow()
        {
            InitializeComponent();
            LoadOrders();
        }

        private void LoadOrders()
        {
            using (AppDbContext db = new AppDbContext())
            {
                OrdersGrid.ItemsSource = db.Orders
                    .Include(o => o.Client)
                    .Include(o => o.OrderItems)
                    .OrderByDescending(o => o.OrderDate)
                    .ThenByDescending(o => o.OrderId)
                    .Select(o => new OrderSummaryModel
                    {
                        OrderId = o.OrderId,
                        OrderDate = o.OrderDate.ToDateTime(TimeOnly.MinValue),
                        ClientFullName = (o.Client.LastName + " " + o.Client.FirstName + " " + (o.Client.MiddleName ?? "")).Trim(),
                        TotalAmount = o.OrderItems.Sum(i => i.Quantity * i.UnitPrice)
                    })
                    .ToList();
            }
        }

        private void CreateOrder_Click(object sender, RoutedEventArgs e)
        {
            int newId;
            using (AppDbContext db = new AppDbContext())
            {
                Order order = new Order
                {
                    OrderDate = DateOnly.FromDateTime(DateTime.Today),
                    ClientId = AppSession.CurrentUser.UserId
                };
                db.Orders.Add(order);
                db.SaveChanges();
                newId = order.OrderId;
            }

            OrderDetailWindow detail = new OrderDetailWindow(newId);
            detail.ShowDialog();
            LoadOrders();
        }

        private void OpenDetail_Click(object sender, RoutedEventArgs e)
        {
            if (OrdersGrid.SelectedItem is OrderSummaryModel selected)
            {
                OrderDetailWindow detail = new OrderDetailWindow(selected.OrderId);
                detail.ShowDialog();
                LoadOrders();
            }
            else
            {
                MessageBox.Show("Выберите заказ из списка.", "Предупреждение", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        private void OrdersGrid_MouseDoubleClick(object sender, MouseButtonEventArgs e)
        {
            OpenDetail_Click(sender, e);
        }

        private void DeleteOrder_Click(object sender, RoutedEventArgs e)
        {
            if (OrdersGrid.SelectedItem is OrderSummaryModel selected)
            {
                if (MessageBox.Show($"Удалить заказ №{selected.OrderId}? Остатки вернутся на склад.", "Подтверждение", MessageBoxButton.YesNo, MessageBoxImage.Warning) != MessageBoxResult.Yes)
                    return;

                using (AppDbContext db = new AppDbContext())
                {
                    Order order = db.Orders
                        .Include(o => o.OrderItems)
                        .ThenInclude(i => i.Stock)
                        .FirstOrDefault(o => o.OrderId == selected.OrderId);

                    if (order != null)
                    {
                        foreach (var item in order.OrderItems)
                        {
                            item.Stock.AvailableQuantity += item.Quantity;
                        }
                        db.OrderItems.RemoveRange(order.OrderItems);
                        db.Orders.Remove(order);
                        db.SaveChanges();
                    }
                }
                LoadOrders();
            }
            else
            {
                MessageBox.Show("Выберите заказ для удаления.", "Предупреждение", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        private void BackButton_Click(object sender, RoutedEventArgs e)
        {
            this.Close();
        }
    }
}
