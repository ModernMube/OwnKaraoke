using Avalonia.Controls;
using Avalonia.Media;
using System.Collections.Generic;
using System.Globalization;

namespace OwnKaraoke
{
    public partial class OwnKaraokeDisplay : Control
    {
        #region Chord row

        /// <summary>
        /// Gap kept between two chord labels that would otherwise sit on top of each other.
        /// </summary>
        private const double CHORD_GAP_PX = 6.0;

        private readonly List<TimedChordElement> _chordsInternal = new();

        /// <summary>
        /// Chord labels are the same in every line, so one cache serves them all.
        /// </summary>
        private readonly Dictionary<string, FormattedText> _chordTextCache = new();

        /// <summary>
        /// Height of the chord row, identical for every line so the lyrics keep an even
        /// rhythm. Zero while there is nothing to show.
        /// </summary>
        private double _chordRowHeight;

        private static readonly System.Comparison<TimedChordElement> _chordByTime =
            (a, b) => a.StartTimeMs.CompareTo(b.StartTimeMs);

        private void _chordSourceChanged()
        {
            _chordsInternal.Clear();
            if (ChordSource != null) _chordsInternal.AddRange(ChordSource);

            _chordsInternal.Sort(_chordByTime);
            _rebuildLines();
        }

        /// <summary>
        /// Called once per layout. The row is only as tall as the font asks for, and stays
        /// put without chords too when <see cref="KeepChordRowSpacing"/> says so.
        /// </summary>
        private void _updateChordRowHeight()
        {
            _chordRowHeight = _chordsInternal.Count > 0 || KeepChordRowSpacing ? FontSize * ChordFontScale * 1.25 : 0.0;
            if (_rebuildNeeded) _chordTextCache.Clear();
        }

        /// <summary>
        /// Hangs every chord of this line's time span over the syllable being sung when it
        /// starts, at the beginning, the middle or the end of that syllable depending on how
        /// far into it the chord falls. Labels that would collide are pushed right instead of
        /// drawn on top of each other.
        /// </summary>
        private void _assignChords(KaraokeLine line)
        {
            if (_chordsInternal.Count == 0) return;

            var _lineStart = _startOf(line.First);
            var _lineEnd = _lineEndTime(line);
            var _minX = 0.0;
            var _first = _findFirstChordFrom(_lineStart);

            // A chord held over from the previous line has to be readable here too
            if (_first > 0)
            {
                var _carried = _chordText(_chordsInternal[_first - 1].Chord);
                line.Chords.Add(new ChordLabel(0.0, _carried));
                _minX = _carried.Width + CHORD_GAP_PX;
            }

            for (var i = _first; i < _chordsInternal.Count && _chordsInternal[i].StartTimeMs < _lineEnd; i++)
            {
                var _text = _chordText(_chordsInternal[i].Chord);
                var _x = _chordX(line, _chordsInternal[i].StartTimeMs);

                // An end-of-syllable anchor on the last word would hang the label off the line
                _x = System.Math.Max(_minX, System.Math.Min(_x, line.Width - _text.Width));

                line.Chords.Add(new ChordLabel(_x, _text));
                _minX = _x + _text.Width + CHORD_GAP_PX;
            }
        }

        /// <summary>
        /// Where the line stops: the next element's time, which for a full line is the line
        /// break marker holding the following line's start.
        /// </summary>
        private double _lineEndTime(KaraokeLine line)
        {
            var _next = line.First + line.Count;
            return _next < _itemsSourceInternal.Count ? _startOf(_next) : double.MaxValue;
        }

        /// <summary>
        /// Index of the first chord at or after the given time.
        /// </summary>
        private int _findFirstChordFrom(double timeMs)
        {
            int lo = 0, hi = _chordsInternal.Count - 1, found = _chordsInternal.Count;

            while (lo <= hi)
            {
                var mid = (lo + hi) >> 1;
                if (_chordsInternal[mid].StartTimeMs >= timeMs)
                {
                    found = mid;
                    hi = mid - 1;
                }
                else
                {
                    lo = mid + 1;
                }
            }

            return found;
        }

        /// <summary>
        /// Where the chord goes above the syllable already started at that moment. The syllable
        /// lasts until the next element starts; the chord is drawn at whichever of its three
        /// anchors (beginning, middle or end) its time is closest to.
        /// </summary>
        private double _chordX(KaraokeLine line, double timeMs)
        {
            var i = line.Count - 1;
            while (i > 0 && _startOf(line.First + i) > timeMs) i--;

            var _next = line.First + i + 1;
            var _start = _startOf(line.First + i);
            var _third = _next < _itemsSourceInternal.Count ? (_startOf(_next) - _start) / 3.0 : 0.0;
            var _elapsed = timeMs - _start;

            if (_third <= 0.0 || _elapsed < _third * 0.5) return line.X[i];
            if (_elapsed < _third * 1.5) return (line.X[i] + line.X[i + 1]) * 0.5;

            return line.X[i + 1];
        }

        private FormattedText _chordText(string chord)
        {
            if (_chordTextCache.TryGetValue(chord, out var _text)) return _text;

            _text = new FormattedText(chord, CultureInfo.CurrentUICulture, FlowDirection.LeftToRight,
                new Typeface(FontFamily, FontStyle, FontWeight), FontSize * ChordFontScale, ChordBrush ?? Brushes.Orange);

            _chordTextCache[chord] = _text;
            return _text;
        }

        #endregion
    }
}
