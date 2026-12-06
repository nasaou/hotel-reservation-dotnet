using System.Linq;
using System.Windows;

namespace Hotel.Wpf.Views;

/// Small styled message dialog that replaces the plain MessageBox for info and error messages.
public partial class AppDialog : Window
{
    private AppDialog(string title, string message)
    {
        InitializeComponent();
        TitleText.Text = title;
        Msg.Text = message;
    }

    public static void Show(string message, string title)
    {
        var d = new AppDialog(title, message);
        d.Owner = System.Windows.Application.Current.Windows.OfType<Window>().FirstOrDefault(w => w.IsActive)
                  ?? System.Windows.Application.Current.MainWindow;
        d.ShowDialog();
    }

    private void OkClick(object sender, RoutedEventArgs e) => Close();
}
