using System;

namespace CIS.MajorsOrbit
{
    /// <summary>The one authoritative "which major is selected" state. Selecting the current major changes nothing.</summary>
    public sealed class OrbitSelection
    {
        public int Count { get; private set; }
        public int Index { get; private set; }
        public event Action<int> Changed;

        public OrbitSelection(int count, int start = 0)
        {
            if (count < 1) throw new ArgumentOutOfRangeException("count");
            Count = count;
            Index = Wrap(start);
        }

        int Wrap(int i) { return ((i % Count) + Count) % Count; }

        /// <summary>True when the selection really changed (listeners are told exactly once).</summary>
        public bool Select(int index)
        {
            if (index < 0 || index >= Count || index == Index) return false;
            Index = index;
            var handler = Changed;
            if (handler != null) handler(index);
            return true;
        }

        public bool Next() { return Select(Wrap(Index + 1)); }
        public bool Previous() { return Select(Wrap(Index - 1)); }
        public int Left { get { return Wrap(Index - 1); } }
        public int Right { get { return Wrap(Index + 1); } }

        /// <summary>Signed distance of an item from the selected one, e.g. -2..2 for five items (0 = selected).</summary>
        public int Offset(int index)
        {
            int d = Wrap(index - Index);
            return d > Count / 2 ? d - Count : d;
        }
    }
}
