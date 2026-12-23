using Avalonia.Controls;
using System;
using System.Diagnostics;

namespace OwnKaraoke
{
    public partial class OwnKaraokeDisplay : Control
    {
        #region Clock

        /// <summary>
        /// How far the external player may be from us before it counts as a seek.
        /// </summary>
        private const double JUMP_MS = 350.0;

        /// <summary>
        /// Song time (original ms, no tempo) at the moment of <see cref="_clockTicks"/>.
        /// </summary>
        private double _contentMs;
        private long _clockTicks;

        private double _tempo = 1.0;
        private bool _external;

        // last position the external player told us, and how often it tends to do so
        private double _reportMs;
        private long _reportTicks;
        private double _reportGapMs;
        private bool _holding;

        private static double _msBetween(long from, long to) => (to - from) * 1000.0 / Stopwatch.Frequency;

        /// <summary>
        /// Where the song is right now. On the internal clock it is exact at any moment, not
        /// only when a frame was drawn.
        /// </summary>
        private double _songTime()
        {
            if (Status != KaraokeStatus.Playing || _external) return _contentMs;

            return Math.Min(_contentMs + _msBetween(_clockTicks, Stopwatch.GetTimestamp()) * _tempo, OriginalDuration);
        }

        private void _setClock(double songMs)
        {
            _contentMs = songMs;
            _clockTicks = Stopwatch.GetTimestamp();
        }

        private void _forgetReports(double positionMs)
        {
            _reportMs = positionMs;
            _reportTicks = Stopwatch.GetTimestamp();
            _reportGapMs = 0;
        }

        private void _tempoChanged()
        {
            _setClock(_songTime());
            _tempo = Math.Max(0.1, 1.0 + Tempo);
            Duration = OriginalDuration / _tempo;
            _requestFrame();
        }

        /// <summary>
        /// Runs on between two position reports, otherwise the highlight would move in steps.
        /// Small errors are smoothed out without ever stepping back. When the reports dry up
        /// we settle on the last one.
        /// </summary>
        private void _followPlayer(long now)
        {
            var _elapsed = _msBetween(_clockTicks, now);
            var _age = _msBetween(_reportTicks, now);
            _clockTicks = now;

            _holding = _reportGapMs == 0 || _age > Math.Clamp(_reportGapMs * 4, 200, 1000);
            if (_holding)
            {
                _contentMs = _reportMs;
                return;
            }

            var _target = Math.Min(_reportMs + _age * _tempo, OriginalDuration);
            var _expected = _contentMs + _elapsed * _tempo;
            var _error = _target - _expected;

            if (Math.Abs(_error) > JUMP_MS) _contentMs = _target;
            else _contentMs = Math.Max(_contentMs, _expected + _error * Math.Min(1.0, _elapsed / 100.0));
        }

        private bool _checkFinished()
        {
            if (Status != KaraokeStatus.Playing || OriginalDuration <= 0) return false;
            if ((_external ? _reportMs : _songTime()) < OriginalDuration) return false;

            _setClock(OriginalDuration);
            Status = KaraokeStatus.Finished;
            return true;
        }

        #endregion

        #region Frame loop

        /// <summary>
        /// Time between two drawn frames, about 60 fps on a 120 Hz screen too. Nearly all of
        /// the load is the frame itself, 33.0 here halves it at the price of a rougher highlight.
        /// </summary>
        private const double FRAME_MS = 16.0;

        private const double WATCHDOG_MS = 500.0;

        /// <summary>
        /// Wakes the loop just before the next syllable. While frames are running it only
        /// makes sure that the end of the song is noticed in a minimized window too.
        /// </summary>
        private readonly Avalonia.Threading.DispatcherTimer _wakeTimer;
        private readonly Action<TimeSpan> _frameHandler;

        private bool _framePending;
        private long _lastFrameTicks;

        /// <summary>
        /// Next frame starts from scratch: lines on screen are thrown away, nothing scrolls.
        /// </summary>
        private bool _cut;

        private void _requestFrame()
        {
            if (_framePending || !IsAttachedToVisualTree) return;

            var _topLevel = TopLevel.GetTopLevel(this);
            if (_topLevel == null) return;

            _framePending = true;
            _topLevel.RequestAnimationFrame(_frameHandler);
        }

        private void _wakeIn(double ms)
        {
            _wakeTimer.Interval = TimeSpan.FromMilliseconds(Math.Clamp(ms, 1, WATCHDOG_MS));
            _wakeTimer.Start();
        }

        private void _onWake(object? sender, EventArgs e)
        {
            _wakeTimer.Interval = TimeSpan.FromMilliseconds(WATCHDOG_MS);
            _checkFinished();
            if (Status != KaraokeStatus.Playing) _wakeTimer.Stop();

            _requestFrame();
        }

        private void _onFrame(TimeSpan time)
        {
            _framePending = false;
            if (!IsAttachedToVisualTree || _rebuildNeeded) return;

            var _now = Stopwatch.GetTimestamp();
            var _elapsed = _msBetween(_lastFrameTicks, _now);
            if (_elapsed < FRAME_MS - 5.5 && !_cut)
            {
                _wakeIn(FRAME_MS - _elapsed);
                return;
            }
            _lastFrameTicks = _now;

            if (_external && Status == KaraokeStatus.Playing) _followPlayer(_now);
            _checkFinished();

            if (!IsEffectivelyVisible)
            {
                _dropLines();
                if (Status == KaraokeStatus.Playing) _wakeIn(100);
                return;
            }

            // a late frame must not make the scroll leap
            if (_updateDisplay(Math.Min(_elapsed, 34.0))) _requestFrame();
            else if (Status == KaraokeStatus.Playing) _sleep();
        }

        /// <summary>
        /// Nothing moves until the next element starts, so no frames are needed till then.
        /// </summary>
        private void _sleep()
        {
            if (_external && _holding) return;

            var _time = _displayTime();
            var _next = _findSyllable(_time);
            if (_startOf(_next) <= _time) _next++;

            var _wait = _next < _itemsSourceInternal.Count
                ? (_startOf(_next) - _time) / _tempo
                : (OriginalDuration - _songTime()) / _tempo;

            if (_wait > 20) _wakeIn(_wait - 20);
            else _requestFrame();
        }

        #endregion
    }
}
