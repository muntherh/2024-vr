using System.Collections.Generic;

namespace CIS.MajorsOrbit
{
    /// <summary>One fictional email described by two clues, with its label (0 = normal, 1 = spam).</summary>
    public sealed class EmailSample
    {
        public readonly string Subject;
        public readonly int Links, Caps, Label;

        public EmailSample(string subject, int links, int caps, int label)
        {
            Subject = subject; Links = links; Caps = caps; Label = label;
        }
    }

    /// <summary>
    /// The small synthetic dataset for "Discover the Pattern". Every email is invented for teaching; the two clues
    /// are counts from 0 to 10. 25 labelled emails train the model and 8 different ones test it.
    /// </summary>
    public static class PatternData
    {
        public const int Max = 10;
        public const string FeatureX = "Links in the email";
        public const string FeatureY = "Words in CAPITALS";
        public static readonly string[] Classes = { "Normal", "Spam" };

        public static readonly EmailSample[] Training =
        {
            new EmailSample("Lunch at 1 pm?", 0, 0, 0),
            new EmailSample("Notes from today's lecture", 1, 0, 0),
            new EmailSample("HAPPY BIRTHDAY from the team", 0, 2, 0),
            new EmailSample("Project group: next steps", 1, 1, 0),
            new EmailSample("Photos from the trip", 2, 1, 0),
            new EmailSample("Workshop slides and LINKS", 2, 3, 0),
            new EmailSample("Reading list for week 5", 3, 0, 0),
            new EmailSample("REMINDER: quiz on SUNDAY", 1, 4, 0),
            new EmailSample("Lab booking confirmed", 3, 2, 0),
            new EmailSample("Useful tutorial videos", 4, 1, 0),
            new EmailSample("IMPORTANT: room change TODAY", 2, 5, 0),
            new EmailSample("Club newsletter, November", 4, 3, 0),
            new EmailSample("Conference: call for posters", 5, 4, 0),
            new EmailSample("WIN A FREE LAPTOP NOW", 8, 9, 1),
            new EmailSample("Cheap followers, click here", 9, 7, 1),
            new EmailSample("YOUR ACCOUNT IS LOCKED, ACT NOW", 7, 8, 1),
            new EmailSample("MAKE MONEY FAST", 10, 10, 1),
            new EmailSample("CONGRATULATIONS, YOU WON", 6, 9, 1),
            new EmailSample("Best deals of the year", 9, 5, 1),
            new EmailSample("Claim your gift card", 8, 6, 1),
            new EmailSample("URGENT PAYMENT REQUIRED", 5, 8, 1),
            new EmailSample("Lose weight in 3 days", 7, 5, 1),
            new EmailSample("Hot offers, links inside", 10, 7, 1),
            new EmailSample("Exclusive VIP invitation", 6, 6, 1),
            new EmailSample("FINAL WARNING: VERIFY NOW", 3, 7, 1),
        };

        public static readonly EmailSample[] Test =
        {
            new EmailSample("Lab report feedback", 1, 2, 0),
            new EmailSample("CLICK HERE: FREE PHONE", 9, 8, 1),
            new EmailSample("Club meeting agenda", 3, 4, 0),
            new EmailSample("Library: new e-books this week", 6, 4, 0),
            new EmailSample("Cheap watches, limited time", 5, 6, 1),
            new EmailSample("You are selected for a reward", 4, 5, 1),
            new EmailSample("URGENT: confirm your password", 7, 7, 1),
            new EmailSample("EXAM TIMETABLE, PLEASE READ", 2, 6, 0),
        };

        /// <summary>Emails the visitor can try (labels are not given to the model).</summary>
        public static readonly EmailSample[] Examples =
        {
            new EmailSample("Group study tonight?", 0, 1, 0),
            new EmailSample("Department newsletter", 3, 3, 0),
            new EmailSample("FREE TICKETS!!! CLICK HERE", 7, 9, 1),
            new EmailSample("Limited offer for students", 5, 5, -1),
        };
    }

    public struct Neighbour
    {
        public int Index;
        public int Distance2;
    }

    public sealed class Prediction
    {
        public int Label;
        public readonly int[] Votes = new int[2];
        public readonly List<Neighbour> Neighbours = new List<Neighbour>();
    }

    /// <summary>
    /// k-nearest neighbours: a new email gets the label most common among the k training emails closest to it
    /// (straight-line distance between the clue counts). Fully deterministic: equal distances go to the earlier
    /// training email. With two classes and odd k there is never a tied vote.
    /// </summary>
    public sealed class KnnClassifier
    {
        readonly EmailSample[] _train;
        public int K { get; private set; }

