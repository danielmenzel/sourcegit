using System;
using System.Collections.Generic;

using Avalonia;
using Avalonia.Controls;
using Avalonia.Data;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.VisualTree;

using SourceGit.Models;

namespace SourceGit.Views
{
    public partial class PanelWorkspace : UserControl
    {
        public static readonly string[] SupportedPanels =
        [
            PanelIds.Branches,
            PanelIds.Commits,
            PanelIds.CommitDetails,
            PanelIds.Changes,
            PanelIds.Diff,
            PanelIds.CommitMessage,
            PanelIds.Stashes,
            PanelIds.StashDiff,
        ];

        public static readonly StyledProperty<PanelLayoutNode> RootProperty =
            AvaloniaProperty.Register<PanelWorkspace, PanelLayoutNode>(nameof(Root));

        public PanelLayoutNode Root
        {
            get => GetValue(RootProperty);
            set => SetValue(RootProperty, value);
        }

        public PanelWorkspace()
        {
            InitializeComponent();
        }

        protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
        {
            base.OnPropertyChanged(change);

            if (change.Property == RootProperty || change.Property == IsVisibleProperty)
                Rebuild();
        }

        protected override void OnDataContextChanged(EventArgs e)
        {
            base.OnDataContextChanged(e);

            if (RootHost == null)
                return;

            DetachViews();
            _views.Clear();
            RootHost.Children.Clear();
            _chromes.Clear();
            Rebuild();
        }

        protected override void OnLoaded(RoutedEventArgs e)
        {
            base.OnLoaded(e);
            Rebuild();
        }

        protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
        {
            CancelDrag();
            DetachViews();
            _views.Clear();
            _chromes.Clear();
            base.OnDetachedFromVisualTree(e);
        }

        private void Rebuild()
        {
            if (_isRebuilding || RootHost == null || _isDragging)
                return;

            if (DataContext is not ViewModels.Repository)
                return;

            _isRebuilding = true;

            try
            {
                if (!IsVisible)
                {
                    DetachViews();
                    _chromes.Clear();
                    RootHost.Children.Clear();
                    return;
                }

                var root = Root;
                if (!PanelLayout.IsValid(root, SupportedPanels))
                {
                    root = PanelLayout.Sanitize(root, SupportedPanels, PanelLayout.Preset(DefaultPreset));
                    Root = root;
                    Persist(root);
                }

                DetachViews();
                _chromes.Clear();
                RootHost.Children.Clear();

                var built = Build(root);
                if (built != null)
                    RootHost.Children.Add(built);

                foreach (var (id, chrome) in _chromes)
                    chrome.ContextMenu = BuildPanelContextMenu(id);
            }
            finally
            {
                _isRebuilding = false;
            }
        }

        private Control Build(PanelLayoutNode node)
        {
            if (node == null)
                return null;

            if (node.Panel != null)
                return BuildChrome(node.Panel);

            var horizontal = node.Orientation != PanelLayout.Vertical;
            var count = node.Children.Count;
            var weights = node.Weights;
            var grid = new Grid();

            for (var i = 0; i < count; i++)
            {
                if (i > 0)
                {
                    if (horizontal)
                        grid.ColumnDefinitions.Add(new ColumnDefinition(new GridLength(SplitterSize)));
                    else
                        grid.RowDefinitions.Add(new RowDefinition(new GridLength(SplitterSize)));
                }

                var weight = weights != null && i < weights.Count && weights[i] > 0 ? weights[i] : 1.0;
                var length = new GridLength(weight, GridUnitType.Star);
                if (horizontal)
                    grid.ColumnDefinitions.Add(new ColumnDefinition(length) { MinWidth = MinPanelSize });
                else
                    grid.RowDefinitions.Add(new RowDefinition(length) { MinHeight = MinPanelSize });
            }

            for (var i = 0; i < count; i++)
            {
                var child = Build(node.Children[i]);
                if (child == null)
                    continue;

                var cell = i * 2;
                if (horizontal)
                    Grid.SetColumn(child, cell);
                else
                    Grid.SetRow(child, cell);

                grid.Children.Add(child);

                if (i == 0)
                    continue;

                var splitter = CreateSplitter(horizontal);
                if (horizontal)
                    Grid.SetColumn(splitter, cell - 1);
                else
                    Grid.SetRow(splitter, cell - 1);

                splitter.DragCompleted += (_, _) =>
                {
                    if (node.Weights == null || node.Weights.Count != count)
                        return;

                    for (var c = 0; c < count; c++)
                    {
                        var width = horizontal ? grid.ColumnDefinitions[c * 2].Width : grid.RowDefinitions[c * 2].Height;
                        var value = width.Value;
                        if (value > 0)
                            node.Weights[c] = value;

                        var length = new GridLength(node.Weights[c], GridUnitType.Star);
                        if (horizontal)
                            grid.ColumnDefinitions[c * 2].Width = length;
                        else
                            grid.RowDefinitions[c * 2].Height = length;
                    }

                    Persist(Root);
                };

                grid.Children.Add(splitter);
            }

            return grid;
        }

