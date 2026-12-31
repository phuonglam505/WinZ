using System.Windows;
using WinZ.App.Themes;

namespace WinZ.App.Views;

public partial class PasswordDialog : Window
{
    public string Password => PwdBox.Password;

    public PasswordDialog(string prompt)
    {
        InitializeComponent();
        MicaHelper.TryEnableMica(this);
        TxtPrompt.Text = prompt;
        Loaded += (_, _) => PwdBox.Focus();
    }

    private void OnOkClick(object sender, RoutedEventArgs e) => DialogResult = true;
}