        public KnnClassifier(EmailSample[] train, int k)
        {
            if (train == null || train.Length == 0) throw new System.ArgumentException("Training data is empty.");
            if (k < 1 || k % 2 == 0 || k > train.Length) throw new System.ArgumentOutOfRangeException("k", "k must be odd and at most the number of training emails.");
            _train = train;
            K = k;
        }

        public Prediction Predict(int links, int caps)
        {
            var all = new List<Neighbour>(_train.Length);
            for (int i = 0; i < _train.Length; i++)
            {
                int dx = _train[i].Links - links, dy = _train[i].Caps - caps;
                all.Add(new Neighbour { Index = i, Distance2 = dx * dx + dy * dy });
            }
            all.Sort((a, b) => a.Distance2 != b.Distance2 ? a.Distance2.CompareTo(b.Distance2) : a.Index.CompareTo(b.Index));
            var p = new Prediction();
            for (int i = 0; i < K; i++)
            {
                p.Neighbours.Add(all[i]);
                p.Votes[_train[all[i].Index].Label]++;
            }
            p.Label = p.Votes[1] > p.Votes[0] ? 1 : 0;
            return p;
        }
    }

    public sealed class TestReport
    {
        public readonly List<Prediction> Predictions = new List<Prediction>();
        public readonly List<bool> Right = new List<bool>();
        public int Correct;
        public int Total { get { return Right.Count; } }
    }

    /// <summary>State of the "Discover the Pattern" activity. The board only shows what this computes.</summary>
    public sealed class PatternExercise
    {
        public static readonly int[] AllowedK = { 1, 3, 5 };

        public int Links { get; private set; }
        public int Caps { get; private set; }
        public int K { get; private set; }
        /// <summary>Index into <see cref="PatternData.Examples"/>, or -1 when the clues were set by hand.</summary>
        public int Example { get; private set; }
        public TestReport Report { get; private set; }
        KnnClassifier _model;

        public PatternExercise() { Reset(); }

        public void Reset()
        {
            K = 3;
            _model = new KnnClassifier(PatternData.Training, K);
            Report = null;
            UseExample(0);
        }

        public Prediction Current { get { return _model.Predict(Links, Caps); } }
        public KnnClassifier Model { get { return _model; } }

        public void SetLinks(int v) { Links = Clamp(v); Example = -1; }
        public void SetCaps(int v) { Caps = Clamp(v); Example = -1; }

        static int Clamp(int v) { return v < 0 ? 0 : v > PatternData.Max ? PatternData.Max : v; }

        public bool UseExample(int index)
        {
            if (index < 0 || index >= PatternData.Examples.Length) return false;
            Example = index;
            Links = PatternData.Examples[index].Links;
            Caps = PatternData.Examples[index].Caps;
            return true;
        }

        /// <summary>Changes k (1, 3 or 5). An existing test report is re-run so it always matches the model.</summary>
        public bool SetK(int k)
        {
            if (System.Array.IndexOf(AllowedK, k) < 0) return false;
            K = k;
            _model = new KnnClassifier(PatternData.Training, k);
            if (Report != null) RunTest();
            return true;
        }

        public TestReport RunTest()
        {
            var r = new TestReport();
            foreach (var s in PatternData.Test)
            {
                var p = _model.Predict(s.Links, s.Caps);
                bool ok = p.Label == s.Label;
                r.Predictions.Add(p);
                r.Right.Add(ok);
                if (ok) r.Correct++;
            }
            Report = r;
            return r;
        }

        /// <summary>How many of the 121 possible clue combinations the current model calls spam.</summary>
        public int SpamCells()
        {
            int n = 0;
            for (int x = 0; x <= PatternData.Max; x++)
                for (int y = 0; y <= PatternData.Max; y++)
                    if (_model.Predict(x, y).Label == 1) n++;
            return n;
        }

        public string Explain(Prediction p)
        {
            string label = PatternData.Classes[p.Label].ToUpperInvariant();
            if (K == 1)
                return "Prediction: " + label + ". The most similar training email is " + PatternData.Classes[p.Label].ToLowerInvariant() + ".";
            return "Prediction: " + label + ". Of the " + K + " most similar training emails, " + p.Votes[1] + " " + (p.Votes[1] == 1 ? "is" : "are")
                   + " spam and " + p.Votes[0] + " " + (p.Votes[0] == 1 ? "is" : "are") + " normal.";
        }
    }
}
