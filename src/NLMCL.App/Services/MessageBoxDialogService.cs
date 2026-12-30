using System.Windows;
using System.Windows.Controls;
using NLMCL.Abstractions;

namespace NLMCL.App.Services
{
    /// <summary>
    /// <see cref="IDialogService"/> 的 WPF 实现。
    /// 只有确认框，默认按钮放在"否"上——避免连按回车误删。
    /// </summary>
    public sealed class MessageBoxDialogService : IDialogService
    {
        public bool Confirm(string title, string message)
        {
            MessageBoxResult result = MessageBox.Show(
                Application.Current?.MainWindow,
                message,
                title,
                MessageBoxButton.YesNo,
                MessageBoxImage.Warning,
                MessageBoxResult.No);

            return result == MessageBoxResult.Yes;
        }

        /// <summary>输入一行文本（重命名/复制实例用）。取消返回 null。</summary>
        public string? Prompt(string title, string message, string initialValue)
        {
            Window? owner = Application.Current?.MainWindow;
            Window window = new Window
            {
                Title = title,
                Width = 460,
                Owner = owner?.IsVisible == true ? owner : null,
                SizeToContent = SizeToContent.Height,
                WindowStartupLocation = WindowStartupLocation.CenterOwner,
                ResizeMode = ResizeMode.NoResize,
                ShowInTaskbar = false
            };

            // 跟随主窗口当前主题，保留系统确认框的默认“否”和警告图标。
            if (window.Owner != null)
            {
                foreach (ResourceDictionary dictionary in window.Owner.Resources.MergedDictionaries)
                {
                    window.Resources.MergedDictionaries.Add(dictionary);
                }
            }

            window.SetResourceReference(Control.BackgroundProperty, "Card");
            window.SetResourceReference(Control.ForegroundProperty, "Text");
            window.SetResourceReference(Control.FontFamilyProperty, "UiFont");
            StackPanel panel = new StackPanel { Margin = new Thickness(24) };

            panel.Children.Add(new TextBlock
            {
                Text = message,
                FontSize = 14,
                FontWeight = FontWeights.SemiBold,
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(0, 0, 0, 10)
            });

            TextBox input = new TextBox
            {
                Text = initialValue ?? string.Empty,
                Padding = new Thickness(10, 8, 10, 8)
            };

            panel.Children.Add(input);

            StackPanel buttons = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                HorizontalAlignment = HorizontalAlignment.Right,
                Margin = new Thickness(0, 14, 0, 0)
            };

            Button ok = new Button
            {
                Content = "确定",
                IsDefault = true,
                MinWidth = 76,
                Padding = new Thickness(14, 8, 14, 8)
            };

            Button cancel = new Button
            {
                Content = "取消",
                IsCancel = true,
                MinWidth = 76,
                Margin = new Thickness(8, 0, 0, 0),
                Padding = new Thickness(14, 8, 14, 8)
            };

            ok.SetResourceReference(FrameworkElement.StyleProperty, "PrimaryButton");
            cancel.SetResourceReference(FrameworkElement.StyleProperty, "GhostButton");

            ok.Click += (sender, args) =>
            {
                window.DialogResult = true;
                window.Close();
            };

            buttons.Children.Add(ok);
            buttons.Children.Add(cancel);
            panel.Children.Add(buttons);

            window.Content = panel;

            window.Loaded += (sender, args) =>
            {
                input.Focus();
                input.SelectAll();
            };

            bool? result = window.ShowDialog();

            string text = input.Text.Trim();

            return result == true && text.Length > 0 ? text : null;
        }
    }
}
