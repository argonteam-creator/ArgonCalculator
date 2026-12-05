using System;
using Avalonia.Media.Fonts;

namespace ArgonCalculator;

/// <summary>
/// Встроенная коллекция фирменного шрифта 5ka Sans Design.
/// Все TTF/OTF-файлы, помещённые в Assets/Fonts, обнаруживаются автоматически.
/// </summary>
public sealed class FiveKaFontCollection : EmbeddedFontCollection
{
    public FiveKaFontCollection()
        : base(
            new Uri("fonts:FiveKa", UriKind.Absolute),
            new Uri("avares://ArgonCalculator/Assets/Fonts", UriKind.Absolute))
    {
    }
}
