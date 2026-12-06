using System.Collections.Generic;

namespace CIS.MajorsOrbit
{
    // ============================================================================== 1. discover the pattern

    /// <summary>
    /// Four rounds: the learner predicts an email before the model answers, then sees the model's reasons.
    /// Wraps <see cref="PatternExercise"/>, which stays free to explore afterwards.
    /// </summary>
    public sealed class PatternMission : Mission
    {
        public readonly PatternExercise Exercise = new PatternExercise();
        public int Round { get; private set; }
        public int Agreed { get; private set; }
        /// <summary>The learner's guess for the current round (-1 = not yet), and the feedback for it.</summary>
        public int Guess { get; private set; }
        public string Feedback { get; private set; }

        public PatternMission() { OnReset(); }

        public int Rounds { get { return PatternData.Examples.Length; } }
        public bool RoundAnswered { get { return Guess >= 0; } }

        public override string Title { get { return "Discover the pattern"; } }
        public override string Objective { get { return "A spam filter learned from 25 labelled emails. For each new email, make your own prediction first, then see what the model says and why."; } }
        public override string Takeaway { get { return "A model predicts from similar past examples. Near the border between groups its answer can change, and it can be wrong."; } }
        protected override string[] Hints
        {
            get
            {
                return new[]
                {
                    "Blue dots are normal emails, pink dots are spam. Where does the diamond sit?",
                    "Many links and many CAPITAL words pull an email toward the spam group.",
                    "The model takes a vote among the nearest dots. Count the colours around the diamond.",
                };
            }
        }

        /// <summary>The learner predicts the current email (0 normal, 1 spam). Returns the explanation.</summary>
        public string Predict(int label)
        {
            if (Completed || RoundAnswered) return Feedback;
            Attempts++;
            Guess = label;
            var p = Exercise.Current;
            var example = PatternData.Examples[Round];
            string you = PatternData.Classes[label].ToLowerInvariant();
            string model = PatternData.Classes[p.Label].ToLowerInvariant();
            if (label == p.Label) Agreed++;
            string head = label == p.Label ? "You and the model agree: " + model + ". " : "You said " + you + "; the model says " + model + ". ";
            string why = Exercise.Explain(p);
            string note = example.Label < 0
                ? " This email sits on the border: with k = 1 the model says normal, with k = 3 it says spam. Neither is certain."
                : "";
            Feedback = head + why.Substring(why.IndexOf('.') + 2) + note;
            return Feedback;
        }

        /// <summary>Moves to the next email, or completes the mission after the last one.</summary>
        public void NextRound()
        {
            if (!RoundAnswered) return;
            if (Round >= Rounds - 1) { Completed = true; return; }
            Round++;
            Guess = -1;
            Feedback = null;
            Exercise.UseExample(Round);
        }

        protected override void OnReset()
        {
            Exercise.Reset();
            Round = 0; Agreed = 0; Guess = -1; Feedback = null;
            Exercise.UseExample(0);
        }
    }

    // ============================================================================ 2. train a tiny classifier

    /// <summary>
    /// The learner labels twelve emails; a k-nearest-neighbours model (k = 3) is trained on exactly those labels and
    /// evaluated on the fixed test set. Wrong labels really do make a worse model.
    /// </summary>
    public sealed class TrainMission : Mission
    {
        static readonly int[] Picks = { 0, 3, 5, 7, 11, 12, 13, 15, 18, 20, 23, 24 };
        public const int Needed = 6;

        public readonly List<EmailSample> Samples = new List<EmailSample>();
        readonly int[] _labels;
        public TestReport Report { get; private set; }
        public int LabelsDifferent { get; private set; }

        public TrainMission()
        {
            // shown in a mixed order so the list itself gives nothing away
            int[] order = { 7, 2, 10, 0, 5, 8, 3, 11, 1, 6, 9, 4 };
            foreach (int i in order) Samples.Add(PatternData.Training[Picks[i]]);
            _labels = new int[Samples.Count];
            OnReset();
        }

        public override string Title { get { return "Train a tiny classifier"; } }
        public override string Objective { get { return "Label each of the 12 emails as normal or spam, then train the model on your labels and test it on 8 emails it has never seen."; } }
        public override string Takeaway { get { return "A model learns whatever its labels say. People label the data, so careful labelling is part of building AI."; } }
        protected override string[] Hints
        {
            get
            {
                return new[]
                {
                    "Read the subject as a person would: is it ordinary, or is it bait?",
                    "Every email needs a label before training can start.",
                    "If the test score is low, look again at the labels you were least sure about, change them, and train again.",
                };
            }
        }