        private Control BuildChrome(string id)
        {
            var view = EnsureView(id);
            if (view == null)
                return null;

            var chrome = new PanelChrome
            {
                Tag = id,
                Title = GetTitle(id),
                PanelContent = view,

            };

            chrome.HideRequested += (_, _) => HidePanel(id);
            chrome.Header.PointerPressed += (_, e) => OnHeaderPointerPressed(chrome, e);
            chrome.Header.PointerMoved += (_, e) => OnHeaderPointerMoved(chrome, e);
            chrome.Header.PointerReleased += (_, e) => OnHeaderPointerReleased(chrome, e);
            chrome.Header.PointerCaptureLost += (_, e) => OnHeaderPointerCaptureLost(chrome);

            _chromes[id] = chrome;
            return chrome;
        }

        private ContextMenu BuildPanelContextMenu(string id)
        {
            var menu = new ContextMenu();

            var hide = new MenuItem { Header = App.Text("Panel.Hide") };
            hide.Click += (_, e) =>
            {
                HidePanel(id);
                e.Handled = true;
            };
            menu.Items.Add(hide);

            var others = new List<string>();
            foreach (var other in _chromes.Keys)
            {
                if (other != id)
                    others.Add(other);
            }

            if (others.Count > 0)
            {
                menu.Items.Add(new MenuItem { Header = "-" });

                var move = new MenuItem { Header = App.Text("Panel.Move") };
                foreach (var target in others)
                {
                    var targetMenu = new MenuItem { Header = GetTitle(target) };

                    var left = new MenuItem { Header = App.Text("Panel.MoveLeft") };
                    left.Click += (_, e) =>
                    {
                        MovePanel(id, target, PanelSplitDirection.Left);
                        e.Handled = true;
                    };
                    targetMenu.Items.Add(left);

                    var right = new MenuItem { Header = App.Text("Panel.MoveRight") };
                    right.Click += (_, e) =>
                    {
                        MovePanel(id, target, PanelSplitDirection.Right);
                        e.Handled = true;
                    };
                    targetMenu.Items.Add(right);

                    var above = new MenuItem { Header = App.Text("Panel.MoveAbove") };
                    above.Click += (_, e) =>
                    {
                        MovePanel(id, target, PanelSplitDirection.Top);
                        e.Handled = true;
                    };
                    targetMenu.Items.Add(above);

                    var below = new MenuItem { Header = App.Text("Panel.MoveBelow") };
                    below.Click += (_, e) =>
                    {
                        MovePanel(id, target, PanelSplitDirection.Bottom);
                        e.Handled = true;
                    };
                    targetMenu.Items.Add(below);

                    var swap = new MenuItem { Header = App.Text("Panel.Swap") };
                    swap.Click += (_, e) =>
                    {
                        MovePanel(id, target, PanelSplitDirection.Center);
                        e.Handled = true;
                    };
                    targetMenu.Items.Add(swap);

                    move.Items.Add(targetMenu);
                }

                menu.Items.Add(move);
            }

            return menu;
        }

        private void MovePanel(string id, string target, PanelSplitDirection direction)
        {
            ApplyLayout(PanelLayout.Move(Root, id, target, direction));
        }

        private void HidePanel(string id)
        {
            ApplyLayout(PanelLayout.Remove(Root, id));
        }

        private void AddPanel(string id)
        {
            var root = Root;
            if (root == null)
            {
                ApplyLayout(PanelLayout.Leaf(id));
                return;
            }

            var panels = PanelLayout.Panels(root);
            if (panels.Count == 0)
            {
                ApplyLayout(PanelLayout.Leaf(id));
                return;
            }

            if (panels.Contains(id))
                return;

            ApplyLayout(PanelLayout.Insert(root, panels[^1], id, PanelSplitDirection.Right));
        }

        private void ApplyLayout(PanelLayoutNode root)
        {
            if (root == null || ReferenceEquals(root, Root))
                return;

            Root = root;
            Persist(root);
        }

