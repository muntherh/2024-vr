using System.Collections.Generic;

namespace CIS.MajorsOrbit
{
    /// <summary>
    /// One hands-on activity: an objective, hints that reveal a little more each time, an attempt count, and a
    /// takeaway shown when it is completed. Subclasses hold the real state and decide when it is complete.
    /// </summary>
    public abstract class Mission
    {
        public abstract string Title { get; }
        public abstract string Objective { get; }
        /// <summary>What the learner should remember, shown on completion.</summary>
        public abstract string Takeaway { get; }
        protected abstract string[] Hints { get; }

        public bool Completed { get; protected set; }
        public int Attempts { get; protected set; }
        int _hint;

        public string NextHint()
        {
            var h = Hints;
            if (h == null || h.Length == 0) return string.Empty;
            string s = h[_hint < h.Length ? _hint : h.Length - 1];
            if (_hint < h.Length - 1) _hint++;
            return s;
        }

        public void Reset()
        {
            Completed = false;
            Attempts = 0;
            _hint = 0;
            OnReset();
        }

        protected abstract void OnReset();
    }

    /// <summary>The three missions of one world and how far the learner has got.</summary>
    public sealed class WorldProgress
    {
        public readonly List<Mission> Missions = new List<Mission>();

        public int Done
        {
            get { int n = 0; foreach (var m in Missions) if (m.Completed) n++; return n; }
        }

        public int Total { get { return Missions.Count; } }
        public bool AllDone { get { return Missions.Count > 0 && Done == Missions.Count; } }

        /// <summary>Index of the first mission still to do, or -1 when all are complete.</summary>
        public int Next
        {
            get
            {
                for (int i = 0; i < Missions.Count; i++)
                    if (!Missions[i].Completed) return i;
                return -1;
            }
        }

        public void ResetAll()
        {
            foreach (var m in Missions) m.Reset();
        }
    }
}
