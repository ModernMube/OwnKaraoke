namespace OwnKaraoke
{
    /// <summary>
    /// Measured size of one element. Advance counts the space after the word too, Ink doesn't.
    /// </summary>
    internal struct SyllableSize
    {
        public double Advance;
        public double Ink;
        public double Height;
        public bool StartsWord;
        public bool IsBreak;
    }
}