        private void Persist(PanelLayoutNode root)
        {
            var preferences = ViewModels.Preferences.Instance;
            preferences.Layout.PanelWorkspaceRoot = root;
            preferences.Save();
        }

        private Control EnsureView(string id)
        {
            if (_views.TryGetValue(id, out var view))
                return view;

            view = CreateView(id);
            if (view != null)
                _views[id] = view;

            return view;
        }

        private Control CreateView(string id)
        {
            if (DataContext is not ViewModels.Repository repo)
                return null;

            switch (id)
            {
                case PanelIds.Branches:
                    return new BranchesPanel();
                case PanelIds.Commits:
                    {
                        var panel = new CommitsPanel { DataContext = repo.Histories };
                        var histories = repo.Histories;
                        panel.Bind(CommitsPanel.CurrentBranchProperty, new Binding(nameof(ViewModels.Histories.CurrentBranch)) { Source = histories });
                        panel.Bind(CommitsPanel.BisectProperty, new Binding(nameof(ViewModels.Histories.Bisect)) { Source = histories });
                        panel.Bind(CommitsPanel.HasSingleRemoteProperty, new Binding(nameof(ViewModels.Histories.HasSingleRemote)) { Source = histories });
                        panel.Bind(CommitsPanel.IssueTrackersProperty, new Binding(nameof(ViewModels.Histories.IssueTrackers)) { Source = histories });
                        return panel;
                    }
                case PanelIds.CommitDetails:
                    return new CommitDetailsPanel { DataContext = repo.Histories, IsExpanded = true };
                case PanelIds.Changes:
                    return new ChangesPanel { DataContext = repo.WorkingCopy };
                case PanelIds.Diff:
                    return new DiffPanel { DataContext = repo.WorkingCopy };
                case PanelIds.CommitMessage:
                    return new CommitMessagePanel { DataContext = repo.WorkingCopy };
                case PanelIds.Stashes:
                    return new StashesPanel { DataContext = repo.StashesPage };
                case PanelIds.StashDiff:
                    return new StashDiffPanel { DataContext = repo.StashesPage };
                default:
                    return null;
            }
        }

        private void DetachViews()
        {
            foreach (var view in _views.Values)
            {
                switch (view.Parent)
                {
                    case ContentControl host:
                        host.Content = null;
                        break;
                    case Panel parent:
                        parent.Children.Remove(view);
                        break;
                    case Avalonia.Controls.Decorator decorator:
                        decorator.Child = null;
                        break;
                }
            }
        }

        private static string GetTitle(string id)
        {
            return App.Text("Panel." + id);
        }

        private static GridSplitter CreateSplitter(bool horizontal)
        {
            var splitter = new GridSplitter
            {
                ResizeDirection = horizontal ? GridResizeDirection.Columns : GridResizeDirection.Rows,
                HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Stretch,
                VerticalAlignment = Avalonia.Layout.VerticalAlignment.Stretch,
                Background = Brushes.Transparent,
                BorderThickness = horizontal ? new Thickness(1, 0, 0, 0) : new Thickness(0, 1, 0, 0),
                Focusable = false,
            };

            splitter.Classes.Add("panel_splitter");
            return splitter;
        }

        private void OnOpenPresetMenu(object sender, RoutedEventArgs e)
        {
            if (sender is not Button button)
                return;

            var menu = new ContextMenu { Placement = PlacementMode.BottomEdgeAlignedLeft };
            foreach (var name in PanelLayout.PresetNames)
            {
                var preset = name;
                var item = new MenuItem { Header = App.Text("Panel.Preset." + preset) };
                item.Click += (_, ev) =>
                {
                    ApplyLayout(PanelLayout.Preset(preset));
                    ev.Handled = true;
                };
                menu.Items.Add(item);
            }

            menu.Items.Add(new MenuItem { Header = "-" });

            var reset = new MenuItem { Header = App.Text("Panel.Reset") };
            reset.Click += (_, ev) =>
            {
                ApplyLayout(PanelLayout.Preset(DefaultPreset));
                ev.Handled = true;
            };
            menu.Items.Add(reset);

            menu.Open(button);
            e.Handled = true;
        }

