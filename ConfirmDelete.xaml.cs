using System.Windows;
using System.Windows.Input;

namespace MEGExpeditionArchive;

public partial class ConfirmDelete
{
    public ConfirmDelete(string title)
    {
        InitializeComponent();
        Details.Text = $"“{title}”将从游戏和存档列表中移除。删除前会自动备份存档和索引。";
    }

    private void FocusCancel(object? sender, EventArgs e) => Keyboard.Focus(CancelButton);
    private void Confirm(object sender, RoutedEventArgs e) => DialogResult = true;
}
