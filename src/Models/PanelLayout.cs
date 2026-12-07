using System;
using System.Collections.Generic;

namespace SourceGit.Models
{
    public static class PanelIds
    {
        public const string Branches = "Branches";
        public const string Commits = "Commits";
        public const string CommitDetails = "CommitDetails";
        public const string Changes = "Changes";
        public const string Diff = "Diff";
        public const string CommitMessage = "CommitMessage";
        public const string Stashes = "Stashes";
        public const string StashDiff = "StashDiff";

        public static readonly string[] All =
        [
            Branches,
            Commits,
            CommitDetails,
            Changes,
            Diff,
            CommitMessage,
            Stashes,
            StashDiff,
        ];
    }

    public enum PanelSplitDirection
    {
        Left,
        Right,
        Top,
        Bottom,
        Center,
    }

    public class PanelLayoutNode
    {
        /// <summary>
        ///     Panel id when this node is a leaf. <c>null</c> when this node is a split.
        /// </summary>
        public string Panel
        {
            get;
            set;
        } = null;

        /// <summary>
        ///     Split orientation: "Horizontal" (children side by side) or "Vertical" (children stacked).
        ///     <c>null</c> when this node is a leaf.
        /// </summary>
        public string Orientation
        {
            get;
            set;
        } = null;

        public List<PanelLayoutNode> Children
        {
            get;
            set;
        } = null;

        /// <summary>
        ///     Relative sizes of the children, in the same order. The sum is not fixed.
        /// </summary>
        public List<double> Weights
        {
            get;
            set;
        } = null;
    }

    /// <summary>
    ///     Pure operations on a panel layout tree. A panel id occurs at most once in a valid tree.
    /// </summary>
    public static class PanelLayout
    {
        public const string Horizontal = "Horizontal";
        public const string Vertical = "Vertical";

        public static PanelLayoutNode Leaf(string panel)
        {
            return new PanelLayoutNode { Panel = panel };
        }

        public static PanelLayoutNode Split(string orientation, IReadOnlyList<PanelLayoutNode> children, IReadOnlyList<double> weights)
        {
            var list = new List<PanelLayoutNode>(children);
            var copy = CopyWeights(weights, list.Count);
            return new PanelLayoutNode { Orientation = orientation, Children = list, Weights = copy };
        }

        public static PanelLayoutNode Row(params PanelLayoutNode[] children)
        {
            return Split(Horizontal, children, EqualWeights(children.Length));
        }

        public static PanelLayoutNode Column(params PanelLayoutNode[] children)
        {
            return Split(Vertical, children, EqualWeights(children.Length));
        }

        public static bool Contains(PanelLayoutNode node, string panel)
        {
            if (node == null || panel == null)
                return false;

            if (node.Panel != null)
                return node.Panel == panel;

            if (node.Children == null)
                return false;

            foreach (var child in node.Children)
            {
                if (Contains(child, panel))
                    return true;
            }

            return false;
        }

        public static List<string> Panels(PanelLayoutNode node)
        {
            var panels = new List<string>();
            CollectPanels(node, panels);
            return panels;
        }

        /// <summary>
        ///     Add <paramref name="panel" /> next to <paramref name="target" />. Does nothing if either panel is unknown,
        ///     if both are the same panel, or if <paramref name="panel" /> is already in the tree.
        /// </summary>
        public static PanelLayoutNode Insert(PanelLayoutNode root, string target, string panel, PanelSplitDirection direction)
        {
            if (root == null || target == null || panel == null)
                return root;

            if (target == panel || !Contains(root, target) || Contains(root, panel))
                return root;

            var orientation = direction switch
            {
                PanelSplitDirection.Left or PanelSplitDirection.Right => Horizontal,
                PanelSplitDirection.Top or PanelSplitDirection.Bottom => Vertical,
                _ => null,
            };

            if (orientation == null)
                return root;

            return InsertRecursive(root, target, panel, direction, orientation);
        }

        public static PanelLayoutNode Remove(PanelLayoutNode root, string panel)
        {
            if (root == null || panel == null)
                return root;

            var result = RemoveRecursive(root, panel, out var removed);
            if (!removed || result == null)
                return root;

            return result;
        }

        /// <summary>
        ///     Move <paramref name="panel" /> next to <paramref name="target" />. <see cref="PanelSplitDirection.Center" />
        ///     swaps the two panels.
        /// </summary>
        public static PanelLayoutNode Move(PanelLayoutNode root, string panel, string target, PanelSplitDirection direction)
        {
            if (root == null || panel == null || target == null)
                return root;

            if (panel == target || !Contains(root, panel) || !Contains(root, target))
                return root;

            if (direction == PanelSplitDirection.Center)
                return Swap(root, panel, target);

            var without = Remove(root, panel);
            if (!Contains(without, target))
                return root;

            return Insert(without, target, panel, direction);
        }

