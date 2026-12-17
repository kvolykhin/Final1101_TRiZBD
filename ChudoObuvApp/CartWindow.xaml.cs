using System;
using System.Linq;
using System.Windows;
using ChudoObuvApp.Data;
using ChudoObuvApp.Models;

namespace ChudoObuvApp
{
    public partial class CartWindow : Window
    {
        public CartWindow()
        {
            InitializeComponent();
            RefreshGrid();
        }

        private void RefreshGrid()
        {
            CartGrid.ItemsSource = null;
            CartGrid.ItemsSource = AppSession.Cart;
            TotalText.Text = $"Итоговая сумма по заказу: {AppSession.Cart.Sum(x => x.TotalPrice):N2} ₽";
        }

        private void RemoveButton_Click(object sender, RoutedEventArgs e)
        {
            if (CartGrid.SelectedItem is CartItem selected)
            {
                AppSession.Cart.Remove(selected);
                RefreshGrid();
            }
            else
            {
                MessageBox.Show("Выберите позицию для удаления.", "Предупреждение", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        private void CancelButton_Click(object sender, RoutedEventArgs e)
        {
            if (MessageBox.Show("Отказаться от заказа и очистить корзину?", "Подтверждение", MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes)
            {
                AppSession.Cart.Clear();
                this.Close();
            }
        }

        private void ConfirmButton_Click(object sender, RoutedEventArgs e)
        {
            if (AppSession.Cart.Count == 0)
            {
                MessageBox.Show("Корзина пуста.", "Предупреждение", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            using (AppDbContext db = new AppDbContext())
            using (var tx = db.Database.BeginTransaction())
            {
                try
                {
                    Order newOrder = new Order
                    {
                        OrderDate = DateOnly.FromDateTime(DateTime.Today),
                        ClientId = AppSession.CurrentUser.UserId
                    };
                    db.Orders.Add(newOrder);
                    db.SaveChanges();

                    foreach (CartItem item in AppSession.Cart)
                    {
                        var stock = db.ProductStocks.First(s => s.StockId == item.StockId);
                        if (item.Quantity > stock.AvailableQuantity)
                            throw new Exception($"Недостаточно товара «{item.ProductTitle}» на складе.");

                        db.OrderItems.Add(new OrderItem
                        {
                            OrderId = newOrder.OrderId,
                            StockId = item.StockId,
                            Quantity = item.Quantity,
                            UnitPrice = item.UnitPrice
                        });
                        stock.AvailableQuantity -= item.Quantity;
                    }

                    db.SaveChanges();
                    tx.Commit();

                    AppSession.Cart.Clear();
                    MessageBox.Show($"Заказ №{newOrder.OrderId} успешно оформлен!", "Успех", MessageBoxButton.OK, MessageBoxImage.Information);
                    this.Close();
                }
                catch (Exception ex)
                {
                    tx.Rollback();
                    MessageBox.Show($"Ошибка оформления:\n{ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }

        private void BackButton_Click(object sender, RoutedEventArgs e)
        {
            this.Close();
        }
    }
}
