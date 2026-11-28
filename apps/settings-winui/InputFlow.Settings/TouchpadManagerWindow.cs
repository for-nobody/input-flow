using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Windows.Graphics;

namespace InputFlow_Settings;

internal sealed class TouchpadManagerWindow : Window
{
    private bool _allowClose;

    public TouchpadManagerPage Page { get; }

    public TouchpadManagerWindow(MainPage host)
    {
        Title = AppResources.Get("Manager_WindowTitle");
        Page = new TouchpadManagerPage(host, BringForward);
        var titleBar = new TitleBar
        {
            Title = Title,
            IconSource = new ImageIconSource { ImageSource = new Microsoft.UI.Xaml.Media.Imaging.BitmapImage(new Uri("ms-appx:///Assets/AppIcon.ico")) },
        };
        var root = new Grid();
        root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
        root.Children.Add(titleBar);
        Grid.SetRow(Page, 1);
        root.Children.Add(Page);
        Content = root;
        SystemBackdrop = new MicaBackdrop();
        ExtendsContentIntoTitleBar = true;
        SetTitleBar(titleBar);
        AppWindow.SetIcon(Path.Combine(AppContext.BaseDirectory, "Assets", "AppIcon.ico"));
        AppWindow.Resize(new SizeInt32(1040, 760));
        AppWindow.Closing += Closing;
        Closed += (_, _) => AppWindow.Closing -= Closing;

        async void Closing(AppWindow sender, AppWindowClosingEventArgs args)
        {
            if (_allowClose) return;
            args.Cancel = true;
            await host.RequestCloseManagerAsync(this);
        }
    }

    public void BringForward()
    {
        if (AppWindow.Presenter is OverlappedPresenter { State: OverlappedPresenterState.Minimized } presenter)
            presenter.Restore();
        Activate();
    }

    public void ClosePrepared()
    {
        Page.CloseCanvases();
        _allowClose = true;
        Close();
    }
}
