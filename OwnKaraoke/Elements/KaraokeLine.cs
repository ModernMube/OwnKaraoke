using Avalonia;
using Avalonia.Media;
using Avalonia.Media.TextFormatting;
using System.Collections.Generic;

namespace OwnKaraoke
{
    /// <summary>
    /// One chord label sitting above a line: where it goes inside the line, and the text
    /// itself, measured once when the line is built.
    /// </summary>
    internal readonly struct ChordLabel
    {
        public readonly double X;
        public readonly FormattedText Text;

        public ChordLabel(double x, FormattedText text)
        {
            X = x;
            Text = text;
        }
    }

    /// <summary>
    /// Which elements make up a line, and its size. An empty line has Last before First.
    /// </summary>
    internal readonly record struct LineSpan(int First, int Last, double Width, double Height);

    /// <summary>
    /// A line on screen. It is a visual of its own, so while the highlight runs only this one
    /// has to be painted again.
    /// </summary>
    internal sealed class KaraokeLine : Visual
    {
        private readonly OwnKaraokeDisplay _owner;

        public int Index { get; }
        public int First { get; }

        /// <summary>
        /// Number of syllables, zero for an empty line.
        /// </summary>
        public int Count { get; }

        /// <summary>
        /// Left edge of every syllable, plus the end of the text as the last one.
        /// </summary>
        public double[] X { get; }

        public double Width => X[Count];

        public TextLayout? Text { get; set; }

        /// <summary>
        /// Chords hanging over this line, left to right.
        /// </summary>
        public List<ChordLabel> Chords { get; } = new List<ChordLabel>();

        // what was painted last
        public int Sung { get; set; }
        public double Edge { get; set; }
        public double Time { get; set; }
        public bool Fading { get; set; }

        public KaraokeLine(OwnKaraokeDisplay owner, int index, LineSpan span)
        {
            _owner = owner;
            Index = index;
            First = span.First;
            Count = span.Last - span.First + 1;
            X = new double[Count + 1];
        }

        public void Place(double x, double y, double height) => Bounds = new Rect(x, y, Width, height);

        public override void Render(DrawingContext context)
        {
            if (Text != null) _owner.RenderLine(context, this);
        }
    }
}
