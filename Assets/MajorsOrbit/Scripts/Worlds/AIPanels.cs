using System.Collections.Generic;
using UnityEngine;

namespace CIS.MajorsOrbit
{
    /// <summary>Mission 2 of the AI Lab: label twelve emails, train on those labels, and see the measured test result.</summary>
    public class TrainPanel : MissionPanel
    {
        TrainMission M { get { return (TrainMission)Mission; } }
        readonly List<MOButton> _normal = new List<MOButton>(), _spam = new List<MOButton>();
        MOLabel _result, _count;
        MOButton _train;

        protected override void BuildContent(Transform t)
        {
            for (int i = 0; i < M.Samples.Count; i++)
            {
                int row = i;
                float x = i < 6 ? Left : 0.04f;
                float y = 0.54f - (i % 6) * 0.105f;
                var s = M.Samples[i];
                Text(new Vector3(x, y + 0.018f, Z1), Cut(s.Subject, 30), 0.028f, MOUI.Ink);
                Text(new Vector3(x, y - 0.026f, Z1), s.Links + " links, " + s.Caps + " CAPITAL words", 0.02f, MOUI.Faint, TextAnchor.MiddleLeft, MOFont.Mono);
                _normal.Add(Button(new Vector3(x + 0.98f, y, Z2), new Vector2(0.24f, 0.085f), "Normal", () => Label(row, 0), false, 0.024f));
                _spam.Add(Button(new Vector3(x + 1.24f, y, Z2), new Vector2(0.24f, 0.085f), "Spam", () => Label(row, 1), false, 0.024f));
            }
            _train = Button(new Vector3(-1.0f, -0.22f, Z2), new Vector2(0.95f, 0.13f), "Train and Test", Train, true, 0.038f);
            _count = Text(new Vector3(-1.47f, -0.34f, Z1), "", 0.026f, MOUI.Dim);
            _result = Text(new Vector3(-0.45f, -0.14f, Z1), "", 0.028f, MOUI.Ink, TextAnchor.UpperLeft, MOFont.Body, 1.93f);
        }

        void Label(int row, int label)
        {
            M.SetLabel(row, label);
            App.Audio.Tick();
            Status("");
            Changed();
        }

        void Train()
        {
            var r = M.Train();
            if (r == null) { App.Audio.Bad(); Status("Label all 12 emails first. " + (M.Samples.Count - M.Labelled) + " still have no label.", MOUI.Warn); return; }
            if (!Mission.Completed) { App.Audio.Bad(); Status("The model got " + r.Correct + " of 8. It needs at least " + TrainMission.Needed + ". Look at your labels again and retrain.", MOUI.Bad); }
            Changed();
            ((AILab)World).Pulse();
        }

        public override void Refresh()
        {
            for (int i = 0; i < _normal.Count; i++)
            {
                _normal[i].SetSelected(M.Label(i) == 0);
                _spam[i].SetSelected(M.Label(i) == 1);
            }
            _count.Set(M.Labelled + " of " + M.Samples.Count + " labelled");
            var r = M.Report;
            if (r == null)
            {
                _result.Set("The model will learn only from your labels, then be tested on 8 emails it has never seen.");
                _result.Color = MOUI.Dim;
                return;
            }
            var sb = new System.Text.StringBuilder();
            sb.Append("Test result: ").Append(r.Correct).Append(" of ").Append(r.Total).Append(" correct.");
            if (M.LabelsDifferent > 0) sb.Append("  ").Append(M.LabelsDifferent).Append(" of your labels differ from the reference labels.");
            int shown = 0;
            for (int i = 0; i < r.Right.Count && shown < 3; i++)
            {
                if (r.Right[i]) continue;
                var s = PatternData.Test[i];
                sb.Append("\n✗  “").Append(Cut(s.Subject, 30)).Append("” is ").Append(PatternData.Classes[s.Label].ToLowerInvariant())
                  .Append(", the model said ").Append(PatternData.Classes[r.Predictions[i].Label].ToLowerInvariant());
                shown++;
            }
            _result.Set(sb.ToString());
            _result.Color = r.Correct >= TrainMission.Needed ? MOUI.Good : MOUI.Bad;
        }
    }

