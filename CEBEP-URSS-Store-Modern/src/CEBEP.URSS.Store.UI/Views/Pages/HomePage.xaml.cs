using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media.Animation;
using System;
using CEBEP.URSS.Store.UI.ViewModels;

namespace CEBEP.URSS.Store.UI.Views.Pages;

public sealed partial class HomePage : Page
{
    public HomeViewModel ViewModel => (HomeViewModel)DataContext;

    public HomePage()
    {
        InitializeComponent();
        Loaded += HomePage_Loaded;
    }

    private void HomePage_Loaded(object sender, RoutedEventArgs e)
    {
        // Animate hero entrance
        AnimateHeroEntrance();

        // Start gauge animations
        AnimateGauges();

        // Animate cards
        AnimateCards();
    }

    private void AnimateHeroEntrance()
    {
        // Star rotation
        var starAnim = new DoubleAnimation
        {
            From = 0,
            To = 360,
            Duration = TimeSpan.FromSeconds(24),
            RepeatBehavior = RepeatBehavior.Forever,
            EasingFunction = new CubicEase { EasingMode = EasingMode.Linear }
        };
        StarRotate.BeginAnimation(RotateTransform.AngleProperty, starAnim);

        // Hero slide up
        var heroSlide = new DoubleAnimation
        {
            From = 40,
            To = 0,
            Duration = TimeSpan.FromSeconds(0.6),
            EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
        };
        HeroSlide.BeginAnimation(TranslateTransform.YProperty, heroSlide);

        // Hero fade in
        var heroFade = new DoubleAnimation
        {
            From = 0,
            To = 1,
            Duration = TimeSpan.FromSeconds(0.5),
            EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
        };
        ContentPanel.BeginAnimation(UIElement.OpacityProperty, heroFade);
    }

    private void AnimateGauges()
    {
        // Gauges are animated via ViewModel updates
    }

    private void AnimateCards()
    {
        // Cards animate on load via ItemsRepeater
    }

    private void NavigateToRuntimes_Click(object sender, RoutedEventArgs e)
    {
        ViewModel.NavigateToRuntimesCommand.Execute(null);
    }

    private void NavigateToCleanup_Click(object sender, RoutedEventArgs e)
    {
        ViewModel.NavigateToCleanupCommand.Execute(null);
    }

    private void NavigateToOptimize_Click(object sender, RoutedEventArgs e)
    {
        ViewModel.NavigateToOptimizeCommand.Execute(null);
    }
}