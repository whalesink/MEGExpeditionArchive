using System.Windows;
using System.Windows.Controls;

namespace MEGExpeditionArchive;

public class CardPanel : Panel
{
    private const double Gap = 18;
    private const double HeightOfCard = 212;
    private static int Columns(double width) => Math.Max(1, (int)((width + Gap) / 312));

    protected override Size MeasureOverride(Size availableSize)
    {
        int columns = Columns(availableSize.Width);
        double width = (availableSize.Width + Gap) / columns - Gap;
        foreach (UIElement child in InternalChildren) child.Measure(new Size(width, HeightOfCard));
        int rows = (InternalChildren.Count + columns - 1) / columns;
        return new Size(availableSize.Width, rows * (HeightOfCard + Gap));
    }

    protected override Size ArrangeOverride(Size finalSize)
    {
        int columns = Columns(finalSize.Width);
        double step = (finalSize.Width + Gap) / columns;
        for (int i = 0; i < InternalChildren.Count; i++)
            InternalChildren[i].Arrange(new Rect(i % columns * step, i / columns * (HeightOfCard + Gap),
                step - Gap, HeightOfCard));
        return finalSize;
    }
}
