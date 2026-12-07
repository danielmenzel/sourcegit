using System;

using Avalonia;
using Avalonia.Controls;
using Avalonia.Interactivity;

namespace SourceGit.Views
{
    public partial class PanelChrome : UserControl
    {
        public static readonly StyledProperty<string> TitleProperty =
            AvaloniaProperty.Register<PanelChrome, string>(nameof(Title));

        public static readonly StyledProperty<Control> PanelContentProperty =
            AvaloniaProperty.Register<PanelChrome, Control>(nameof(PanelContent));

        public string Title
        {
            get => GetValue(TitleProperty);
            set => SetValue(TitleProperty, value);
        }

        public Control PanelContent
        {
            get => GetValue(PanelContentProperty);
            set => SetValue(PanelContentProperty, value);
        }

        public Border Header => HeaderBorder;

        public event EventHandler HideRequested;

        public PanelChrome()
        {
            InitializeComponent();
        }

        private void OnHideRequested(object sender, RoutedEventArgs e)
        {
            HideRequested?.Invoke(this, EventArgs.Empty);
            e.Handled = true;
        }
    }
}
