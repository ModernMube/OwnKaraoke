using Avalonia;
using Avalonia.Controls;
using System;

namespace OwnKaraoke
{
    public partial class OwnKaraokeDisplay : Control
    {
        #region Layout

        /// <summary>
        /// Room for the visible lines. Stays the same through the whole song, scrolling never
        /// causes a layout pass.
        /// </summary>
        protected override Size MeasureOverride(Size availableSize)
        {
            _updateChordRowHeight();
            var _size = _wrap(availableSize.Width, null);

            return new Size(Math.Min(_size.Width, availableSize.Width), _size.Height);
        }

        /// <summary>
        /// The final width is known here, so this is where the lines get made.
        /// </summary>
        protected override Size ArrangeOverride(Size finalSize)
        {
            if (_rebuildNeeded || _wrapWidth != finalSize.Width)
            {
                _layoutLines(finalSize.Width);
                _updateDisplay(0);
                _requestFrame();
            }

            return finalSize;
        }

        #endregion
    }
}
