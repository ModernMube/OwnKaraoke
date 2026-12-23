using Avalonia.Controls;
using System;
using System.Diagnostics;

namespace OwnKaraoke
{
    public partial class OwnKaraokeDisplay : Control
    {
        /// <summary>
        /// A highlight never takes longer than this; after that it waits at the end of the word.
        /// </summary>
        private const double MAX_SWEEP_MS = 2000.0;

        #region External Position Control

        /// <summary>
        /// Feeds in the position of an external player (original ms, no tempo). Only does
        /// something while <see cref="UseExternalPosition"/> is on. Call it from the UI thread,
        /// as often as the player reports; the gaps are filled in here.
        /// </summary>
        public void UpdatePosition(double positionMs)
        {
            if (!UseExternalPosition || _itemsSourceInternal.Count == 0) return;

            positionMs = Math.Max(0, positionMs);
            if (positionMs == _reportMs) return;

            var _now = Stopwatch.GetTimestamp();
            var _gap = _msBetween(_reportTicks, _now);
            var _jumped = Math.Abs(positionMs - (_reportMs + _gap * _tempo)) > JUMP_MS;
            var _wentBack = positionMs < _reportMs - JUMP_MS;

            if (_gap > 1000) _reportGapMs = 0;
            else if (!_jumped) _reportGapMs = Math.Max(1.0, _gap);

            _reportMs = positionMs;
            _reportTicks = _now;

            if (Status == KaraokeStatus.Idle) return;

            if (Status == KaraokeStatus.Finished && _wentBack && positionMs > 0)
            {
                _setClock(positionMs);
                _play();
            }

            if (Status == KaraokeStatus.Paused) _setClock(positionMs);
            if (_jumped || _holding || Status != KaraokeStatus.Playing) _requestFrame();
        }

        #endregion

        #region Public Control Methods

        /// <summary>
        /// Starts the karaoke from the beginning.
        /// </summary>
        public void Start()
        {
            _loadItems();
            _rewind();

            if (_itemsSourceInternal.Count > 0) _play();
            else Status = KaraokeStatus.Idle;
        }

        /// <summary>
        /// Stops and resets to the beginning.
        /// </summary>
        public void Stop()
        {
            Status = KaraokeStatus.Idle;
            _rewind();
        }

        /// <summary>
        /// Pauses at the current position. A scroll already under way still finishes.
        /// </summary>
        public void Pause()
        {
            if (Status != KaraokeStatus.Playing) return;

            _setClock(_songTime());
            Status = KaraokeStatus.Paused;
            _requestFrame();
        }

        /// <summary>
        /// Resumes from paused state.
        /// </summary>
        public void Resume()
        {
            if (Status == KaraokeStatus.Paused && _itemsSourceInternal.Count > 0) _play();
        }

        /// <summary>
        /// Jumps to a position (original ms, no tempo). Only the clock moves here, the lines
        /// are rebuilt once in the next frame no matter how many seeks arrive until then.
        /// </summary>
        public void Seek(double positionMs)
        {
            if (_itemsSourceInternal.Count == 0) return;

            positionMs = Math.Clamp(positionMs, 0, OriginalDuration);
            _setClock(positionMs);
            _forgetReports(positionMs);
            _cut = true;

            if (Status != KaraokeStatus.Playing) Status = KaraokeStatus.Paused;
            _requestFrame();
        }

        private void _play()
        {
            _setClock(_contentMs);
            Status = KaraokeStatus.Playing;

            if (IsAttachedToVisualTree) _wakeTimer.Start();
            _requestFrame();
        }

        private void _rewind()
        {
            _setClock(0);
            _forgetReports(0);
            _cut = true;
            _requestFrame();
        }

        #endregion

        #region Timing

        private double _startOf(int syllable) => _itemsSourceInternal[syllable].StartTimeMs;

        /// <summary>
        /// Song time the display has to show, lyric offset included. The offset is real time,
        /// hence the tempo.
        /// </summary>
        private double _displayTime() => _songTime() + LyricOffset * _tempo;

        /// <summary>
        /// Last element that has already started, or the first one before the song begins.
        /// </summary>
        private int _findSyllable(double songMs)
        {
            int _lo = 0, _hi = _itemsSourceInternal.Count - 1;
            while (_lo < _hi)
            {
                int _mid = (_lo + _hi + 1) >> 1;
                if (_startOf(_mid) <= songMs) _lo = _mid;
                else _hi = _mid - 1;
            }
            return _lo;
        }

        /// <summary>
        /// The highlight runs right up to the next element, so it flows from one syllable
        /// into the next without stopping.
        /// </summary>
        private double _sweepMs(int syllable)
        {
            if (syllable >= _itemsSourceInternal.Count - 1) return 1000.0;

            return Math.Min(_startOf(syllable + 1) - _startOf(syllable), MAX_SWEEP_MS);
        }

        /// <summary>
        /// Last start time plus a guess for the last syllable, 1-3 seconds.
        /// </summary>
        private void _calculateDuration()
        {
            var _count = _itemsSourceInternal.Count;
            var _last = _count < 2 ? 2000.0 : Math.Clamp(_startOf(_count - 1) - _startOf(_count - 2), 1000.0, 3000.0);

            OriginalDuration = _count == 0 ? 0 : _startOf(_count - 1) + _last;
            Duration = OriginalDuration / _tempo;
        }

        #endregion
    }
}