        public int Label(int i) { return _labels[i]; }
        public int Labelled { get { int n = 0; foreach (int l in _labels) if (l >= 0) n++; return n; } }

        /// <summary>Sets a label (0 normal, 1 spam). The trained model is discarded: it no longer matches the labels.</summary>
        public void SetLabel(int i, int label)
        {
            if (i < 0 || i >= _labels.Length || (label != 0 && label != 1)) return;
            _labels[i] = label;
            Report = null;
        }

        /// <summary>Trains on the learner's labels and evaluates on the test set. Null when labels are missing.</summary>
        public TestReport Train()
        {
            if (Labelled < _labels.Length) return null;
            Attempts++;
            var data = new EmailSample[Samples.Count];
            LabelsDifferent = 0;
            for (int i = 0; i < data.Length; i++)
            {
                data[i] = new EmailSample(Samples[i].Subject, Samples[i].Links, Samples[i].Caps, _labels[i]);
                if (_labels[i] != Samples[i].Label) LabelsDifferent++;
            }
            var model = new KnnClassifier(data, 3);
            var r = new TestReport();
            foreach (var s in PatternData.Test)
            {
                var p = model.Predict(s.Links, s.Caps);
                bool ok = p.Label == s.Label;
                r.Predictions.Add(p);
                r.Right.Add(ok);
                if (ok) r.Correct++;
            }
            Report = r;
            if (r.Correct >= Needed) Completed = true;
            return r;
        }

        protected override void OnReset()
        {
            for (int i = 0; i < _labels.Length; i++) _labels[i] = -1;
            Report = null;
            LabelsDifferent = 0;
        }
    }

    // ============================================================================== 3. data quality experiment

    public enum RowDefect { None, WrongLabel, MissingValue }

    public sealed class DataRow
    {
        public string Subject;
        public int Links, Caps, TrueLabel, GivenLabel;
        public RowDefect Defect;
        /// <summary>The CAPITALS count is unknown ("?") until the learner fills it in; the model reads unknown as 0.</summary>
        public bool Missing;
        public bool Removed;
        public bool Added;
    }

    /// <summary>
    /// A training set with three kinds of problem: wrong labels, missing values, and too few spam examples. The
    /// learner repairs what they choose and compares the model before and after on the same fixed test set.
    /// Scores are computed, never staged: some repairs raise the score and some leave it unchanged.
    /// </summary>
    public sealed class QualityMission : Mission
    {
        public readonly List<DataRow> Rows = new List<DataRow>();
        public int Baseline { get; private set; }
        public int Current { get; private set; }
        public bool Compared { get; private set; }
        public bool MoreCollected { get; private set; }
        public int Changes { get; private set; }

        public QualityMission() { OnReset(); }

        public override string Title { get { return "Data quality experiment"; } }
        public override string Objective { get { return "This training set has problems: wrong labels, missing values and too few spam examples. Repair what you can, then compare the model before and after."; } }
        public override string Takeaway { get { return "Better data often gives a better model, but not every repair changes the score. Measure, do not assume."; } }
        protected override string[] Hints
        {
            get
            {
                return new[]
                {
                    "Read the labels against the subjects. Three of them do not fit.",
                    "A \"?\" means the count was never recorded. The model reads it as 0, which is not true.",
                    "There are far more normal emails than spam. Collecting more spam examples gives the model more to learn from.",
                };
            }
        }

        static DataRow Row(string subject, int links, int caps, int label, RowDefect defect = RowDefect.None)
        {
            var r = new DataRow { Subject = subject, Links = links, Caps = caps, TrueLabel = label, GivenLabel = label, Defect = defect };
            if (defect == RowDefect.WrongLabel) r.GivenLabel = 1 - label;
            if (defect == RowDefect.MissingValue) r.Missing = true;
            return r;
        }

