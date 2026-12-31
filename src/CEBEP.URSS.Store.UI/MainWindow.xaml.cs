using System;
using System.Numerics;
using Microsoft.UI;
using Microsoft.UI.Composition;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Hosting;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Animation;
using Windows.Foundation;
using Windows.UI;
using Windows.UI.Composition;
using CEBEP.URSS.Store.UI.ViewModels;

namespace CEBEP.URSS.Store.UI;

public sealed partial class MainWindow : Window
{
    private readonly Compositor _compositor;
    private CompositionPropertySet _pointerPosition;
    private Vector3 _lastPointerPosition;
    private DispatcherTimer _raysTimer;

    public MainViewModel ViewModel => (MainViewModel)DataContext;

    public MainWindow()
    {
        InitializeComponent();
        DataContext = App.MainViewModel;

        _compositor = Window.Current.Compositor;
        SetupRaysAnimation();
        SetupPointerParallax();
        SetupPageTransitions();
        SetupTitleBar();
        SetupToasts();

        // Load settings
        LoadWindowState();

        // Set initial page
        ViewModel.PropertyChanged += ViewModel_PropertyChanged;
    }

    private void SetupTitleBar()
    {
        ExtendsContentIntoTitleBar = true;
        SetTitleBar(null); // We handle our own title bar

        AppWindow.TitleBar.ExtendsContentIntoTitleBar = true;
        AppWindow.TitleBar.ButtonBackgroundColor = Colors.Transparent;
        AppWindow.TitleBar.ButtonInactiveBackgroundColor = Colors.Transparent;
        AppWindow.TitleBar.ButtonForegroundColor = Colors.White;
    }

    private void SetupRaysAnimation()
    {
        // Create rays geometry
        var geometry = CreateRaysGeometry();
        RaysPath.Data = geometry;

        // Position rays
        Canvas.SetLeft(RaysPath, 900);
        Canvas.SetTop(RaysPath, 200);

        // Animate rotation
        var animation = _compositor.CreateScalarKeyFrameAnimation();
        animation.InsertKeyFrame(0f, 0f);
        animation.InsertKeyFrame(1f, 360f);
        animation.Duration = TimeSpan.FromSeconds(120);
        animation.IterationBehavior = AnimationIterationBehavior.Forever;

        var visual = ElementCompositionPreview.GetElementVisual(RaysPath);
        visual.CenterPoint = new Vector3(0, 0, 0);
        visual.StartAnimation("RotationAngleInDegrees", animation);
    }

    private PathGeometry CreateRaysGeometry()
    {
        var geometry = new PathGeometry();
        var figure = new PathFigure { StartPoint = new Point(0, 0) };
        var segments = new PathSegmentCollection();

        for (int deg = 0; deg < 18; deg++)
        {
            double a = deg * Math.PI / 9;
            double z = a + 0.17;

            var segment1 = new LineSegment { Point = new Point(1400 * Math.Cos(a), 1400 * Math.Sin(a)) };
            var segment2 = new LineSegment { Point = new Point(1400 * Math.Cos(z), 1400 * Math.Sin(z)) };
            var segment3 = new LineSegment { Point = new Point(0, 0) };

            segments.Add(segment1);
            segments.Add(segment2);
            segments.Add(segment3);
        }

        figure.Segments = segments;
        geometry.Figures.Add(figure);
        return geometry;
    }

    private void SetupPointerParallax()
    {
        _pointerPosition = _compositor.CreatePropertySet();
        _pointerPosition.InsertScalar("X", 0);
        _pointerPosition.InsertScalar("Y", 0);

        var expression = _compositor.CreateExpressionAnimation();
        expression.Expression = "Vector3(PointerPosition.X, PointerPosition.Y, 0)";
        expression.SetReferenceParameter("PointerPosition", _pointerPosition);

        var skyVisual = ElementCompositionPreview.GetElementVisual(RaysCanvas);
        skyVisual.StartAnimation("Offset", expression);

        PointerMoved += MainWindow_PointerMoved;
    }

