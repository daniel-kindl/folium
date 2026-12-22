namespace Folium.ViewModels;

/// <summary>One language filter of the edition list.</summary>
/// <param name="Name">The language, or All.</param>
/// <param name="IsSelected">True when the list shows this language.</param>
public sealed record LanguageChoice(string Name, bool IsSelected);
