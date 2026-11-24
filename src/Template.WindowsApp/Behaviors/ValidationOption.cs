namespace Template.WindowsApp.Behaviors;

using System.Windows.Controls;

using BunnyTail.XamlProperty;

public static partial class ValidationOption
{
    private const string ItemsPropertyName = "Item[]";

    private static readonly DependencyProperty RelayProperty = DependencyProperty.RegisterAttached(
        "Relay",
        typeof(ErrorMessageRelay),
        typeof(ValidationOption),
        new PropertyMetadata(null));

    [AttachedProperty(PropertyChanged = nameof(OnErrorMessageChanged))]
    public static partial string? GetErrorMessage(TextBlock textBlock);

    public static partial void SetErrorMessage(TextBlock textBlock, string? value);

    private static void OnErrorMessageChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is not TextBlock textBlock)
        {
            return;
        }

        if (textBlock.GetValue(RelayProperty) is ErrorMessageRelay relay)
        {
            relay.Detach();
            textBlock.ClearValue(RelayProperty);
        }

        if (e.NewValue is string { Length: > 0 } key)
        {
            var next = new ErrorMessageRelay(textBlock, key);
            textBlock.SetValue(RelayProperty, next);
            next.Attach();
        }
    }

    private sealed class ErrorMessageRelay
    {
        private readonly TextBlock textBlock;

        private readonly string key;

        private readonly Action applyChanged;

        private ErrorInfo? errors;

        private string? current;

        public ErrorMessageRelay(TextBlock textBlock, string key)
        {
            this.textBlock = textBlock;
            this.key = key;
            applyChanged = ApplyChanged;
        }

        public void Attach()
        {
            textBlock.DataContextChanged += OnDataContextChanged;
            Subscribe((textBlock.DataContext as ViewModelBase)?.Errors);
            Apply(true);
        }

        public void Detach()
        {
            textBlock.DataContextChanged -= OnDataContextChanged;
            Subscribe(null);
        }

        private void OnDataContextChanged(object sender, DependencyPropertyChangedEventArgs e)
        {
            var next = (textBlock.DataContext as ViewModelBase)?.Errors;
            if (ReferenceEquals(next, errors))
            {
                return;
            }

            Subscribe(next);
            Apply(true);
        }

        private void Subscribe(ErrorInfo? next)
        {
            if (errors is not null)
            {
                errors.PropertyChanged -= OnErrorsPropertyChanged;
            }

            errors = next;

            if (errors is not null)
            {
                errors.PropertyChanged += OnErrorsPropertyChanged;
            }
        }

        private void OnErrorsPropertyChanged(object? sender, PropertyChangedEventArgs e)
        {
            if (!String.IsNullOrEmpty(e.PropertyName) && (e.PropertyName != ItemsPropertyName))
            {
                return;
            }

            if (textBlock.Dispatcher.CheckAccess())
            {
                Apply(false);
            }
            else
            {
                textBlock.Dispatcher.BeginInvoke(applyChanged);
            }
        }

        private void ApplyChanged() => Apply(false);

        private void Apply(bool initial)
        {
            var value = errors?[key];
            if (String.IsNullOrEmpty(value))
            {
                value = null;
            }

            if (!initial && (value == current))
            {
                return;
            }

            current = value;
            textBlock.Text = value ?? string.Empty;
            textBlock.Visibility = value is null ? Visibility.Collapsed : Visibility.Visible;
        }
    }
}
