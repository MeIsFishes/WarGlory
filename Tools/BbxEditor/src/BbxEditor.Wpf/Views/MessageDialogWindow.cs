using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace BbxEditor.Wpf.Views;

internal sealed class MessageDialogWindow : Window
{
    public MessageDialogWindow(string title, string message, bool error, bool confirmation = false)
    {
        Title = title;
        Style = (Style)FindResource(typeof(Window));
        Width = 620;
        Height = 360;
        MinWidth = 420;
        MinHeight = 240;
        ShowInTaskbar = false;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        Owner = System.Windows.Application.Current.Windows.OfType<Window>().FirstOrDefault(window => window.IsActive)
            ?? System.Windows.Application.Current.MainWindow;
        var panel = new DockPanel { Margin = new Thickness(20) };
        var heading = new TextBlock
        {
            Text = title, FontSize = 20, FontWeight = FontWeights.SemiBold,
            Foreground = (Brush)FindResource(error ? "DangerBrush" : "TextPrimaryBrush"),
            Margin = new Thickness(0, 0, 0, 12), TextWrapping = TextWrapping.Wrap,
        };
        DockPanel.SetDock(heading, Dock.Top);
        panel.Children.Add(heading);
        var buttons = new StackPanel
        {
            Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right,
            Margin = new Thickness(0, 12, 0, 0),
        };
        var accept = new Button { Content = confirmation ? "Yes" : "OK", MinWidth = 90, IsDefault = true };
        accept.Click += (_, _) => DialogResult = true;
        buttons.Children.Add(accept);
        if (confirmation)
        {
            var cancel = new Button { Content = "No", MinWidth = 90, IsCancel = true };
            buttons.Children.Add(cancel);
        }
        DockPanel.SetDock(buttons, Dock.Bottom);
        panel.Children.Add(buttons);
        panel.Children.Add(new TextBox
        {
            Text = message, IsReadOnly = true, TextWrapping = TextWrapping.Wrap,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
        });
        Content = panel;
    }
}
