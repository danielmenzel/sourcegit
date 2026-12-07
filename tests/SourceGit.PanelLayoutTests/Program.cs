using System;
using System.Collections.Generic;

using SourceGit.Models;

namespace SourceGit.PanelLayoutTests
{
    internal static class Program
    {
        private static int Main()
        {
            var tests = new (string Name, Action Run)[]
            {
                (nameof(InsertRightCreatesHorizontalSplit), InsertRightCreatesHorizontalSplit),
                (nameof(InsertTopCreatesVerticalSplitWithNewPanelFirst), InsertTopCreatesVerticalSplitWithNewPanelFirst),
                (nameof(InsertIntoMatchingOrientationAddsSibling), InsertIntoMatchingOrientationAddsSibling),
                (nameof(InsertRejectsDuplicatesAndUnknownTargets), InsertRejectsDuplicatesAndUnknownTargets),
                (nameof(RemoveCollapsesSingleChildSplit), RemoveCollapsesSingleChildSplit),
                (nameof(RemoveKeepsTheLastPanel), RemoveKeepsTheLastPanel),
                (nameof(RemoveKeepsWeightsOfRemainingChildren), RemoveKeepsWeightsOfRemainingChildren),
                (nameof(MoveChangesOrderWithoutDuplicates), MoveChangesOrderWithoutDuplicates),
                (nameof(MoveCenterSwapsPanels), MoveCenterSwapsPanels),
                (nameof(MoveRejectsUnknownPanels), MoveRejectsUnknownPanels),
                (nameof(InsertHalvesTheTargetWeight), InsertHalvesTheTargetWeight),
                (nameof(SanitizeDropsUnknownAndDuplicatePanels), SanitizeDropsUnknownAndDuplicatePanels),
                (nameof(SanitizeCollapsesSplitsWithOneChild), SanitizeCollapsesSplitsWithOneChild),
                (nameof(SanitizeFallsBackWhenNothingIsValid), SanitizeFallsBackWhenNothingIsValid),
                (nameof(PanelsReturnsLeftToRightOrder), PanelsReturnsLeftToRightOrder),
                (nameof(IsValidAcceptsPresets), IsValidAcceptsPresets),
                (nameof(IsValidRejectsUnknownPanels), IsValidRejectsUnknownPanels),
                (nameof(IsValidRejectsDuplicatePanels), IsValidRejectsDuplicatePanels),
                (nameof(IsValidRejectsSingleChildSplits), IsValidRejectsSingleChildSplits),
                (nameof(IsValidRejectsBadWeights), IsValidRejectsBadWeights),
                (nameof(IsValidRejectsLeafWithSplitData), IsValidRejectsLeafWithSplitData),
            };

            int failures = 0;
            foreach (var test in tests)
            {
                try
                {
                    test.Run();
                    Console.WriteLine($"PASS {test.Name}");
                }
                catch (Exception ex)
                {
                    failures++;
                    Console.Error.WriteLine($"FAIL {test.Name}: {ex.Message}");
                }
            }

            Console.WriteLine($"{tests.Length - failures}/{tests.Length} tests passed.");
            return failures == 0 ? 0 : 1;
        }

        private static void InsertRightCreatesHorizontalSplit()
        {
            var root = PanelLayout.Insert(PanelLayout.Leaf("A"), "A", "B", PanelSplitDirection.Right);
            Equal(PanelLayout.Horizontal, root.Orientation);
            Sequence(new[] { "A", "B" }, PanelLayout.Panels(root));
            Equal(2, root.Weights.Count);
        }

        private static void InsertTopCreatesVerticalSplitWithNewPanelFirst()
        {
            var root = PanelLayout.Insert(PanelLayout.Leaf("A"), "A", "B", PanelSplitDirection.Top);
            Equal(PanelLayout.Vertical, root.Orientation);
            Sequence(new[] { "B", "A" }, PanelLayout.Panels(root));
        }

