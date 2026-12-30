using System.Windows;
using System.Windows.Input;

namespace MEGExpeditionArchive;

public partial class ConfirmDelete
{
    public ConfirmDelete(string title)
    {
        InitializeComponent();
        Details.Text = Strings.Ui.DeleteDetails(title);
    }

    private void FocusCancel(object? sender, EventArgs e) => Keyboard.Focus(CancelButton);
    private void Confirm(object sender, RoutedEventArgs e) => DialogResult = true;
}
