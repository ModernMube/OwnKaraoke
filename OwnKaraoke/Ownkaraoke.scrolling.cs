using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using System;

namespace OwnKaraoke
{
    public partial class OwnKaraokeDisplay : Control
    {
        #region Scrolling

        /// <summary>
        /// Stiffness of the scroll spring, higher is quicker. A line takes about 0.6 s.
        /// </summary>
        private const double SCROLL_SPEED = 0.012;

        private const double FADE_IN_MS = 500.0;

        private int _topLine;

        /// <summary>
        /// Distance the lines still have to travel up, shared by all of them. A new line
        /// coming in mid-scroll just adds to it, they can't run into each other.
        /// </summary>
        private double _scroll;
        private double _scrollVelocity;

        /// <summary>
        /// Brings the screen to the current song time.
        /// </summary>
        /// <returns>True while something is still moving.</returns>
        private bool _updateDisplay(double elapsedMs)
        {
            if (_rebuildNeeded || _lines.Count == 0)
            {
                _cut = false;
                return false;
            }

            var _time = _displayTime();
            var _current = _findSyllable(_time);
            var _top = _lineOf[_current];
            var _moving = false;

            var _fresh = _displayLines.Count == 0 || _top < _topLine || _top - _topLine >= VisibleLinesCount
                || (_cut && (_top != _topLine || _scroll > 0));
            _cut = false;

            if (_fresh)
            {
                _showFrom(_top);
                _placeLines();
            }
            else if (_top > _topLine || _scroll > 0 || _displayLines[^1].Opacity < 1.0)
            {
                _animateLines(elapsedMs);
                if (_top > _topLine) _scrollTo(_top);
                _placeLines();
                _moving = true;
            }

            var _live = Status == KaraokeStatus.Playing && !(_external && _holding);
            foreach (var _line in _displayLines)
                if (_updateLine(_line, _time, _current) && _live) _moving = true;

            return _moving;
        }

        /// <summary>
        /// Clean start at a line, whatever was on screen is gone.
        /// </summary>
        private void _showFrom(int top)
        {
            _dropLines();
            _topLine = top;

            for (var i = top; i < _lines.Count && i < top + VisibleLinesCount; i++) _addLine(i, 1.0);
        }

        /// <summary>
        /// Moves on from what is there now: the new lines come in below, the old ones leave.
        /// </summary>
        private void _scrollTo(int top)
        {
            for (var i = _topLine; i < top; i++) _scroll += _lines[i].Height;
            for (var i = _topLine + VisibleLinesCount; i < _lines.Count && i < top + VisibleLinesCount; i++) _addLine(i, 0.0);

            _topLine = top;
        }

        private void _animateLines(double elapsedMs)
        {
            var _pull = _scrollVelocity + SCROLL_SPEED * _scroll;
            var _decay = Math.Exp(-SCROLL_SPEED * elapsedMs);

            _scroll = (_scroll + _pull * elapsedMs) * _decay;
            _scrollVelocity = (_scrollVelocity - SCROLL_SPEED * _pull * elapsedMs) * _decay;

            if (_scroll < 0.3)
            {
                _scroll = 0;
                _scrollVelocity = 0;
            }

            foreach (var _line in _displayLines)
                if (_line.Index >= _topLine) _line.Opacity = Math.Min(1.0, _line.Opacity + elapsedMs / FADE_IN_MS);
        }

        /// <summary>
        /// Puts every line where it belongs. The ones above the top line fade away as they
        /// leave.
        /// </summary>
        private void _placeLines()
        {
            var _y = _scroll;
            foreach (var _line in _displayLines)
                if (_line.Index < _topLine) _y -= _line.Bounds.Height;

            for (var i = 0; i < _displayLines.Count; i++)
            {
                var _line = _displayLines[i];
                var _height = _lines[_line.Index].Height;
                _line.Place(_lineX(_line.Width), _y, _height);

                if (_line.Index < _topLine)
                {
                    _line.Opacity = Math.Clamp(1.0 + _y / (_height * 0.6), 0.0, 1.0);
                    if (_line.Opacity == 0) _removeLine(i--);
                }
                _y += _height;
            }
        }

        private double _lineX(double lineWidth)
        {
            var _free = Math.Max(0, _wrapWidth - lineWidth);

            if (TextAlignment == TextAlignment.Center) return _free / 2;
            return TextAlignment == TextAlignment.Right ? _free : 0;
        }

        private void _addLine(int index, double opacity)
        {
            var _line = _createLine(index);
            _line.Opacity = opacity;
            _line.Place(0, 0, _lines[index].Height);

            _displayLines.Add(_line);
            VisualChildren.Add(_line);
        }

        private void _removeLine(int i)
        {
            var _line = _displayLines[i];
            _displayLines.RemoveAt(i);
            VisualChildren.Remove(_line);
            _line.Text?.Dispose();
        }

        private void _dropLines()
        {
            while (_displayLines.Count > 0) _removeLine(_displayLines.Count - 1);

            _scroll = 0;
            _scrollVelocity = 0;
        }

        bool Avalonia.Rendering.ICustomHitTest.HitTest(Point point)
        {
            foreach (var _line in _displayLines)
                if (_line.Count > 0 && _line.Bounds.Contains(point)) return true;

            return false;
        }

        #endregion
    }
}