        /// <summary>
        ///     Exchange the positions of two panels. Both panels keep their slots and sizes.
        /// </summary>
        public static PanelLayoutNode Swap(PanelLayoutNode root, string first, string second)
        {
            if (root == null || first == null || second == null || first == second)
                return root;

            return SwapRecursive(root, first, second);
        }

        /// <summary>
        ///     Drop unknown panels, duplicate panels and splits with fewer than two children. Missing weights are
        ///     replaced by equal weights. Returns a copy of <paramref name="fallback" /> when nothing valid remains.
        /// </summary>
        public static PanelLayoutNode Sanitize(PanelLayoutNode root, IReadOnlyCollection<string> allowed, PanelLayoutNode fallback)
        {
            var seen = new HashSet<string>();
            var result = SanitizeRecursive(root, allowed, seen);
            if (result == null)
                return SanitizeFallback(fallback, allowed);

            return result;
        }

        /// <summary>
        ///     True when every leaf is an allowed, unique panel, every split has at least two children and all
        ///     weights are usable numbers.
        /// </summary>
        public static bool IsValid(PanelLayoutNode root, IReadOnlyCollection<string> allowed)
        {
            var seen = new HashSet<string>();
            return IsValidRecursive(root, allowed, seen) && seen.Count > 0;
        }

        public static PanelLayoutNode ResizeWeights(PanelLayoutNode node, IReadOnlyList<double> weights)
        {
            if (node == null || node.Panel != null || node.Children == null)
                return node;

            return Split(node.Orientation, node.Children, weights);
        }

        public static PanelLayoutNode Preset(string name)
        {
            return name switch
            {
                "Lazygit" => Split(Vertical,
                    [
                        Split(Horizontal,
                            [
                                Split(Vertical,
                                    [
                                        Leaf(PanelIds.Changes),
                                        Leaf(PanelIds.Branches),
                                        Leaf(PanelIds.Commits),
                                        Leaf(PanelIds.Stashes),
                                    ],
                                    [0.28, 0.22, 0.32, 0.18]),
                                Split(Vertical, [Leaf(PanelIds.CommitDetails), Leaf(PanelIds.Diff)], [0.55, 0.45]),
                            ],
                            [0.30, 0.70]),
                        Leaf(PanelIds.CommitMessage),
                    ],
                    [0.76, 0.24]),
                "ThreeColumns" => Split(Horizontal,
                    [
                        Leaf(PanelIds.Branches),
                        Leaf(PanelIds.Commits),
                        Leaf(PanelIds.CommitDetails),
                    ],
                    [0.20, 0.42, 0.38]),
                _ => Split(Horizontal,
                    [
                        Leaf(PanelIds.Branches),
                        Split(Vertical, [Leaf(PanelIds.Commits), Leaf(PanelIds.CommitDetails)], [0.62, 0.38]),
                    ],
                    [0.24, 0.76]),
            };
        }

        public static readonly string[] PresetNames = ["Classic", "Lazygit", "ThreeColumns"];

        private static PanelLayoutNode InsertRecursive(PanelLayoutNode node, string target, string panel, PanelSplitDirection direction, string orientation)
        {
            if (node.Panel != null)
            {
                if (node.Panel != target)
                    return node;

                var inserted = direction is PanelSplitDirection.Left or PanelSplitDirection.Top
                    ? new List<PanelLayoutNode> { Leaf(panel), node }
                    : new List<PanelLayoutNode> { node, Leaf(panel) };

                return Split(orientation, inserted, EqualWeights(2));
            }

            if (node.Children == null)
                return node;

            if (node.Orientation == orientation)
            {
                var index = node.Children.FindIndex(child => child.Panel == target);
                if (index >= 0)
                {
                    var weights = CopyWeights(node.Weights, node.Children.Count);
                    var half = Math.Max(weights[index] * 0.5, 0.01);
                    weights[index] = half;

                    var insertAt = direction is PanelSplitDirection.Left or PanelSplitDirection.Top ? index : index + 1;
                    weights.Insert(insertAt, half);

                    var children = new List<PanelLayoutNode>(node.Children);
                    children.Insert(insertAt, Leaf(panel));
                    return Split(orientation, children, weights);
                }
            }

            var updated = new List<PanelLayoutNode>(node.Children.Count);
            var changed = false;

            foreach (var child in node.Children)
            {
                var next = InsertRecursive(child, target, panel, direction, orientation);
                changed |= !ReferenceEquals(next, child);
                updated.Add(next);
            }

            return changed ? Split(node.Orientation, updated, node.Weights) : node;
        }

