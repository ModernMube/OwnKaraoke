using Avalonia;
using Avalonia.Controls;
using System;
using System.Collections.Generic;
using System.Linq;

namespace OwnKaraoke
{
    public partial class OwnKaraokeDisplay : Control
    {
        #region Line Breaking

        /// <summary>
        /// Line breaks of the whole song. Playing and seeking both read this, so a line always
        /// starts at the same word.
        /// </summary>
        private List<LineSpan> _lines = new List<LineSpan>();
        private List<LineSpan> _linesSpare = new List<LineSpan>();

        /// <summary>
        /// Line to show on top for every element.
        /// </summary>
        private int[] _lineOf = Array.Empty<int>();

        private double _wrapWidth = -1;
        private bool _rebuildNeeded = true;

        /// <summary>
        /// Lines have to be made again in the next layout pass.
        /// </summary>
        private void _rebuildLines()
        {
            _rebuildNeeded = true;
            InvalidateMeasure();
        }

        /// <summary>
        /// Breaks the song into lines for the given width. Only adds up numbers measured
        /// before, resizing the window never touches the text. Leave <paramref name="target"/>
        /// null when only the size matters.
        /// </summary>
        private Size _wrap(double width, List<LineSpan>? target)
        {
            _measureSyllables();

            var _widest = 0.0;
            var _tallest = 0.0;
            var _count = 0;

            for (var i = 0; i < _itemsSourceInternal.Count; _count++)
            {
                var _line = _nextLine(ref i, width);
                target?.Add(_line);

                _widest = Math.Max(_widest, _line.Width);
                _tallest = Math.Max(_tallest, _line.Height);
            }

            return new Size(_widest, _tallest * Math.Min(_count, VisibleLinesCount));
        }

        /// <summary>
        /// Takes one line starting at <paramref name="i"/> and steps over it. Breaks between
        /// words; inside a word only when it doesn't fit in a line alone.
        /// </summary>
        private LineSpan _nextLine(ref int i, double available)
        {
            var _first = i;
            var _x = 0.0;
            var _width = 0.0;
            var _height = 0.0;
            var _wordAt = -1;
            var _beforeWord = default(LineSpan);

            for (; i < _itemsSourceInternal.Count; i++)
            {
                var _size = _sizes[i];

                if (_size.IsBreak)
                {
                    i++;
                    return _span(_first, i - 2, _width, _height);
                }

                if (i > _first && _size.StartsWord)
                {
                    _wordAt = i;
                    _beforeWord = _span(_first, i - 1, _width, _height);
                }

                if (i > _first && _x + _size.Ink > available + 0.01)
                {
                    if (_wordAt < 0) return _span(_first, i - 1, _width, _height);

                    i = _wordAt;
                    return _beforeWord;
                }

                if (_size.Ink > 0) _width = _x + _size.Ink;
                _x += _size.Advance;
                _height = Math.Max(_height, _size.Height);
            }

            return _span(_first, i - 1, _width, _height);
        }

        private LineSpan _span(int first, int last, double width, double height) =>
            new LineSpan(first, last, width, (height > 0 ? height : FontSize * 1.2) + _chordRowHeight);

        /// <summary>
        /// New line breaks for a new width. When they come out the same the lines on screen
        /// are kept and only moved.
        /// </summary>
        private void _layoutLines(double width)
        {
            _wrapWidth = width;
            _linesSpare.Clear();
            _wrap(width, _linesSpare);

            if (!_rebuildNeeded && _lines.SequenceEqual(_linesSpare)) return;

            (_lines, _linesSpare) = (_linesSpare, _lines);
            _rebuildNeeded = false;
            _dropLines();

            _lineOf = new int[_itemsSourceInternal.Count];
            for (var _line = 0; _line < _lines.Count; _line++)
            {
                for (var i = _lines[_line].First; i <= _lines[_line].Last; i++) _lineOf[i] = _line;

                // the break marker already belongs to the line after it
                var _marker = _lines[_line].Last + 1;
                if (_marker < _lineOf.Length) _lineOf[_marker] = Math.Min(_line + 1, _lines.Count - 1);
            }
        }

        #endregion
    }
}
