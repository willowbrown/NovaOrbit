namespace Pinball
{
    /// <summary>Arcade style entry of three initials.</summary>
    public class InitialsEntry
    {
        const string Letters = "ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789 ";

        public readonly char[] chars = { 'A', ' ', ' ' };
        public int Slot { get; private set; }
        public bool Done => Slot >= chars.Length;

        public string Text
        {
            get
            {
                string s = new string(chars).Trim();
                return s.Length > 0 ? s : "???";
            }
        }

        /// <summary>Steps the current letter backwards or forwards.</summary>
        public void Cycle(int step)
        {
            if (Done) return;
            int i = Letters.IndexOf(chars[Slot]);
            chars[Slot] = Letters[(i + step + Letters.Length) % Letters.Length];
        }

        /// <summary>A letter typed on the keyboard fills the slot and moves on.</summary>
        public void Type(char c)
        {
            c = char.ToUpperInvariant(c);
            if (Done || c == ' ' || Letters.IndexOf(c) < 0) return;
            chars[Slot] = c;
            Next();
        }

        public void Next()
        {
            if (Done) return;
            Slot++;
            if (!Done && chars[Slot] == ' ') chars[Slot] = 'A';
        }

        public void Back()
        {
            if (Slot == 0) return;
            if (!Done) chars[Slot] = ' ';
            Slot--;
        }
    }
}