        private void OnOpenAddPanelMenu(object sender, RoutedEventArgs e)
        {
            if (sender is not Button button)
                return;

            var present = PanelLayout.Panels(Root);
            var menu = new ContextMenu { Placement = PlacementMode.BottomEdgeAlignedLeft };
            var available = 0;

            foreach (var id in SupportedPanels)
            {
                if (present.Contains(id))
                    continue;

                available++;
                var panel = id;
                var item = new MenuItem { Header = GetTitle(id) };
                item.Click += (_, ev) =>
                {
                    AddPanel(panel);
                    ev.Handled = true;
                };
                menu.Items.Add(item);
            }

            if (available == 0)
                menu.Items.Add(new MenuItem { Header = App.Text("Panel.AllShown"), IsEnabled = false });

            menu.Open(button);
            e.Handled = true;
        }

        private void OnUseClassicLayout(object sender, RoutedEventArgs e)
        {
            var preferences = ViewModels.Preferences.Instance;
            preferences.Layout.IsPanelWorkspaceEnabled = false;
            preferences.Save();
            e.Handled = true;
        }

        private void OnHeaderPointerPressed(PanelChrome chrome, PointerPressedEventArgs e)
        {
            if (_isDragging || _dragPanel != null)
                return;

            if (chrome.Tag is not string id)
                return;

            if (!e.GetCurrentPoint(chrome.Header).Properties.IsLeftButtonPressed)
                return;

            if (e.Source is Visual source && source.FindAncestorOfType<Button>() != null)
                return;

            _dragPanel = id;
            _dragStart = e.GetPosition(this);
            _dragPointer = e.Pointer;
            e.Pointer.Capture(chrome.Header);
            e.Handled = true;
        }

        private void OnHeaderPointerMoved(PanelChrome chrome, PointerEventArgs e)
        {
            if (_dragPanel == null || e.Pointer != _dragPointer)
                return;

            var position = e.GetPosition(this);
            if (!_isDragging)
            {
                if (Math.Abs(position.X - _dragStart.X) < DragThreshold &&
                    Math.Abs(position.Y - _dragStart.Y) < DragThreshold)
                    return;

                StartDrag();
            }

            UpdateDrag(e.GetPosition(Overlay));
            e.Handled = true;
        }

        private void OnHeaderPointerReleased(PanelChrome chrome, PointerReleasedEventArgs e)
        {
            if (_dragPanel == null || e.Pointer != _dragPointer)
                return;

            var dragged = _dragPanel;
            var target = _dropTarget;
            var direction = _dropDirection;
            var dropped = _isDragging && target != null;

            CancelDrag();
            e.Pointer.Capture(null);

            if (dropped)
                ApplyLayout(PanelLayout.Move(Root, dragged, target, direction));

            e.Handled = true;
        }

        private void OnHeaderPointerCaptureLost(PanelChrome chrome)
        {
            if (_dragPanel != null)
                CancelDrag();
        }

        private void StartDrag()
        {
            _isDragging = true;

            var popupBrush = FindBrush("Brush.Popup", Brushes.White);
            var borderBrush = FindBrush("Brush.PopupBorder", Brushes.Gray);
            _ghost = new Border
            {
                Background = popupBrush,
                BorderBrush = borderBrush,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(4),
                Padding = new Thickness(8, 4),
                IsHitTestVisible = false,
                Child = new TextBlock
                {
                    Text = GetTitle(_dragPanel),
                    FontSize = 12,
                    FontWeight = FontWeight.SemiBold,
                },
            };

            Overlay.Children.Add(_ghost);

            _dragTopLevel = TopLevel.GetTopLevel(this);
            _dragTopLevel?.AddHandler(KeyDownEvent, OnDragKeyDown, RoutingStrategies.Tunnel);
        }

        private void UpdateDrag(Point position)
        {
            if (_ghost == null)
                return;

            Canvas.SetLeft(_ghost, position.X + 12);
            Canvas.SetTop(_ghost, position.Y + 12);

            _dropTarget = null;
            _dropDirection = PanelSplitDirection.Center;

            foreach (var (id, chrome) in _chromes)
            {
                if (id == _dragPanel)
                    continue;

                var bounds = GetBounds(chrome);
                if (!bounds.Contains(position))
                    continue;

                _dropTarget = id;
                _dropDirection = GetDropDirection(bounds, position);
                break;
            }

            DrawDropHighlight();
        }

