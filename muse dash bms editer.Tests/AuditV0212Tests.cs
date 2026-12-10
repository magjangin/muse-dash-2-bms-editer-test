using System;
using System.Reflection;
using Avalonia.Threading;
using bms_editer.ViewModels;
using Xunit;

namespace bms_editer.Tests;

// v0.2.12 Dispatcher.UIThread / 창 수명주기 / 비유한 스크롤 가드 회귀 테스트.
public sealed class AuditV0212Tests
{
    [Fact]
    public void MainWindow_창이_닫힌_뒤_ScrollToRatioRequested_및_Dispatcher_작업이_예외없이_무시된다() =>
        HoldTestSupport.RunOnUiThread(() =>
        {
            var vm = new MainWindowViewModel();
            var window = new MainWindow { DataContext = vm };
            window.Show();
            Dispatcher.UIThread.RunJobs();

            // 닫기 직전 큐에 스크롤 요청을 올려두고 바로 닫는다.
            var scrollMethod = typeof(MainWindow).GetMethod(
                "ScrollEditorToRatio",
                BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.NotNull(scrollMethod);
            scrollMethod!.Invoke(window, new object[] { 0.5 });

            window.Close();
            var ex = Record.Exception(() => Dispatcher.UIThread.RunJobs());
            Assert.Null(ex);
        });

    [Fact]
    public void MainWindow_닫힌_뒤_ViewModel_이벤트_구독이_해제된다() =>
        HoldTestSupport.RunOnUiThread(() =>
        {
            var vm = new MainWindowViewModel();
            var window = new MainWindow { DataContext = vm };
            window.Show();
            Dispatcher.UIThread.RunJobs();

            var boundField = typeof(MainWindow).GetField(
                "_boundVm",
                BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.NotNull(boundField);
            Assert.Same(vm, boundField!.GetValue(window));

            window.Close();
            Dispatcher.UIThread.RunJobs();

            Assert.Null(boundField.GetValue(window));
        });

    [Fact]
    public void MainWindow_ScrollEditorToRatio_비유한_값은_무시된다() =>
        HoldTestSupport.RunOnUiThread(() =>
        {
            var vm = new MainWindowViewModel { OggDurationSeconds = 60.0 };
            var window = new MainWindow { DataContext = vm };
            window.Show();
            Dispatcher.UIThread.RunJobs();

            var scrollMethod = typeof(MainWindow).GetMethod(
                "ScrollEditorToRatio",
                BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.NotNull(scrollMethod);

            var ex = Record.Exception(() =>
            {
                scrollMethod!.Invoke(window, new object[] { double.NaN });
                scrollMethod.Invoke(window, new object[] { double.PositiveInfinity });
                Dispatcher.UIThread.RunJobs();
            });
            Assert.Null(ex);

            window.Close();
        });
}