        private static PanelLayoutNode RemoveRecursive(PanelLayoutNode node, string panel, out bool removed)
        {
            removed = false;

            if (node.Panel != null)
            {
                if (node.Panel != panel)
                    return node;

                removed = true;
                return null;
            }

            if (node.Children == null)
                return node;

            var weights = CopyWeights(node.Weights, node.Children.Count);
            var children = new List<PanelLayoutNode>(node.Children.Count);
            var keptWeights = new List<double>(node.Children.Count);
            var changed = false;

            for (var i = 0; i < node.Children.Count; i++)
            {
                var child = RemoveRecursive(node.Children[i], panel, out var removedChild);
                changed |= removedChild;
                if (child == null)
                    continue;

                children.Add(child);
                keptWeights.Add(weights[i]);
            }

            removed = changed;
            if (!changed)
                return node;

            if (children.Count == 0)
                return null;

            if (children.Count == 1)
                return children[0];

            return Split(node.Orientation, children, keptWeights);
        }

        private static PanelLayoutNode SwapRecursive(PanelLayoutNode node, string first, string second)
        {
            if (node.Panel != null)
            {
                if (node.Panel == first)
                    return Leaf(second);

                if (node.Panel == second)
                    return Leaf(first);

                return node;
            }

            if (node.Children == null)
                return node;

            var updated = new List<PanelLayoutNode>(node.Children.Count);
            var changed = false;

            foreach (var child in node.Children)
            {
                var next = SwapRecursive(child, first, second);
                changed |= !ReferenceEquals(next, child);
                updated.Add(next);
            }

            return changed ? Split(node.Orientation, updated, node.Weights) : node;
        }

        private static PanelLayoutNode SanitizeRecursive(PanelLayoutNode node, IReadOnlyCollection<string> allowed, HashSet<string> seen)
        {
            if (node == null)
                return null;

            if (node.Panel != null)
            {
                if (!IsAllowed(allowed, node.Panel) || !seen.Add(node.Panel))
                    return null;

                return Leaf(node.Panel);
            }

            if (node.Children == null || node.Children.Count < 2)
                return null;

            var orientation = node.Orientation == Vertical ? Vertical : Horizontal;
            var weights = CopyWeights(node.Weights, node.Children.Count);
            var children = new List<PanelLayoutNode>(node.Children.Count);
            var keptWeights = new List<double>(node.Children.Count);

            for (var i = 0; i < node.Children.Count; i++)
            {
                var child = SanitizeRecursive(node.Children[i], allowed, seen);
                if (child == null)
                    continue;

                children.Add(child);
                keptWeights.Add(weights[i]);
            }

            if (children.Count == 0)
                return null;

            if (children.Count == 1)
                return children[0];

            return Split(orientation, children, keptWeights);
        }

        private static PanelLayoutNode SanitizeFallback(PanelLayoutNode fallback, IReadOnlyCollection<string> allowed)
        {
            var seen = new HashSet<string>();
            var result = SanitizeRecursive(fallback, allowed, seen);
            if (result != null)
                return result;

            if (allowed != null)
            {
                foreach (var panel in allowed)
                    return Leaf(panel);
            }

            return Leaf(PanelIds.Commits);
        }

        private static void CollectPanels(PanelLayoutNode node, List<string> panels)
        {
            if (node == null)
                return;

            if (node.Panel != null)
            {
                if (!panels.Contains(node.Panel))
                    panels.Add(node.Panel);

                return;
            }

            if (node.Children == null)
                return;

            foreach (var child in node.Children)
                CollectPanels(child, panels);
        }

        private static bool IsValidRecursive(PanelLayoutNode node, IReadOnlyCollection<string> allowed, HashSet<string> seen)
        {
            if (node == null)
                return false;

            if (node.Panel != null)
            {
                if (node.Children != null || node.Orientation != null)
                    return false;

                return IsAllowed(allowed, node.Panel) && seen.Add(node.Panel);
            }

            if (node.Children == null || node.Children.Count < 2)
                return false;

            if (node.Orientation != Horizontal && node.Orientation != Vertical)
                return false;

            if (node.Weights == null || node.Weights.Count != node.Children.Count)
                return false;

            foreach (var weight in node.Weights)
            {
                if (!double.IsFinite(weight) || weight <= 0)
                    return false;
            }

            foreach (var child in node.Children)
            {
                if (!IsValidRecursive(child, allowed, seen))
                    return false;
            }

            return true;
        }

        private static bool IsAllowed(IReadOnlyCollection<string> allowed, string panel)
        {
            if (allowed == null)
                return false;

            foreach (var item in allowed)
            {
                if (item == panel)
                    return true;
            }

            return false;
        }

        private static List<double> EqualWeights(int count)
        {
            var weights = new List<double>(count);
            for (var i = 0; i < count; i++)
                weights.Add(1.0 / Math.Max(count, 1));

            return weights;
        }

        private static List<double> CopyWeights(IReadOnlyList<double> weights, int count)
        {
            var copy = new List<double>(count);
            for (var i = 0; i < count; i++)
            {
                var value = weights != null && i < weights.Count ? weights[i] : 0.0;
                copy.Add(value > 0 && double.IsFinite(value) ? value : 1.0);
            }

            return copy;
        }
    }
}
