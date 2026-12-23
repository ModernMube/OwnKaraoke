using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Media.TextFormatting;
using System;
using System.Collections.Generic;

namespace OwnKaraoke
{
    public partial class OwnKaraokeDisplay : Control
    {
        #region Text Measuring

        /// <summary>
        /// Sizes per element. Plain numbers, the text layouts are thrown away right after
        /// measuring.
        /// </summary>
        private SyllableSize[] _sizes = Array.Empty<SyllableSize>();
        private bool _sizesDirty = true;

        // the same words come up again and again in a song
        private readonly Dictionary<string, SyllableSize> _textSizes = new Dictionary<string, SyllableSize>();

        private readonly System.Text.StringBuilder _stringBuilder = new System.Text.StringBuilder();

        private TextLayout _createLayout(string text) =>
            new TextLayout(text, new Typeface(FontFamily, FontStyle, FontWeight), FontSize);

        private void _measureSyllables()
        {
            if (!_sizesDirty) return;

            _sizesDirty = false;
            _sizes = new SyllableSize[_itemsSourceInternal.Count];
            var _wordEnded = true;

            for (var i = 0; i < _sizes.Length; i++)
            {
                var _text = _textOf(i);
                if (_text == LINE_BREAK)
                {
                    _sizes[i] = new SyllableSize { IsBreak = true };
                    _wordEnded = true;
                    continue;
                }

                if (!_textSizes.TryGetValue(_text, out var _size))
                {
                    using (var _layout = _createLayout(_text))
                    {
                        _size.Advance = _layout.WidthIncludingTrailingWhitespace;
                        _size.Ink = string.IsNullOrWhiteSpace(_text) ? 0 : _layout.Width;
                        _size.Height = _layout.Height;
                    }
                    _textSizes[_text] = _size;
                }

                _size.StartsWord = _wordEnded || (_text.Length > 0 && char.IsWhiteSpace(_text[0]));
                _sizes[i] = _size;
                if (_text.Length > 0) _wordEnded = char.IsWhiteSpace(_text[^1]);
            }
        }

        /// <summary>
        /// Text of an element, kept on one line whatever the source contains.
        /// </summary>
        private string _textOf(int syllable)
        {
            var _text = _itemsSourceInternal[syllable].Text ?? "";
            return _text.AsSpan().IndexOfAny('\r', '\n') < 0 ? _text : _text.Replace('\r', ' ').Replace('\n', ' ');
        }

        /// <summary>
        /// Shapes a whole line in one go and notes where each syllable starts in it.
        /// </summary>
        private KaraokeLine _createLine(int index)
        {
            var _span = _lines[index];
            var _line = new KaraokeLine(this, index, _span);
            if (_line.Count == 0) return _line;

            _stringBuilder.Clear();
            for (var i = _span.First; i <= _span.Last; i++) _stringBuilder.Append(_textOf(i));

            var _layout = _createLayout(_stringBuilder.ToString());
            _line.Text = _layout;

            var _char = 0;
            for (var i = 1; i < _line.Count; i++)
            {
                _char += _textOf(_span.First + i - 1).Length;
                _line.X[i] = Math.Max(_line.X[i - 1], _layout.HitTestTextPosition(_char).X);
            }
            _line.X[_line.Count] = Math.Max(_line.X[_line.Count - 1], _layout.Width);

            _assignChords(_line);
            return _line;
        }

        #endregion
    }
}