    private void MainWindow_PointerMoved(object sender, Microsoft.UI.Xaml.Input.PointerRoutedEventArgs e)
    {
        var point = e.GetCurrentPoint(this).Position;
        _pointerPosition.InsertScalar("X", (float)(-point.X / 40));
        _pointerPosition.InsertScalar("Y", (float)(-point.Y / 40));
    }

    private void SetupPageTransitions()
    {
        // Page slide animation on navigation
        ViewModel.PropertyChanged += (s, e) =>
        {
            if (e.PropertyName == nameof(ViewModel.CurrentPage))
            {
                AnimatePageTransition();
            }
        };
    }

    private void AnimatePageTransition()
    {
        var animation = _compositor.CreateScalarKeyFrameAnimation();
        animation.InsertKeyFrame(0f, 60f);
        animation.InsertKeyFrame(1f, 0f);
        animation.Duration = TimeSpan.FromSeconds(0.4);
        animation.Target = "Translation.X";

        var visual = ElementCompositionPreview.GetElementVisual(PageContent);
        visual.StartAnimation("Translation.X", animation);

        // Also animate opacity
        var opacityAnim = _compositor.CreateScalarKeyFrameAnimation();
        opacityAnim.InsertKeyFrame(0f, 0f);
        opacityAnim.InsertKeyFrame(1f, 1f);
        opacityAnim.Duration = TimeSpan.FromSeconds(0.35);
        visual.StartAnimation("Opacity", opacityAnim);
    }

    private void SetupToasts()
    {
        // Toast container is in XAML
    }

    public void ShowToast(string message, ToastType type = ToastType.Info)
    {
        var color = type switch
        {
            ToastType.Success => Color.FromArgb(255, 46, 158, 91),
            ToastType.Error => Color.FromArgb(255, 229, 72, 77),
            ToastType.Warning => Color.FromArgb(255, 245, 165, 36),
            _ => Color.FromArgb(255, 226, 180, 92)
        };

        var toast = new Border
        {
            Background = new SolidColorBrush(Color.FromArgb(242, 16, 16, 16)),
            BorderBrush = new SolidColorBrush(color),
            BorderThickness = new Thickness(5, 0, 0, 0),
            Padding = new Thickness(14, 10),
            Margin = new Thickness(0, 8, 0, 0),
            MaxWidth = 380,
            Child = new TextBlock
            {
                Text = message,
                Foreground = new SolidColorBrush(Colors.White),
                TextWrapping = TextWrapping.Wrap
            }
        };

        ToastsPanel.Children.Add(toast);

        var timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(5) };
        timer.Tick += (s, e) =>
        {
            timer.Stop();
            ToastsPanel.Children.Remove(toast);
        };
        timer.Start();
    }

    private void ViewModel_PropertyChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(ViewModel.StatusText))
        {
            // Status text updated
        }
    }

    private void LoadWindowState()
    {
        // Load from settings
    }

    // Event handlers
    private void NavButton_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button btn && btn.Tag is string pageKey)
        {
            ViewModel.NavigateCommand.Execute(pageKey);
        }
    }

    private void SidebarToggle_Click(object sender, RoutedEventArgs e)
    {
        ViewModel.ToggleSidebarCommand.Execute(null);
    }

    private void Minimize_Click(object sender, RoutedEventArgs e)
    {
        AppWindow.Presenter.Kind = AppWindowPresenterKind.CompactOverlay;
        AppWindow.Presenter.Kind = AppWindowPresenterKind.Default; // This minimizes
    }

    private void Maximize_Click(object sender, RoutedEventArgs e)
    {
        if (AppWindow.Presenter.Kind == AppWindowPresenterKind.FullScreen)
        {
            AppWindow.SetPresenter(AppWindowPresenterKind.Default);
        }
        else
        {
            AppWindow.SetPresenter(AppWindowPresenterKind.FullScreen);
        }
    }

    private void Close_Click(object sender, RoutedEventArgs e)
    {
        Close();
    }

    public enum ToastType
    {
        Info,
        Success,
        Warning,
        Error
    }
}