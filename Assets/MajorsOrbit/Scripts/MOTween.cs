using System.Collections;
using UnityEngine;

namespace CIS.MajorsOrbit
{
    public enum MOEase { Linear, Out, InOut }

    /// <summary>
    /// Small animation helper. All timings come from here so they can be tuned in one place, and Reduced Motion
    /// turns every animation into an immediate change.
    /// </summary>
    public class MOTween : MonoBehaviour
    {
        // Timings (seconds) for the shared choreography: DRAW, REVEAL, RISE, SETTLE, FADE.
        public const float Draw = 0.7f, Reveal = 0.6f, Rise = 0.8f, Settle = 0.5f, Fade = 0.35f, Stagger = 0.12f;

        public static bool ReducedMotion;
        static MOTween _host;

        public static MOTween Host
        {
            get
            {
                if (_host == null)
                {
                    var go = new GameObject("MOTween");
                    _host = go.AddComponent<MOTween>();
                }
                return _host;
            }
        }

        public static float Ease(MOEase ease, float t)
        {
            t = Mathf.Clamp01(t);
            if (ease == MOEase.Out) { float u = 1f - t; return 1f - u * u * u; }
            if (ease == MOEase.InOut) return t < 0.5f ? 4f * t * t * t : 1f - Mathf.Pow(-2f * t + 2f, 3f) * 0.5f;
            return t;
        }

        /// <summary>Calls <paramref name="step"/> with 0..1 over time. Returns a handle that can be passed to Stop.</summary>
        public static Coroutine Run(float seconds, System.Action<float> step, MOEase ease = MOEase.Out, float delay = 0f, System.Action done = null)
        {
            return Host.StartCoroutine(Host.Animate(seconds, step, ease, delay, done));
        }

        public static void Stop(Coroutine c)
        {
            if (c != null && _host != null) _host.StopCoroutine(c);
        }

        IEnumerator Animate(float seconds, System.Action<float> step, MOEase ease, float delay, System.Action done)
        {
            if (ReducedMotion) { seconds = 0f; delay = 0f; }
            if (delay > 0f) yield return new WaitForSeconds(delay);
            float t = 0f;
            while (t < seconds)
            {
                step(Ease(ease, t / seconds));
                yield return null;
                t += Time.deltaTime;
            }
            step(1f);
            if (done != null) done();
        }

        /// <summary>Waits, but not at all in Reduced Motion.</summary>
        public static IEnumerator Wait(float seconds)
        {
            if (!ReducedMotion && seconds > 0f) yield return new WaitForSeconds(seconds);
        }

        // ---- the five shared moves -------------------------------------------------------------------------------

        /// <summary>DRAW: a rule grows from its centre.</summary>
        public static void DrawRule(Transform rule, float delay = 0f)
        {
            var full = rule.localScale;
            rule.localScale = new Vector3(0f, full.y, full.z);
            Run(Draw, t => { if (rule != null) rule.localScale = new Vector3(full.x * t, full.y, full.z); }, MOEase.Out, delay);
        }

        /// <summary>REVEAL / RISE: text fades in while moving a short distance up.</summary>
        public static void RevealText(TextMesh text, float delay = 0f, float rise = 0.04f)
        {
            if (text == null) return;
            var color = text.color;
            var pos = text.transform.localPosition;
            float alpha = color.a;
            text.color = new Color(color.r, color.g, color.b, 0f);
            text.transform.localPosition = pos - new Vector3(0f, rise, 0f);
            Run(Reveal, t =>
            {
                if (text == null) return;
                text.color = new Color(color.r, color.g, color.b, alpha * t);
                text.transform.localPosition = pos - new Vector3(0f, rise * (1f - t), 0f);
            }, MOEase.Out, delay);
        }

        /// <summary>SETTLE: an object resolves to its final scale.</summary>
        public static void SettleIn(Transform target, float delay = 0f, float from = 0.86f)
        {
            if (target == null) return;
            var full = target.localScale;
            target.localScale = full * from;
            var go = target.gameObject;
            bool hide = delay > 0f && !ReducedMotion;
            if (hide) go.SetActive(false);
            Run(Settle, t =>
            {
                if (target == null) return;
                if (hide && !go.activeSelf) go.SetActive(true);
                target.localScale = full * Mathf.Lerp(from, 1f, t);
            }, MOEase.Out, delay);
        }
    }
}