        private static void InsertIntoMatchingOrientationAddsSibling()
        {
            var root = PanelLayout.Row(PanelLayout.Leaf("A"), PanelLayout.Leaf("B"));
            var updated = PanelLayout.Insert(root, "A", "C", PanelSplitDirection.Right);
            Equal(root.Orientation, updated.Orientation);
            Equal(3, updated.Children.Count);
            Sequence(new[] { "A", "C", "B" }, PanelLayout.Panels(updated));
        }

        private static void InsertRejectsDuplicatesAndUnknownTargets()
        {
            var root = PanelLayout.Row(PanelLayout.Leaf("A"), PanelLayout.Leaf("B"));
            Same(root, PanelLayout.Insert(root, "A", "B", PanelSplitDirection.Left));
            Same(root, PanelLayout.Insert(root, "X", "C", PanelSplitDirection.Left));
        }

        private static void RemoveCollapsesSingleChildSplit()
        {
            var root = PanelLayout.Row(PanelLayout.Leaf("A"), PanelLayout.Leaf("B"));
            var updated = PanelLayout.Remove(root, "B");
            Equal("A", updated.Panel);
        }

        private static void RemoveKeepsTheLastPanel()
        {
            var root = PanelLayout.Leaf("A");
            Same(root, PanelLayout.Remove(root, "A"));
        }

        private static void RemoveKeepsWeightsOfRemainingChildren()
        {
            var root = PanelLayout.Split(PanelLayout.Horizontal,
                new[] { PanelLayout.Leaf("A"), PanelLayout.Leaf("B"), PanelLayout.Leaf("C") },
                new[] { 1.0, 2.0, 3.0 });

            var updated = PanelLayout.Remove(root, "B");
            Equal(2, updated.Weights.Count);
            Equal(1.0, updated.Weights[0]);
            Equal(3.0, updated.Weights[1]);
        }

        private static void MoveChangesOrderWithoutDuplicates()
        {
            var root = PanelLayout.Row(PanelLayout.Leaf("A"), PanelLayout.Leaf("B"));
            var updated = PanelLayout.Move(root, "A", "B", PanelSplitDirection.Right);
            Sequence(new[] { "B", "A" }, PanelLayout.Panels(updated));
            Equal(2, PanelLayout.Panels(updated).Count);
        }

        private static void MoveCenterSwapsPanels()
        {
            var root = PanelLayout.Row(PanelLayout.Leaf("A"), PanelLayout.Leaf("B"));
            var updated = PanelLayout.Move(root, "A", "B", PanelSplitDirection.Center);
            Sequence(new[] { "B", "A" }, PanelLayout.Panels(updated));
        }

        private static void MoveRejectsUnknownPanels()
        {
            var root = PanelLayout.Row(PanelLayout.Leaf("A"), PanelLayout.Leaf("B"));
            Same(root, PanelLayout.Move(root, "X", "B", PanelSplitDirection.Left));
            Same(root, PanelLayout.Move(root, "A", "X", PanelSplitDirection.Left));
            Same(root, PanelLayout.Move(root, "A", "A", PanelSplitDirection.Left));
        }

        private static void InsertHalvesTheTargetWeight()
        {
            var root = PanelLayout.Split(PanelLayout.Horizontal,
                new[] { PanelLayout.Leaf("A"), PanelLayout.Leaf("B") },
                new[] { 1.0, 3.0 });

            var updated = PanelLayout.Insert(root, "A", "C", PanelSplitDirection.Right);
            Equal(3, updated.Weights.Count);
            Equal(0.5, updated.Weights[0]);
            Equal(0.5, updated.Weights[1]);
            Equal(3.0, updated.Weights[2]);
        }

        private static void SanitizeDropsUnknownAndDuplicatePanels()
        {
            var root = PanelLayout.Row(
                PanelLayout.Leaf("A"),
                PanelLayout.Leaf("Unknown"),
                PanelLayout.Leaf("A"),
                PanelLayout.Leaf("B"));

            var allowed = new[] { "A", "B" };
            var sanitized = PanelLayout.Sanitize(root, allowed, PanelLayout.Leaf("A"));
            Sequence(new[] { "A", "B" }, PanelLayout.Panels(sanitized));
        }

