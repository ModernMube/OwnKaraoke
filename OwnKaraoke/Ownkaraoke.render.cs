using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Media.Immutable;
using Avalonia.Media.TextFormatting;
using System;

namespace OwnKaraoke
{
    public partial class OwnKaraokeDisplay : Control
    {
        #region Rendering

        /// <summary>
        /// Length of the HighlightBrush → AlreadySungBrush transition, in real time.
        /// </summary>
        private const double BRUSH_TRANSITION_MS = 400.0;

        /// <summary>
        /// Moves the highlight of a line to the given song time. Repaints it only if that
        /// makes a visible difference.
        /// </summary>
        /// <returns>True if it will look different in the next frame.</returns>
        private bool _updateLine(KaraokeLine line, double time, int current)
        {
            if (line.Count == 0) return false;

            var _sung = Math.Clamp(current - line.First, 0, line.Count);
            var _edge = line.X[_sung];
            var _sweeping = false;

            if (current >= line.First && _sung < line.Count && time >= _startOf(current))
            {
                var _length = _sweepMs(current);
                var _ratio = _length > 0 ? Math.Min(1.0, (time - _startOf(current)) / _length) : 1.0;

                _edge += (line.X[_sung + 1] - _edge) * _ratio;
                _sweeping = _ratio < 1.0;
            }

            var _fading = _sung > 0 && !_sameBrush(HighlightBrush, AlreadySungBrush) && _fadeOf(line, _sung - 1, time) < 1.0;
            var _step = Math.Abs(_edge - line.Edge);

            if (_sung != line.Sung || _fading || line.Fading || (_sweeping ? _step >= 0.25 : _step > 0))
            {
                line.Sung = _sung;
                line.Edge = _edge;
                line.Time = time;
                line.Fading = _fading;
                line.InvalidateVisual();
            }

            return _sweeping || _fading;
        }

        /// <summary>
        /// How far a finished syllable is on its way to the sung colour, 0-1. Starts when the
        /// next element does.
        /// </summary>
        private double _fadeOf(KaraokeLine line, int syllable, double time) =>
            Math.Clamp((time - _startOf(line.First + syllable + 1)) / _tempo / BRUSH_TRANSITION_MS, 0.0, 1.0);

        /// <summary>
        /// Chords, then the text in up to three colours. Each part is clipped to its own
        /// stretch, so the unsung colour never shines through around the highlighted letters.
        /// </summary>
        internal void RenderLine(DrawingContext context, KaraokeLine line)
        {
            foreach (var _chord in line.Chords) context.DrawText(_chord.Text, new Point(_chord.X, 0));

            var _normal = Foreground ?? Brushes.White;
            var _highlight = HighlightBrush ?? _normal;
            var _done = AlreadySungBrush ?? _normal;

            _drawPart(context, line, line.Edge, line.Width, _normal);

            if (_sameBrush(_highlight, _done))
            {
                _drawPart(context, line, 0, line.Edge, _highlight);
                return;
            }

            var _first = line.Sung;
            while (_first > 0 && _fadeOf(line, _first - 1, line.Time) < 1.0) _first--;

            _drawPart(context, line, 0, line.X[_first], _done);
            for (var i = _first; i < line.Sung; i++) _drawFading(context, line, i, _highlight, _done);
            _drawPart(context, line, line.X[line.Sung], line.Edge, _highlight);
        }

        private void _drawFading(DrawingContext context, KaraokeLine line, int syllable, IBrush from, IBrush to)
        {
            var _t = _fadeOf(line, syllable, line.Time);

            if (from is ISolidColorBrush _a && to is ISolidColorBrush _b)
            {
                _drawPart(context, line, line.X[syllable], line.X[syllable + 1], _mix(_a, _b, _t));
                return;
            }

            _drawPart(context, line, line.X[syllable], line.X[syllable + 1], to);
            using (context.PushOpacity(1.0 - _t))
                _drawPart(context, line, line.X[syllable], line.X[syllable + 1], from);
        }

        /// <summary>
        /// The text between two x positions. Open towards the ends of the line, slanted
        /// letters may lean out there.
        /// </summary>
        private void _drawPart(DrawingContext context, KaraokeLine line, double from, double to, IBrush brush)
        {
            if (to <= from) return;

            var _pad = FontSize;
            var _left = from <= 0 ? -_pad : from;
            var _right = to >= line.Width ? line.Width + _pad : to;

            if (from <= 0 && to >= line.Width)
            {
                _drawText(context, line, brush);
                return;
            }

            using (context.PushClip(new Rect(_left, -_pad, _right - _left, line.Bounds.Height + 2 * _pad)))
                _drawText(context, line, brush);
        }

        /// <summary>
        /// Draws the shaped glyphs straight away, this way one layout serves every colour.
        /// </summary>
        private void _drawText(DrawingContext context, KaraokeLine line, IBrush brush)
        {
            var _textLine = line.Text!.TextLines[0];
            var _x = _textLine.Start;

            foreach (var _run in _textLine.TextRuns)
            {
                if (_run is not ShapedTextRun _shaped) continue;

                using (context.PushTransform(Matrix.CreateTranslation(_x, _chordRowHeight + _textLine.Baseline - _shaped.Baseline)))
                    context.DrawGlyphRun(brush, _shaped.GlyphRun);

                _x += _shaped.Size.Width;
            }
        }

        private static bool _sameBrush(IBrush? a, IBrush? b) =>
            ReferenceEquals(a, b) || (a is ISolidColorBrush _a && b is ISolidColorBrush _b && _a.Color == _b.Color && _a.Opacity == _b.Opacity);

        private static ImmutableSolidColorBrush _mix(ISolidColorBrush from, ISolidColorBrush to, double t)
        {
            byte _lerp(byte a, byte b) => (byte)Math.Round(a + (b - a) * t);

            Color _f = from.Color, _t = to.Color;
            return new ImmutableSolidColorBrush(
                Color.FromArgb(_lerp(_f.A, _t.A), _lerp(_f.R, _t.R), _lerp(_f.G, _t.G), _lerp(_f.B, _t.B)),
                from.Opacity + (to.Opacity - from.Opacity) * t);
        }

        #endregion
    }
}
