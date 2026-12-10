using System.Collections.ObjectModel;
using System.Reflection;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Threading;
using bms_editer.Models;
using bms_editer.ViewModels;
using bms_editer.Views.Controls;
using Xunit;

namespace bms_editer.Tests;

// v0.2.15 NoteGridControl INotifyCollectionChanged 캐시 무효화 및 구독 해제 회귀 테스트.
public sealed class AuditV0215Tests
{
    [Fact]
    public void NoteGridControl_Notes_동일_개수_교체시_정렬_캐시와_표시_레인이_즉시_갱신된다() =>
        HoldTestSupport.RunOnUiThread(() =>
        {
            var lanes = LaneDefinition.CreateDefault();
            var notes = new BulkObservableCollection<BmsNote>
            {
                new() { Measure = 1, LaneId = "13", Position = 0.0, WavKey = "01" },
            };

            var grid = new NoteGridControl
            {
                Lanes = lanes,
                Notes = notes,
                HideUnusedLanes = true,
                Width = 200,
                Height = 600,
            };

            var window = new Window { Content = grid, Width = 220, Height = 620 };
            window.Show();
            Dispatcher.UIThread.RunJobs();

            // 동일 개수(1개)로 레인과 마디를 교체한다.
            notes[0] = new BmsNote { Measure = 5, LaneId = "14", Position = 0.5, WavKey = "01" };
            Dispatcher.UIThread.RunJobs();

            var getSorted = typeof(NoteGridControl).GetMethod(
                "GetSortedNotes",
                BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.NotNull(getSorted);

            var sorted = (BmsNote[])getSorted!.Invoke(grid, new object[] { notes })!;
            Assert.Single(sorted);
            Assert.Equal(5, sorted[0].Measure);
            Assert.Equal("14", sorted[0].LaneId);

            window.Close();
        });

    [Fact]
    public void NoteGridControl_SelectedNotes_동일_인스턴스_변경시_선택_캐시가_갱신된다() =>
        HoldTestSupport.RunOnUiThread(() =>
        {
            var noteA = new BmsNote { Measure = 1, LaneId = "13", Position = 0.0, WavKey = "01" };
            var noteB = new BmsNote { Measure = 2, LaneId = "14", Position = 0.5, WavKey = "01" };
            var notes = new ObservableCollection<BmsNote> { noteA, noteB };
            var selected = new ObservableCollection<BmsNote> { noteA };

            var grid = new NoteGridControl
            {
                Lanes = LaneDefinition.CreateDefault(),
                Notes = notes,
                SelectedNotes = selected,
                Width = 200,
                Height = 600,
            };

            var window = new Window { Content = grid, Width = 220, Height = 620 };
            window.Show();
            Dispatcher.UIThread.RunJobs();

            selected.Clear();
            selected.Add(noteB);
            Dispatcher.UIThread.RunJobs();
            using var _ = window.CaptureRenderedFrame();

            var cachedField = typeof(NoteGridControl).GetField(
                "_cachedSelectedSet",
                BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.NotNull(cachedField);

            var set = cachedField!.GetValue(grid) as System.Collections.Generic.HashSet<BmsNote>;
            Assert.NotNull(set);
            Assert.Contains(noteB, set!);
            Assert.DoesNotContain(noteA, set!);

            window.Close();
        });

    [Fact]
    public void NoteGridControl_시각_트리_분리시_컬렉션_구독이_해제된다() =>
        HoldTestSupport.RunOnUiThread(() =>
        {
            var notes = new BulkObservableCollection<BmsNote>();
            var selected = new ObservableCollection<BmsNote>();
            var grid = new NoteGridControl
            {
                Lanes = LaneDefinition.CreateDefault(),
                Notes = notes,
                SelectedNotes = selected,
                Width = 200,
                Height = 600,
            };

            var window = new Window { Content = grid, Width = 220, Height = 620 };
            window.Show();
            Dispatcher.UIThread.RunJobs();

            var subNotes = typeof(NoteGridControl).GetField("_subscribedNotes", BindingFlags.Instance | BindingFlags.NonPublic);
            var subSelected = typeof(NoteGridControl).GetField("_subscribedSelectedNotes", BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.NotNull(subNotes?.GetValue(grid));
            Assert.NotNull(subSelected?.GetValue(grid));

            window.Close();
            Dispatcher.UIThread.RunJobs();

            Assert.Null(subNotes!.GetValue(grid));
            Assert.Null(subSelected!.GetValue(grid));
        });
}
