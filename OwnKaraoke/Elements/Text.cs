namespace OwnKaraoke
{
    /// <summary>
    /// Represents a timed text element with text content and absolute timing position for karaoke display.
    /// </summary>
    /// <param name="Text">The text content of the element</param>
    /// <param name="StartTimeMs">The absolute time in milliseconds when this element should start highlighting</param>
    public record TimedTextElement(string Text, double StartTimeMs);

    /// <summary>
    /// A chord name and the moment it starts sounding. Drawn above the syllable that is
    /// being sung at that moment.
    /// </summary>
    /// <param name="Chord">The chord label as it should appear, e.g. "Am7"</param>
    /// <param name="StartTimeMs">Absolute time in milliseconds when the chord begins</param>
    public record TimedChordElement(string Chord, double StartTimeMs);
}