        protected override void OnReset()
        {
            Rows.Clear();
            Rows.Add(Row("Lunch at 1 pm?", 0, 0, 0));
            Rows.Add(Row("YOUR ACCOUNT IS LOCKED, ACT NOW", 7, 8, 1, RowDefect.WrongLabel));
            Rows.Add(Row("Project group: next steps", 1, 1, 0));
            Rows.Add(Row("Best deals of the year", 9, 5, 1, RowDefect.MissingValue));
            Rows.Add(Row("Workshop slides and LINKS", 2, 3, 0));
            Rows.Add(Row("Reading list for week 5", 3, 0, 0, RowDefect.WrongLabel));
            Rows.Add(Row("Lab booking confirmed", 3, 2, 0));
            Rows.Add(Row("WIN A FREE LAPTOP NOW", 8, 9, 1));
            Rows.Add(Row("Useful tutorial videos", 4, 1, 0));
            Rows.Add(Row("CONGRATULATIONS, YOU WON", 6, 9, 1, RowDefect.WrongLabel));
            Rows.Add(Row("IMPORTANT: room change TODAY", 2, 5, 0));
            Rows.Add(Row("URGENT PAYMENT REQUIRED", 5, 8, 1, RowDefect.MissingValue));
            Rows.Add(Row("REMINDER: quiz on SUNDAY", 1, 4, 0));
            Rows.Add(Row("Cheap followers, click here", 9, 7, 1));
            Compared = false; MoreCollected = false; Changes = 0;
            Baseline = Score();
            Current = Baseline;
        }

        public void FlipLabel(int i)
        {
            if (i < 0 || i >= Rows.Count) return;
            Rows[i].GivenLabel = 1 - Rows[i].GivenLabel;
            Changed();
        }

        /// <summary>Looks the missing count up (the true value appears).</summary>
        public void FillMissing(int i)
        {
            if (i < 0 || i >= Rows.Count || !Rows[i].Missing) return;
            Rows[i].Missing = false;
            Changed();
        }

        public void ToggleRemoved(int i)
        {
            if (i < 0 || i >= Rows.Count) return;
            Rows[i].Removed = !Rows[i].Removed;
            Changed();
        }

        /// <summary>Adds four more labelled spam examples to balance the set.</summary>
        public void CollectMore()
        {
            if (MoreCollected) return;
            MoreCollected = true;
            foreach (var r in new[] { Row("MAKE MONEY FAST", 10, 10, 1), Row("Claim your gift card", 8, 6, 1), Row("Exclusive VIP invitation", 6, 6, 1), Row("FINAL WARNING: VERIFY NOW", 3, 7, 1) })
            {
                r.Added = true;
                Rows.Add(r);
            }
            Changed();
        }

        void Changed()
        {
            Changes++;
            Compared = false;
        }

        public int SpamRows { get { int n = 0; foreach (var r in Rows) if (!r.Removed && r.GivenLabel == 1) n++; return n; } }
        public int NormalRows { get { int n = 0; foreach (var r in Rows) if (!r.Removed && r.GivenLabel == 0) n++; return n; } }

        /// <summary>Trains k = 3 on the rows as they stand and returns how many of the 8 test emails it gets right.</summary>
        public int Score()
        {
            var data = new List<EmailSample>();
            foreach (var r in Rows)
                if (!r.Removed) data.Add(new EmailSample(r.Subject, r.Links, r.Missing ? 0 : r.Caps, r.GivenLabel));
            if (data.Count < 3) return 0;
            var model = new KnnClassifier(data.ToArray(), 3);
            int correct = 0;
            foreach (var s in PatternData.Test)
                if (model.Predict(s.Links, s.Caps).Label == s.Label) correct++;
            return correct;
        }

        /// <summary>Retrains on the repaired data and compares with the original. Completes when the score went up.</summary>
        public int Compare()
        {
            Attempts++;
            Current = Score();
            Compared = true;
            if (Changes > 0 && Current > Baseline) Completed = true;
            return Current;
        }

        public string Verdict()
        {
            if (!Compared) return "";
            if (Changes == 0) return "Nothing was changed yet, so the score is the same: " + Baseline + " of 8.";
            if (Current > Baseline) return "Before: " + Baseline + " of 8.  After your repairs: " + Current + " of 8. The cleaner data gave a better model.";
            if (Current == Baseline) return "Before: " + Baseline + " of 8.  After: " + Current + " of 8. No change this time: that repair made the data more truthful, but these 8 test emails did not depend on it. Try another kind of repair.";
            return "Before: " + Baseline + " of 8.  After: " + Current + " of 8. The score went down. Check the labels you flipped.";
        }
    }
}
