using System;
using System.Collections.Generic;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Messaging;
using Microsoft.Extensions.DependencyInjection;
using CEBEP.URSS.Store.Wpf.ViewModels;

namespace CEBEP.URSS.Store.Wpf.Services;

public interface INavigationService
{
    event Action<string>? Navigated;
    void NavigateTo(string pageKey);
    void NavigateTo(string pageKey, object? parameter);
    void GoBack();
    bool CanGoBack { get; }
}

public partial class NavigationService : ObservableObject, INavigationService
{
    private readonly IServiceProvider _serviceProvider;
    private readonly Stack<string> _navigationStack = new();
    private string _currentPage = string.Empty;

    public event Action<string>? Navigated;

    public bool CanGoBack => _navigationStack.Count > 0;

    public NavigationService(IServiceProvider serviceProvider)
    {
        _serviceProvider = serviceProvider;
    }

    public void NavigateTo(string pageKey)
    {
        NavigateTo(pageKey, null);
    }

    public void NavigateTo(string pageKey, object? parameter)
    {
        if (_currentPage != pageKey)
        {
            if (!string.IsNullOrEmpty(_currentPage))
                _navigationStack.Push(_currentPage);

            _currentPage = pageKey;
            Navigated?.Invoke(pageKey);
        }
    }

    public void GoBack()
    {
        if (_navigationStack.Count > 0)
        {
            var previousPage = _navigationStack.Pop();
            _currentPage = previousPage;
            Navigated?.Invoke(previousPage);
        }
    }

    public T? GetViewModel<T>() where T : class
    {
        return _serviceProvider.GetService<T>();
    }
}