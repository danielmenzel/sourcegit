using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;

namespace SourceGit.Views
{
    public partial class CommitDetailsPanel : UserControl
    {
        public static readonly DirectProperty<CommitDetailsPanel, bool> IsExpandedProperty =
            AvaloniaProperty.RegisterDirect<CommitDetailsPanel, bool>(
                nameof(IsExpanded),
                static o => o.IsExpanded,
                static (o, v) => o.IsExpanded = v);

        private bool _isExpanded = true;

        public bool IsExpanded
        {
            get => _isExpanded;
            set => SetAndRaise(IsExpandedProperty, ref _isExpanded, value);
        }

        public CommitDetailsPanel()
        {
            InitializeComponent();
        }

        private void OnTabHeaderPointerPressed(object sender, PointerPressedEventArgs e)
        {
            if (ViewModels.Preferences.Instance.UseTwoColumnsLayoutInHistories)
                return;

            if (DataContext is not ViewModels.Histories vm)
                return;

            if (vm.IsCollapseDetails)
                vm.IsCollapseDetails = false;
        }

        private void OnOpenDetailsAsStandalone(object sender, RoutedEventArgs e)
        {
            if (DataContext is ViewModels.Histories vm)
            {
                if (vm.DetailContext is ViewModels.CommitDetail detail)
                {
                    var standalone = new CommitDetailStandalone();
                    standalone.DataContext = detail.Clone();
                    this.ShowWindow(standalone);
                }
                else if (vm.DetailContext is ViewModels.RevisionCompare compare)
                {
                    var standalone = new RevisionCompareStandalone();
                    standalone.DataContext = compare.Clone();
                    this.ShowWindow(standalone);
                }
            }

            e.Handled = true;
        }
    }
}
