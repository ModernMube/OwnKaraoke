using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Rendering;
using Avalonia.Threading;
using System;
using System.Collections.Generic;
using System.Linq;

namespace OwnKaraoke
{
    /// <summary>
    /// Karaoke text display: timed syllable highlighting with smooth line scrolling.
    /// Everything on screen is worked out from the current song time, so a jump never
    /// has anything to catch up with.
    /// </summary>
    public partial class OwnKaraokeDisplay : Control, ICustomHitTest
    {
        /// <summary>
        /// Text of the element that forces a new line.
        /// </summary>
        internal const string LINE_BREAK = "._.";

        #region Private Fields

        private readonly List<TimedTextElement> _itemsSourceInternal = new List<TimedTextElement>();

        /// <summary>
        /// Lines on screen, top to bottom. The ones scrolling out sit at the front.
        /// </summary>
        private readonly List<KaraokeLine> _displayLines = new List<KaraokeLine>();

        /// <summary>
        /// Gets a value indicating whether this control is attached to the visual tree.
        /// </summary>
        protected bool IsAttachedToVisualTree { get; private set; }

        #endregion

        /// <summary>
        /// Initializes a new instance of the <see cref="OwnKaraokeDisplay"/> class.
        /// </summary>
        public OwnKaraokeDisplay()
        {
            _frameHandler = _onFrame;
            _wakeTimer = new DispatcherTimer(DispatcherPriority.Render) { Interval = TimeSpan.FromMilliseconds(WATCHDOG_MS) };
            _wakeTimer.Tick += _onWake;
        }

        #region Property changes

        /// <summary>
        /// Sorts out how much work a property change really needs: new text, new lines or
        /// just a repaint.
        /// </summary>
        protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
        {
            base.OnPropertyChanged(change);
            var p = change.Property;

            if (p == ItemsSourceProperty)
            {
                _itemsSourceChanged();
            }
            else if (p == FontSizeProperty || p == FontFamilyProperty || p == FontWeightProperty || p == FontStyleProperty)
            {
                _textSizes.Clear();
                _sizesDirty = true;
                _rebuildLines();
            }
            else if (p == ChordSourceProperty)
            {
                _chordSourceChanged();
            }
            else if (p == ChordBrushProperty || p == ChordFontScaleProperty || p == KeepChordRowSpacingProperty || p == VisibleLinesCountProperty)
            {
                _rebuildLines();
            }
            else if (p == ForegroundProperty || p == HighlightBrushProperty || p == AlreadySungBrushProperty)
            {
                foreach (var _line in _displayLines) _line.InvalidateVisual();
            }
            else if (p == TextAlignmentProperty)
            {
                _placeLines();
            }
            else if (p == TempoProperty)
            {
                _tempoChanged();
            }
            else if (p == LyricOffsetProperty)
            {
                _requestFrame();
            }
            else if (p == UseExternalPositionProperty)
            {
                _setClock(_songTime());
                _external = UseExternalPosition;
                _forgetReports(_contentMs);
                _requestFrame();
            }
        }

        private void _itemsSourceChanged()
        {
            _textSizes.Clear();
            _loadItems();
            _setClock(0);
            _forgetReports(0);
            if (_itemsSourceInternal.Count == 0) Status = KaraokeStatus.Idle;
        }

        /// <summary>
        /// Takes a copy of the source. The same lyrics again cost nothing, so restarting a
        /// song doesn't measure it twice.
        /// </summary>
        private void _loadItems()
        {
            var _source = ItemsSource ?? Enumerable.Empty<TimedTextElement>();
            if (_itemsSourceInternal.SequenceEqual(_source)) return;

            _itemsSourceInternal.Clear();
            _itemsSourceInternal.AddRange(_source);

            _calculateDuration();
            _sizesDirty = true;
            _dropLines();
            _rebuildLines();
        }

        #endregion

        #region Visual Tree Lifecycle

        /// <summary>
        /// Picks the song up where the clock stands now, not from the beginning.
        /// </summary>
        protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
        {
            base.OnAttachedToVisualTree(e);
            IsAttachedToVisualTree = true;

            _loadItems();
            _rebuildLines();
            if (Status == KaraokeStatus.Playing) _wakeTimer.Start();
        }

        /// <summary>
        /// Stops drawing and lets go of the text.
        /// </summary>
        protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
        {
            base.OnDetachedFromVisualTree(e);
            IsAttachedToVisualTree = false;

            _wakeTimer.Stop();
            _dropLines();
        }

        #endregion
    }
}
