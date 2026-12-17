using System;
using System.Linq;
using System.Windows;
using System.Windows.Input;
using Microsoft.EntityFrameworkCore;
using ChudoObuvApp.Data;
using ChudoObuvApp.Models;

namespace ChudoObuvApp
{
    public partial class MainWindow : Window
    {
        public MainWindow()
        {
            InitializeComponent();
            LoginInputBox.Focus();
        }

        private void LoginInputBox_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter)
            {
                LoginButton_Click(sender, e);
            }
        }

        private void LoginButton_Click(object sender, RoutedEventArgs e)
        {
            string login = LoginInputBox.Text.Trim();
            if (string.IsNullOrEmpty(login))
            {
                MessageBox.Show("Введите логин пользователя перед входом.", "Предупреждение", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            try
            {
                using (AppDbContext db = new AppDbContext())
                {
                    User user = db.Users
                        .Include(u => u.Role)
                        .FirstOrDefault(u => u.Login == login);

                    if (user == null)
                    {
                        MessageBox.Show($"Пользователь с логином «{login}» не найден.", "Ошибка авторизации", MessageBoxButton.OK, MessageBoxImage.Error);
                        return;
                    }

                    AppSession.CurrentUser = user;
                    AppSession.Cart.Clear();
                }

                CatalogWindow catalog = new CatalogWindow();
                catalog.Show();
                this.Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка подключения к БД:\n{ex.Message}", "Ошибка БД", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void GuestButton_Click(object sender, RoutedEventArgs e)
        {
            AppSession.CurrentUser = null;
            AppSession.Cart.Clear();

            CatalogWindow catalog = new CatalogWindow();
            catalog.Show();
            this.Close();
        }
    }
}
