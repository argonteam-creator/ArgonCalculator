using Avalonia.Controls;
using Avalonia.Controls.Templates;
using System;
using System.Diagnostics.CodeAnalysis;
using ArgonCalculator.ViewModels;

namespace ArgonCalculator;

/// <summary>
/// Находит представление по типу модели представления.
/// </summary>
[RequiresUnreferencedCode(
    "Default implementation of ViewLocator involves reflection which may be trimmed away.",
    Url = "https://docs.avaloniaui.net/docs/concepts/view-locator")]
public sealed class ViewLocator : IDataTemplate
{
    public Control? Build(object? param)
    {
        if (param is null)
            return null;

        Type viewModelType = param.GetType();
        string? viewModelNamespace = viewModelType.Namespace;
        if (string.IsNullOrWhiteSpace(viewModelNamespace))
            return null;

        string viewNamespace = viewModelNamespace.Replace(
            ".ViewModels",
            ".Views",
            StringComparison.Ordinal);

        const string viewModelSuffix = "ViewModel";
        string viewClassName = viewModelType.Name.EndsWith(
            viewModelSuffix,
            StringComparison.Ordinal)
            ? viewModelType.Name[..^viewModelSuffix.Length]
            : viewModelType.Name;

        string viewName = $"{viewNamespace}.{viewClassName}";
        Type? viewType = viewModelType.Assembly.GetType(viewName);

        return viewType is not null &&
               Activator.CreateInstance(viewType) is Control view
            ? view
            : new TextBlock { Text = $"Представление не найдено: {viewName}" };
    }

    public bool Match(object? data) => data is ViewModelBase;
}