    /// <summary>Mission 3: a training set with defects; repair it and compare the model before and after, honestly.</summary>
    public class QualityPanel : MissionPanel
    {
        QualityMission M { get { return (QualityMission)Mission; } }
        const int MaxRows = 18;
        readonly List<MOLabel> _subject = new List<MOLabel>(), _data = new List<MOLabel>();
        readonly List<MOButton> _flip = new List<MOButton>(), _fill = new List<MOButton>();
        MOLabel _balance, _verdict;
        MOButton _collect;

        protected override void BuildContent(Transform t)
        {
            for (int i = 0; i < MaxRows; i++)
            {
                int row = i;
                float x = i < 9 ? Left : 0.03f;
                float y = 0.55f - (i % 9) * 0.076f;
                _subject.Add(Text(new Vector3(x, y, Z1), "", 0.022f, MOUI.Ink));
                _data.Add(Text(new Vector3(x + 0.56f, y, Z1), "", 0.021f, MOUI.Dim, TextAnchor.MiddleLeft, MOFont.Mono));
                _flip.Add(Button(new Vector3(x + 1.13f, y, Z2), new Vector2(0.2f, 0.062f), "Flip", () => Act(() => M.FlipLabel(row)), false, 0.021f));
                _fill.Add(Button(new Vector3(x + 1.35f, y, Z2), new Vector2(0.2f, 0.062f), "Find", () => Act(() => M.FillMissing(row)), false, 0.021f));
            }
            _collect = Button(new Vector3(-0.98f, -0.25f, Z2), new Vector2(1.0f, 0.1f), "Collect 4 More Spam Examples", () => Act(M.CollectMore), false, 0.026f);
            Button(new Vector3(-0.98f, -0.38f, Z2), new Vector2(1.0f, 0.11f), "Compare Before and After", Compare, true, 0.03f);
            _balance = Text(new Vector3(-1.47f, -0.5f, Z1), "", 0.026f, MOUI.Dim);
            _verdict = Text(new Vector3(-0.42f, -0.2f, Z1), "", 0.028f, MOUI.Ink, TextAnchor.UpperLeft, MOFont.Body, 1.9f);
        }

        void Act(System.Action change)
        {
            change();
            App.Audio.Tick();
            Status("");
            Changed();
        }

        void Compare()
        {
            M.Compare();
            if (!Mission.Completed) App.Audio.Click();
            Changed();
            ((AILab)World).Pulse();
        }

        public override void Refresh()
        {
            for (int i = 0; i < MaxRows; i++)
            {
                bool on = i < M.Rows.Count;
                _subject[i].gameObject.SetActive(on);
                _data[i].gameObject.SetActive(on);
                _flip[i].gameObject.SetActive(on);
                _fill[i].gameObject.SetActive(on && M.Rows[i].Missing);
                if (!on) continue;
                var r = M.Rows[i];
                _subject[i].Set((r.Added ? "+ " : "") + Cut(r.Subject, 24));
                _data[i].Set("L" + r.Links + " C" + (r.Missing ? "?" : r.Caps.ToString()) + "  " + (r.GivenLabel == 1 ? "SPAM" : "normal"));
                _data[i].Color = r.GivenLabel == 1 ? MOMat.Hex("#ff9cbf") : MOMat.Hex("#a9dcff");
            }
            _collect.SetEnabled(!M.MoreCollected);
            _balance.Set("Training set: " + M.NormalRows + " normal, " + M.SpamRows + " spam");
            if (!M.Compared)
            {
                _verdict.Set("L = links, C = CAPITAL words, ? = never recorded. Flip changes a label; Find looks up a missing count. Original model: " + M.Baseline + " of 8 on the test emails.");
                _verdict.Color = MOUI.Dim;
            }
            else
            {
                _verdict.Set(M.Verdict());
                _verdict.Color = M.Current > M.Baseline ? MOUI.Good : M.Current < M.Baseline ? MOUI.Bad : MOUI.Ink;
            }
        }
    }
}
