namespace Template.WindowsApp.Behaviors;

using System.ComponentModel;

using BunnyTail.XamlProperty;

using Microsoft.Xaml.Behaviors;

using Template.WindowsApp.Shell;

public sealed partial class ClosingGuardBehavior : Behavior<Window>
{
    private bool checking;

    private bool approved;

    [DependencyProperty]
    public partial bool IsBusy { get; set; }

    protected override void OnAttached()
    {
        base.OnAttached();
        AssociatedObject.Closing += OnClosing;
    }

    protected override void OnDetaching()
    {
        AssociatedObject.Closing -= OnClosing;
        base.OnDetaching();
    }

    // ReSharper disable once AsyncVoidEventHandlerMethod
    private async void OnClosing(object? sender, CancelEventArgs e)
    {
        if (approved)
        {
            return;
        }

        if (IsBusy || checking)
        {
            e.Cancel = true;
            return;
        }

        if (AssociatedObject.DataContext is not IClosingGuard guard)
        {
            return;
        }

        e.Cancel = true;
        checking = true;
        var window = AssociatedObject;
        try
        {
            if (await guard.CanCloseAsync().ConfigureAwait(true))
            {
                approved = true;
                _ = window.Dispatcher.InvokeAsync(window.Close);
            }
        }
        finally
        {
            checking = false;
        }
    }
}
