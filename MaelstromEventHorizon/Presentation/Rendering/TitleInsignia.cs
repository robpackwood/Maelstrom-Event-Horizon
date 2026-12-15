using System.Windows;
using System.Windows.Media;

namespace MaelstromEventHorizon.Presentation.Rendering;

internal static class TitleInsignia
{
    // Vector outlines keep the hull lettering crisp at any display scale.
    private const string M = "M0,42 V0 H12 L27,21 42,0 H54 V42 H43 V16 L28,36 H26 L11,16 V42 Z";

    private static readonly (double X, string Outline)[] Letters =
    [
        (0, M),
        (58, "M0,42 L21,0 H34 L55,42 H42 L27.5,12 13,42 Z M21,35 L25,27 H31 L35,35 Z"),
        (117, "M0,0 H44 L39,9 H0 Z M0,16 H37 V25 H11 V33 H44 L39,42 H0 Z"),
        (166, "M0,0 H11 V32 H42 L37,42 H0 Z"),
        (212, "M44,0 L39,9 H12 L10,11 V15 L12,17 H36 L44,24 V35 L36,42 H0 L5,33 H31 L33,31 V27 L31,25 H8 L0,18 V7 L8,0 Z"),
        (260, "M0,0 H48 L43,10 H28 V42 H17 V10 H0 Z"),
        (312, "M0,0 H37 L45,8 V20 L37,28 H34 L48,42 H33 L12,20 H31 L34,17 V12 L31,9 H0 Z M0,16 H10 V42 H0 Z"),
        (363, "M10,0 H39 L49,10 V32 L39,42 H10 L0,32 V10 Z M15,9 L11,13 V29 L15,33 H34 L38,29 V13 L34,9 Z"),
        (419, M)
    ];

    internal static void Draw(GameView view, DrawingContext dc)
    {
        LinearGradientBrush titanium = new()
        {
            EndPoint = new Point(0, 1),
            GradientStops =
            {
                new GradientStop(Colors.White, 0),
                new GradientStop(Color.FromRgb(220, 242, 255), .45),
                new GradientStop(Color.FromRgb(146, 188, 216), .49),
                new GradientStop(Color.FromRgb(226, 249, 255), 1)
            }
        };

        dc.PushTransform(new MatrixTransform(.94, 0, -.18, 1.03, 51, 43));
        foreach ((double x, string outline) in Letters)
        {
            Geometry glyph = Geometry.Parse(outline);
            dc.PushTransform(new TranslateTransform(x, 0));
            dc.DrawGeometry(null, view.Pen(Color.FromArgb(108, 3, 13, 24), 4), glyph);
            dc.DrawGeometry(titanium, view.Pen(Color.FromArgb(201, 210, 250, 255), .7), glyph);
            dc.Pop();
        }
        dc.Pop();

        Brush accent = view.Brush(Color.FromRgb(122, 230, 255));
        const string subtitle = "EVENT HORIZON";
        for (int i = 0; i < subtitle.Length; i++)
        {
            view.DrawCenteredText(dc, subtitle[i].ToString(), 149 + 20 * i, 115, 16, accent, FontWeights.Bold);
        }

        Pen flare = view.Pen(Color.FromArgb(135, 92, 222, 255), 1);
        dc.DrawLine(flare, new Point(43, 109), new Point(125, 109));
        dc.DrawLine(flare, new Point(413, 109), new Point(488, 109));
        dc.DrawGeometry(accent, null, view.Polygon((92, 108), (130, 108), (125, 111)));
        dc.DrawGeometry(accent, null, view.Polygon((408, 108), (446, 108), (413, 111)));
    }

    internal static void DrawTrophy(GameView view, DrawingContext dc, double x, double y)
    {
        dc.PushTransform(new TranslateTransform(x, y));
        Color gold = Color.FromRgb(255, 202, 108);
        Pen rim = view.Pen(gold, 1.6);
        dc.DrawGeometry(null, rim, Geometry.Parse(
            "M-6,-6 H-11 Q-11,1 -5,1 M6,-6 H11 Q11,1 5,1 M0,3 V8 M-5,9 H5"));
        dc.DrawGeometry(new LinearGradientBrush(Colors.Cornsilk, gold, 70), null,
            Geometry.Parse("M-7,-8 H7 Q7,4 0,4 Q-7,4 -7,-8 Z"));
        dc.Pop();
    }
}
