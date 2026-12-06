namespace CIS.MajorsOrbit
{
    public enum TravelState
    {
        OrbitIdle,
        PreviewPreparing,
        PreviewReady,
        Transitioning,
        ArrivalPreparing,
        InWorld,
        Returning,
        Failed,
    }

    /// <summary>
    /// Travel between the orbit and a world as explicit states. Every operation carries a token: a callback that
    /// arrives late with an old token is ignored, so a stale load can never move the visitor.
    /// </summary>
    public sealed class TravelMachine
    {
        public TravelState State { get; private set; }
        public int Token { get; private set; }
        public string Target { get; private set; }
        public string Error { get; private set; }

        public TravelMachine() { State = TravelState.OrbitIdle; }

        public bool IsCurrent(int token) { return token == Token; }

        /// <summary>Opens (or re-targets) the portal preview. Latest request wins. Returns the new token, or -1.</summary>
        public int BeginPreview(string majorId)
        {
            if (string.IsNullOrEmpty(majorId)) return -1;
            if (State != TravelState.OrbitIdle && State != TravelState.PreviewPreparing && State != TravelState.PreviewReady && State != TravelState.Failed) return -1;
            State = TravelState.PreviewPreparing;
            Target = majorId;
            Error = null;
            return ++Token;
        }

        public bool PreviewReady(int token)
        {
            if (!IsCurrent(token) || State != TravelState.PreviewPreparing) return false;
            State = TravelState.PreviewReady;
            return true;
        }

        /// <summary>Closes the portal before travelling (Back to Orbit on the portal, or a failed preview).</summary>
        public bool Cancel()
        {
            if (State != TravelState.PreviewPreparing && State != TravelState.PreviewReady && State != TravelState.Failed) return false;
            State = TravelState.OrbitIdle;
            Target = null;
            Error = null;
            Token++;
            return true;
        }

        /// <summary>Commits to the journey. Returns the token to pass to the later steps, or -1 when not allowed.</summary>
        public int BeginTravel()
        {
            if (State != TravelState.PreviewReady) return -1;
            State = TravelState.Transitioning;
            return Token;
        }

        public bool Arriving(int token)
        {
            if (!IsCurrent(token) || State != TravelState.Transitioning) return false;
            State = TravelState.ArrivalPreparing;
            return true;
        }

        public bool Arrived(int token)
        {
            if (!IsCurrent(token) || State != TravelState.ArrivalPreparing) return false;
            State = TravelState.InWorld;
            return true;
        }

        public int BeginReturn()
        {
            if (State != TravelState.InWorld) return -1;
            State = TravelState.Returning;
            return ++Token;
        }

        public bool Returned(int token)
        {
            if (!IsCurrent(token) || State != TravelState.Returning) return false;
            State = TravelState.OrbitIdle;
            Target = null;
            return true;
        }

        public bool Fail(int token, string reason)
        {
            if (!IsCurrent(token)) return false;
            State = TravelState.Failed;
            Error = string.IsNullOrEmpty(reason) ? "The destination could not be prepared." : reason;
            return true;
        }
    }
}