        private void DrawDropHighlight()
        {
            for (var i = Overlay.Children.Count - 1; i >= 0; i--)
            {
                if (!ReferenceEquals(Overlay.Children[i], _ghost))
                    Overlay.Children.RemoveAt(i);
            }

            if (_dropTarget == null || !_chromes.TryGetValue(_dropTarget, out var chrome))
                return;

            var bounds = GetBounds(chrome);
            if (bounds.Width <= 0 || bounds.Height <= 0)
                return;

            var accent = FindBrush("Brush.Accent", Brushes.DodgerBlue);
            var rectangle = GetZoneRect(bounds, _dropDirection);
            var highlight = new Border
            {
                Background = accent,
                BorderBrush = accent,
                BorderThickness = new Thickness(2),
                CornerRadius = new CornerRadius(4),
                Opacity = 0.25,
                IsHitTestVisible = false,
            };

            Canvas.SetLeft(highlight, rectangle.X);
            Canvas.SetTop(highlight, rectangle.Y);
            highlight.Width = rectangle.Width;
            highlight.Height = rectangle.Height;
            Overlay.Children.Add(highlight);

            var outline = new Border
            {
                BorderBrush = accent,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(4),
                Opacity = 0.6,
                IsHitTestVisible = false,
            };

            Canvas.SetLeft(outline, bounds.X);
            Canvas.SetTop(outline, bounds.Y);
            outline.Width = bounds.Width;
            outline.Height = bounds.Height;
            Overlay.Children.Add(outline);
        }

        private Rect GetZoneRect(Rect bounds, PanelSplitDirection direction)
        {
            var quarterWidth = bounds.Width * 0.25;
            var quarterHeight = bounds.Height * 0.25;

            return direction switch
            {
                PanelSplitDirection.Left => new Rect(bounds.X, bounds.Y, quarterWidth, bounds.Height),
                PanelSplitDirection.Right => new Rect(bounds.Right - quarterWidth, bounds.Y, quarterWidth, bounds.Height),
                PanelSplitDirection.Top => new Rect(bounds.X, bounds.Y, bounds.Width, quarterHeight),
                PanelSplitDirection.Bottom => new Rect(bounds.X, bounds.Bottom - quarterHeight, bounds.Width, quarterHeight),
                _ => new Rect(bounds.X + quarterWidth, bounds.Y + quarterHeight, bounds.Width * 0.5, bounds.Height * 0.5),
            };
        }

        private static PanelSplitDirection GetDropDirection(Rect bounds, Point position)
        {
            var left = position.X - bounds.X;
            var right = bounds.Right - position.X;
            var top = position.Y - bounds.Y;
            var bottom = bounds.Bottom - position.Y;

            var nearest = Math.Min(Math.Min(left, right), Math.Min(top, bottom));
            if (nearest > Math.Min(bounds.Width, bounds.Height) * 0.25)
                return PanelSplitDirection.Center;

            if (nearest == left)
                return PanelSplitDirection.Left;

            if (nearest == right)
                return PanelSplitDirection.Right;

            if (nearest == top)
                return PanelSplitDirection.Top;

            return PanelSplitDirection.Bottom;
        }

        private void CancelDrag()
        {
            if (_dragTopLevel != null)
            {
                _dragTopLevel.RemoveHandler(KeyDownEvent, OnDragKeyDown);
                _dragTopLevel = null;
            }

            if (_ghost != null)
            {
                Overlay.Children.Remove(_ghost);
                _ghost = null;
            }

            Overlay.Children.Clear();

            _dragPanel = null;
            _dragPointer = null;
            _dropTarget = null;
            _isDragging = false;
        }

        private void OnDragKeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key != Key.Escape)
                return;

            CancelDrag();
            e.Handled = true;
        }

        private Rect GetBounds(PanelChrome chrome)
        {
            var origin = chrome.TranslatePoint(new Point(0, 0), Overlay);
            if (origin is not { } point)
                return default;

            return new Rect(point, chrome.Bounds.Size);
        }

        private IBrush FindBrush(string key, IBrush fallback)
        {
            try
            {
                if (this.FindResource(key) is IBrush brush)
                    return brush;
            }
            catch
            {
                // Fall back to a fixed brush when the resource is not available.
            }

            return fallback;
        }

        private const string DefaultPreset = "Lazygit";
        private const double SplitterSize = 4;
        private const double MinPanelSize = 80;
        private const double DragThreshold = 4;

        private readonly Dictionary<string, Control> _views = [];
        private readonly Dictionary<string, PanelChrome> _chromes = [];
        private bool _isRebuilding = false;
        private bool _isDragging = false;
        private string _dragPanel = null;
        private Point _dragStart;
        private IPointer _dragPointer = null;
        private string _dropTarget = null;
        private PanelSplitDirection _dropDirection = PanelSplitDirection.Right;
        private Border _ghost = null;
        private TopLevel _dragTopLevel = null;
    }
}
