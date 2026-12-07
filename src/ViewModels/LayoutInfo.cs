using Avalonia.Controls;
using CommunityToolkit.Mvvm.ComponentModel;

namespace SourceGit.ViewModels
{
    public class LayoutInfo : ObservableObject
    {
        public double LauncherWidth
        {
            get;
            set;
        } = 1280;

        public double LauncherHeight
        {
            get;
            set;
        } = 720;

        public int LauncherPositionX
        {
            get;
            set;
        } = int.MinValue;

        public int LauncherPositionY
        {
            get;
            set;
        } = int.MinValue;

        public WindowState LauncherWindowState
        {
            get;
            set;
        } = WindowState.Normal;

        public double RepositorySidebarWidth
        {
            get;
            set;
        } = 250;

        public double RepositorySearchCommitWidth
        {
            get;
            set;
        } = 250;

        public bool IsSidebarCollapsedInLocalChanges
        {
            get => _isSidebarCollapsedInLocalChanges;
            set => SetProperty(ref _isSidebarCollapsedInLocalChanges, value);
        }

        public bool IsPanelWorkspaceEnabled
        {
            get => _isPanelWorkspaceEnabled;
            set => SetProperty(ref _isPanelWorkspaceEnabled, value);
        }

        public Models.PanelLayoutNode PanelWorkspaceRoot
        {
            get => _panelWorkspaceRoot;
            set => SetProperty(ref _panelWorkspaceRoot, value);
        }

        public GridLength WorkingCopyLeftWidth
        {
            get => _workingCopyLeftWidth;
            set => SetProperty(ref _workingCopyLeftWidth, value);
        }

        public GridLength StashesLeftWidth
        {
            get => _stashesLeftWidth;
            set => SetProperty(ref _stashesLeftWidth, value);
        }

        public GridLength CommitDetailChangesLeftWidth
        {
            get => _commitDetailChangesLeftWidth;
            set => SetProperty(ref _commitDetailChangesLeftWidth, value);
        }

        public GridLength CommitDetailFilesLeftWidth
        {
            get => _commitDetailFilesLeftWidth;
            set => SetProperty(ref _commitDetailFilesLeftWidth, value);
        }

        public DataGridLength BuildStatusColumnWidth
        {
            get => _buildStatusColumnWidth;
            set => SetProperty(ref _buildStatusColumnWidth, value);
        }

        private GridLength _workingCopyLeftWidth = new GridLength(300, GridUnitType.Pixel);
        private GridLength _stashesLeftWidth = new GridLength(300, GridUnitType.Pixel);
        private GridLength _commitDetailChangesLeftWidth = new GridLength(256, GridUnitType.Pixel);
        private GridLength _commitDetailFilesLeftWidth = new GridLength(256, GridUnitType.Pixel);
        private DataGridLength _buildStatusColumnWidth = new DataGridLength(70, DataGridLengthUnitType.Pixel, 70, 200);
        private bool _isSidebarCollapsedInLocalChanges = false;
        private bool _isPanelWorkspaceEnabled = false;
        private Models.PanelLayoutNode _panelWorkspaceRoot = null;
    }
}
