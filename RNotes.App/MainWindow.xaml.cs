using RNotes.App.ViewModels;
using RNotes.Core.Models;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace RNotes.App
{
    public partial class MainWindow : Window
    {
        public MainWindow(MainViewModel viewModel)
        {
            InitializeComponent();
            DataContext = viewModel;
        }

        private async void Window_Loaded(object sender, RoutedEventArgs e)
        {
            if (DataContext is MainViewModel vm)
            {
                await vm.LoadDataCommand.ExecuteAsync(null);
            }
        }

        private void SearchBox_GotFocus(object sender, RoutedEventArgs e)
        {
            if (sender is TextBox tb && tb.Text == "Поиск...")
            {
                tb.Text = string.Empty;
                tb.Foreground = Brushes.WhiteSmoke;
            }
        }

        private void SearchBox_LostFocus(object sender, RoutedEventArgs e)
        {
            if (sender is TextBox tb && string.IsNullOrWhiteSpace(tb.Text))
            {
                tb.Text = "Поиск...";
                tb.Foreground = Brushes.LightGray;
            }
        }

        private void TreeView_SelectedItemChanged(object sender, RoutedPropertyChangedEventArgs<object> e)
        {
            if (DataContext is MainViewModel vm && e.NewValue is CategoryTreeItemViewModel selectedItemVm)
            {
                if (vm.SelectedCategory?.Id != selectedItemVm.Model.Id)
                {
                    vm.SelectedCategory = selectedItemVm.Model;
                }
            }
        }

    }
}