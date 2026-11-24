namespace Template.WindowsApp.Behaviors;

using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;

using Smart.Mvvm.ViewModels;

public sealed class ValidationOptionTests
{
    private static async Task RunInSta(Action action)
    {
        var source = new TaskCompletionSource<Dispatcher>(TaskCreationOptions.RunContinuationsAsynchronously);
        var thread = new Thread(() =>
        {
            source.SetResult(Dispatcher.CurrentDispatcher);
            Dispatcher.Run();
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.IsBackground = true;
        thread.Start();

        var dispatcher = await source.Task;
        try
        {
            dispatcher.Invoke(action);
        }
        finally
        {
            dispatcher.InvokeShutdown();
            thread.Join();
        }
    }

    private static TextBlock CreateMessage(string key, object? dataContext)
    {
        var textBlock = new TextBlock { DataContext = dataContext };
        ValidationOption.SetErrorMessage(textBlock, key);
        return textBlock;
    }

    [Fact]
    public Task HidesMessageWithoutError() => RunInSta(static () =>
    {
        // Arrange
        using var vm = new TestViewModel();

        // Act
        var textBlock = CreateMessage("A", vm);

        // Assert
        Assert.Equal(Visibility.Collapsed, textBlock.Visibility);
        Assert.Equal(string.Empty, textBlock.Text);
    });

    [Fact]
    public Task ShowsFirstMessageWhenErrorIsAdded() => RunInSta(static () =>
    {
        // Arrange
        using var vm = new TestViewModel();
        var textBlock = CreateMessage("A", vm);

        // Act
        vm.Errors.AddError("A", "first");
        vm.Errors.AddError("A", "second");

        // Assert
        Assert.Equal(Visibility.Visible, textBlock.Visibility);
        Assert.Equal("first", textBlock.Text);
    });

    [Fact]
    public Task HidesMessageWhenErrorIsCleared() => RunInSta(static () =>
    {
        // Arrange
        using var vm = new TestViewModel();
        vm.Errors.AddError("A", "error");
        var textBlock = CreateMessage("A", vm);

        // Act
        vm.Errors.ClearErrors("A");

        // Assert
        Assert.Equal(Visibility.Collapsed, textBlock.Visibility);
        Assert.Equal(string.Empty, textBlock.Text);
    });

    [Fact]
    public Task IgnoresErrorsOfOtherKeys() => RunInSta(static () =>
    {
        // Arrange
        using var vm = new TestViewModel();
        var textBlock = CreateMessage("A", vm);

        // Act
        vm.Errors.AddError("B", "error");

        // Assert
        Assert.Equal(Visibility.Collapsed, textBlock.Visibility);
    });

    [Fact]
    public Task ShowsErrorThatExistsBeforeAttached() => RunInSta(static () =>
    {
        // Arrange
        using var vm = new TestViewModel();
        vm.Errors.AddError("A", "error");

        // Act
        var textBlock = CreateMessage("A", vm);

        // Assert
        Assert.Equal(Visibility.Visible, textBlock.Visibility);
        Assert.Equal("error", textBlock.Text);
    });

    [Fact]
    public Task FollowsDataContextChange() => RunInSta(static () =>
    {
        // Arrange
        using var first = new TestViewModel();
        using var second = new TestViewModel();
        first.Errors.AddError("A", "error");
        var textBlock = CreateMessage("A", first);

        // Act
        textBlock.DataContext = second;
        first.Errors.AddError("A", "ignored");

        // Assert
        Assert.Equal(Visibility.Collapsed, textBlock.Visibility);
        Assert.Equal(string.Empty, textBlock.Text);
    });

    [Fact]
    public Task StopsFollowingWhenKeyIsCleared() => RunInSta(static () =>
    {
        // Arrange
        using var vm = new TestViewModel();
        var textBlock = CreateMessage("A", vm);

        // Act
        ValidationOption.SetErrorMessage(textBlock, null);
        vm.Errors.AddError("A", "error");

        // Assert
        Assert.Equal(Visibility.Collapsed, textBlock.Visibility);
    });

    private sealed class TestViewModel : ViewModelBase;
}
