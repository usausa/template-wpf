namespace Template.WindowsApp.Shell;

public interface IClosingGuard
{
    Task<bool> CanCloseAsync();
}
