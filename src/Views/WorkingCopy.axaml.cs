using System;

using Avalonia.Controls;

namespace SourceGit.Views
{
    public partial class WorkingCopy : UserControl
    {
        public WorkingCopy()
        {
            InitializeComponent();
        }

        private void OnMainLayoutSizeChanged(object sender, SizeChangedEventArgs e)
        {
            if (sender is not Grid grid)
                return;

            var layout = ViewModels.Preferences.Instance.Layout;
            var width = grid.Bounds.Width;
            var leftWidth = Math.Max(width - 304, 300);

            if (layout.WorkingCopyLeftWidth.Value - leftWidth > 1.0)
                layout.WorkingCopyLeftWidth = new GridLength(leftWidth, GridUnitType.Pixel);
        }
    }
}
