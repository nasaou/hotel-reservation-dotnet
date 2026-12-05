using System.Windows;
using Hotel.Wpf.ViewModels;

namespace Hotel.Wpf.Views;

public partial class LoginWindow : Window
{
    public LoginWindow()
    {
        InitializeComponent();
        DataContextChanged += (_, _) =>
        {
            if (DataContext is LoginViewModel vm) { vm.GetPassword = () => Pwd.Password; vm.Close = ok => { DialogResult = ok; }; }
        };
    }
}