        private static void SanitizeCollapsesSplitsWithOneChild()
        {
            var root = PanelLayout.Row(
                PanelLayout.Leaf("A"),
                PanelLayout.Column(PanelLayout.Leaf("B"), PanelLayout.Leaf("Unknown")));

            var allowed = new[] { "A", "B" };
            var sanitized = PanelLayout.Sanitize(root, allowed, PanelLayout.Leaf("A"));
            Equal(PanelLayout.Horizontal, sanitized.Orientation);
            Sequence(new[] { "A", "B" }, PanelLayout.Panels(sanitized));
        }

        private static void SanitizeFallsBackWhenNothingIsValid()
        {
            var root = PanelLayout.Row(PanelLayout.Leaf("Unknown"), PanelLayout.Leaf("AlsoUnknown"));
            var allowed = new[] { "A", "B" };
            var sanitized = PanelLayout.Sanitize(root, allowed, PanelLayout.Leaf("B"));
            Sequence(new[] { "B" }, PanelLayout.Panels(sanitized));
        }

        private static void PanelsReturnsLeftToRightOrder()
        {
            var root = PanelLayout.Row(
                PanelLayout.Column(PanelLayout.Leaf("A"), PanelLayout.Leaf("B")),
                PanelLayout.Leaf("C"));

            Sequence(new[] { "A", "B", "C" }, PanelLayout.Panels(root));
        }

        private static void IsValidAcceptsPresets()
        {
            var allowed = new[] { PanelIds.Branches, PanelIds.Commits, PanelIds.CommitDetails, PanelIds.Changes, PanelIds.Diff, PanelIds.CommitMessage, PanelIds.Stashes, PanelIds.StashDiff };
            foreach (var name in PanelLayout.PresetNames)
                Equal(true, PanelLayout.IsValid(PanelLayout.Preset(name), allowed));
        }

        private static void IsValidRejectsUnknownPanels()
        {
            var root = PanelLayout.Row(PanelLayout.Leaf("A"), PanelLayout.Leaf("Unknown"));
            Equal(false, PanelLayout.IsValid(root, new[] { "A", "B" }));
        }

        private static void IsValidRejectsDuplicatePanels()
        {
            var root = PanelLayout.Row(PanelLayout.Leaf("A"), PanelLayout.Leaf("A"));
            Equal(false, PanelLayout.IsValid(root, new[] { "A", "B" }));
        }

        private static void IsValidRejectsSingleChildSplits()
        {
            var root = new PanelLayoutNode
            {
                Orientation = PanelLayout.Horizontal,
                Children = [PanelLayout.Leaf("A")],
                Weights = [1.0],
            };
            Equal(false, PanelLayout.IsValid(root, new[] { "A" }));
        }

        private static void IsValidRejectsBadWeights()
        {
            var root = new PanelLayoutNode
            {
                Orientation = PanelLayout.Horizontal,
                Children = [PanelLayout.Leaf("A"), PanelLayout.Leaf("B")],
                Weights = [0.0, 1.0],
            };
            Equal(false, PanelLayout.IsValid(root, new[] { "A", "B" }));
        }

        private static void IsValidRejectsLeafWithSplitData()
        {
            var root = new PanelLayoutNode
            {
                Panel = "A",
                Children = [PanelLayout.Leaf("B")],
                Weights = [1.0],
            };
            Equal(false, PanelLayout.IsValid(root, new[] { "A", "B" }));
        }

        private static void Same(object expected, object actual)
        {
            if (!ReferenceEquals(expected, actual))
                throw new Exception("expected the same instance");
        }

        private static void Sequence(IReadOnlyList<string> expected, IReadOnlyList<string> actual)
        {
            if (expected.Count != actual.Count)
                throw new Exception($"expected {expected.Count} panels, got {actual.Count}");

            for (var i = 0; i < expected.Count; i++)
            {
                if (expected[i] != actual[i])
                    throw new Exception($"expected [{string.Join(", ", expected)}], got [{string.Join(", ", actual)}]");
            }
        }

        private static void Equal<T>(T expected, T actual)
        {
            if (!EqualityComparer<T>.Default.Equals(expected, actual))
                throw new Exception($"expected {expected}, got {actual}");
        }
    }
}
