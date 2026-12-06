using System.Collections;
using System.Collections.Generic;
using CIS.MajorsOrbit;
using UnityEngine;

namespace CIS.UTAS2040
{
    /// <summary>
    /// SKY RAIL 2040 (تلفريك ٢٠٤٠) — the director. Put this on one empty GameObject (menu CIS ▸ UTAS 2040 ▸ 1. Create
    /// Scene); everything is built from code. The visitor sits in a cabin that never moves; the world moves past it along
    /// the sky rail, from UTAS Muscat today to the campus and the country of 2040, and ends at a summit at night with a
    /// drone show. About four and a half minutes. A student vision, not an official plan.
    /// </summary>
    public class U40App : MonoBehaviour
    {
        enum State { Loading, Waiting, Riding, Finale, Ended }

        struct Cue
        {
            public float Time;
            public System.Action Act;
            public Cue(float time, System.Action act) { Time = time; Act = act; }
        }

        public static U40App I { get; private set; }

        public MORig Rig { get; private set; }
        public MOAudio Audio { get; private set; }
        public MOPost Post { get; private set; }
        public Transform World { get; private set; }
        public U40Route Route { get; private set; }
        public U40Profile Profile { get; private set; }
        public U40Land Land { get; private set; }
        public U40Sky Sky { get; private set; }
        public U40Cabin Cabin { get; private set; }
        public U40Campus Campus { get; private set; }
        public U40City City { get; private set; }
        public U40Museum Museum { get; private set; }
        public U40Heritage Heritage { get; private set; }
        public U40Portal Portal { get; private set; }
        public U40Finale Finale { get; private set; }
        public bool LowEnd { get; private set; }

        /// <summary>Seconds since the cabin left the valley station.</summary>
        public float RideTime { get { return _t; } }

        [Tooltip("Turn rate limit of the heading (degrees per second). Lower is calmer.")]
        public float MaxTurnRate = 6f;
        [Tooltip("Seconds after the end before the ride resets by itself for the next visitor.")]
        public float AutoResetSeconds = 25f;

        State _state = State.Loading;
        float _t, _yaw, _endedAt;
        int _nextCue;
        readonly List<Cue> _cues = new List<Cue>();
        Light _sun;
        AudioSource _music;
        Coroutine _finale;

        void Awake()
        {
            I = this;
            LowEnd = Application.platform == RuntimePlatform.Android;
            U40Build.Reset();
        }

        void OnDestroy()
        {
            if (I == this) I = null;
        }

        IEnumerator Start()
        {
            Rig = new GameObject("Rig").AddComponent<MORig>();
            Rig.transform.SetParent(transform, false);
            Audio = gameObject.AddComponent<MOAudio>();
            Post = new GameObject("Post Processing").AddComponent<MOPost>();
            Post.transform.SetParent(transform, false);
            Post.Init(Rig.Cam);
            Post.SetGrade(new MOGrade(14f, 10f, new Color(1f, 0.95f, 0.88f), 0.7f, 0.26f)); // warm, cinematic

            var sunGo = new GameObject("Sun");
            sunGo.transform.SetParent(transform, false);
            _sun = sunGo.AddComponent<Light>();
            _sun.type = LightType.Directional;
            _sun.shadows = LowEnd ? LightShadows.None : LightShadows.Soft;
            _sun.shadowStrength = 0.6f;
            RenderSettings.skybox = null;

            World = MOFactory.Empty("World", transform, Vector3.zero).transform;
            Route = new U40Route(U40Layout.Route);
            Profile = new U40Profile(U40Layout.KeyTimes, KeyDistances());
            Land = new U40Land(Route);

            yield return null; // let the rig find out whether a headset is active
            Rig.Locomotion = true; // snap turns (and mouse look on a desktop); there is nowhere to walk
            Rig.Cam.farClipPlane = 4000f;
            Rig.Place(Vector3.zero, 0f);

            Sky = new GameObject("Sky").AddComponent<U40Sky>();
            Sky.transform.SetParent(transform, false);
            Sky.Init(Rig.Cam, _sun, World, LowEnd);
            Sky.SetTime(0f);

            Cabin = new GameObject("Cabin").AddComponent<U40Cabin>();
            Cabin.transform.SetParent(transform, false);
            Cabin.Build(this);
            Cabin.ShowWaiting(false);
            Cabin.SetStatus(U40Text.Ar("loading"));
            PlaceWorld(0f, 0f);

            // build the world in steps, with progress on the cabin's status line
            var rail = Scene<U40Rail>("Rail");
            yield return Step(rail != null ? rail.Build(this) : null, () => rail.Progress, 0f, 0.08f);
            var terrain = Scene<U40Terrain>("Land");
            yield return Step(terrain != null ? terrain.Build(this) : null, () => terrain.Progress, 0.08f, 0.35f);
            Campus = Scene<U40Campus>("Campus");
            yield return Step(Campus.Build(this), () => Campus.Progress, 0.35f, 0.6f);
            City = Scene<U40City>("City");
            yield return Step(City.Build(this), () => City.Progress, 0.6f, 0.8f);
            Museum = Scene<U40Museum>("Museum");
            yield return Step(Museum.Build(this), () => Museum.Progress, 0.8f, 0.83f);
            Heritage = Scene<U40Heritage>("Heritage");
            yield return Step(Heritage.Build(this), () => Heritage.Progress, 0.83f, 0.85f);
            Portal = Scene<U40Portal>("Portal");
            yield return Step(Portal.Build(this), () => Portal.Progress, 0.85f, 0.93f);
            Finale = Scene<U40Finale>("Finale");
            yield return Step(Finale.Build(this), () => Finale.Progress, 0.93f, 1f);
            PlaceWorld(0f, 0f);

            var spectator = Rig.gameObject.AddComponent<MOSpectator>();
            spectator.Init(Rig);
            if (spectator.Camera != null)
            {
                spectator.Camera.farClipPlane = 4000f;
                Post.EnableOn(spectator.Camera);
            }

            var music = U40Assets.Audio("music");
            if (music != null)
            {
                _music = gameObject.AddComponent<AudioSource>();
                _music.clip = music;
                _music.loop = false;
                _music.playOnAwake = false;
                _music.spatialBlend = 0f;
                _music.volume = 0.5f;
            }
            Audio.Ambience(MOAmbience.Wind);
            Audio.ApplyVolumes();
            Debug.Log("[UTAS2040] Ready. Route " + Mathf.RoundToInt(Route.Length) + " m, ride " + Mathf.RoundToInt(Profile.Duration) + " s.\n" + U40Assets.Report());

            BuildCues();
            ResetRide();
        }

        static float[] KeyDistances()
        {
            var route = new U40Route(U40Layout.Route);
            var d = new float[U40Layout.KeyPoints.Length];
            for (int i = 0; i < d.Length; i++)
            {
                int k = U40Layout.KeyPoints[i];
                d[i] = k < 0 ? 2f : route.SAt(k);
            }
            return d;
        }

        T Scene<T>(string name) where T : MonoBehaviour
        {
            var go = new GameObject(name);
            go.transform.SetParent(World, false);
            return go.AddComponent<T>();
        }

        /// <summary>Runs one build coroutine; a scene that fails is logged and left out so the ride still works.</summary>
        IEnumerator Step(IEnumerator build, System.Func<float> progress, float from, float to)
        {
            if (build == null) yield break;
            while (true)
            {
                bool more;
                try { more = build.MoveNext(); }
                catch (System.Exception e)
                {
                    Debug.LogException(e);
                    break;
                }
                if (!more) break;
                float p = 0f;
                try { p = progress(); } catch { }
                Cabin.SetStatus(U40Text.Ar("loading") + "  " + Mathf.RoundToInt(Mathf.Lerp(from, to, p) * 100f) + "%");
                yield return build.Current;
            }
        }

        // ------------------------------------------------------------------------------------------------- ride

        void BuildCues()
        {
            float end = U40Layout.Arrive;
            _cues.Clear();
            // the past: the old village, the falaj and the fort
            _cues.Add(new Cue(0.5f, () => Cabin.Caption("past")));
            _cues.Add(new Cue(10f, () => Cabin.Caption("falaj")));
            // recent years: the centuries roll by over the mosque and the museum
            _cues.Add(new Cue(26f, () => { Cabin.Caption("recent"); Cabin.RollYear(U40Cabin.StartYear, 2026, 28f); }));
            _cues.Add(new Cue(40f, () => Cabin.Caption("museum")));
            // today, then the jump to 2040
            _cues.Add(new Cue(54f, () => Cabin.Caption("today")));
            _cues.Add(new Cue(60f, () => Cabin.Caption("us")));
            _cues.Add(new Cue(68f, () => { Campus.BeginTransform(18f); Audio.PowerUp(); }));
            _cues.Add(new Cue(70f, () => { Cabin.Caption("jump"); Cabin.RollYear(2026, 2040, 15f); }));
            _cues.Add(new Cue(88f, () => { Cabin.Caption("campus"); Cabin.Pillar(0); }));
            _cues.Add(new Cue(98f, () => Cabin.Caption("point")));
            // 2040 as the plans draw it
            _cues.Add(new Cue(116f, () => { Cabin.Caption("city"); Cabin.Pillar(2); City.StartStreams(); }));
            _cues.Add(new Cue(128f, () => { Cabin.Caption("service"); City.SendService(); }));
            _cues.Add(new Cue(152f, () => { Cabin.Caption("energy"); Cabin.Pillar(3); }));
            _cues.Add(new Cue(172f, () => { Cabin.Caption("portal"); Cabin.Pillar(1); Portal.Open(); Audio.Unlock(); }));
            _cues.Add(new Cue(182f, () => Portal.Launch()));
            _cues.Add(new Cue(206f, () => Cabin.Caption("people")));
            _cues.Add(new Cue(222f, () => Cabin.Caption("builders")));
            _cues.Add(new Cue(end, () => { Cabin.Caption("summit"); Audio.Good(); }));
            _cues.Add(new Cue(end + 4f, StartFinale));
        }

        /// <summary>Back to the valley station, ready for the next visitor.</summary>
        public void ResetRide()
        {
            if (_finale != null) { StopCoroutine(_finale); _finale = null; }
            _t = 0f;
            _nextCue = 0;
            _yaw = Route.Yaw(0f);
            Safe(() => Campus.ResetState());
            Safe(() => City.ResetState());
            Safe(() => Portal.ResetState());
            Safe(() => Finale.ResetState());
            Cabin.ResetAll();
            Cabin.ShowAgain(false);
            Cabin.ShowWaiting(true);
            Sky.SetTime(0f);
            PlaceWorld(0f, _yaw);
            if (_music != null) _music.Stop();
            _state = State.Waiting;
        }

        public void StartRide()
        {
            if (_state != State.Waiting) return;
            Audio.Click();
            Cabin.HideTitle();
            Cabin.ShowWaiting(false);
            Cabin.ClearCaption();
            Cabin.SetStatus("");
            if (_music != null) _music.Play();
            _state = State.Riding;
        }

        void StartFinale()
        {
            _state = State.Finale;
            if (Finale != null) _finale = StartCoroutine(RunFinale());
            else EndRide();
        }

        IEnumerator RunFinale()
        {
            yield return Finale.Play();
            _finale = null;
            EndRide();
        }

        void EndRide()
        {
            _state = State.Ended;
            _endedAt = Time.time;
            Cabin.ShowAgain(true);
            Cabin.SetStatus(U40Text.Ar("disclaimer"));
        }

        static void Safe(System.Action a)
        {
            try { a(); }
            catch (System.Exception e) { Debug.LogException(e); }
        }

        /// <summary>Moves the world so the route point at distance <paramref name="s"/> sits at the cabin, heading +Z.</summary>
        void PlaceWorld(float s, float yaw)
        {
            var rot = Quaternion.Euler(0f, -yaw, 0f);
            World.rotation = rot;
            World.position = -(rot * Route.Point(s));
            Physics.SyncTransforms();
        }

        void Update()
        {
            if (_state == State.Loading) return;
            Keys();

            if (_state == State.Riding || _state == State.Finale || _state == State.Ended)
            {
                _t += Time.deltaTime;
                float s = Profile.Distance(_t);
                _yaw = Mathf.MoveTowardsAngle(_yaw, Route.Yaw(s), MaxTurnRate * Time.deltaTime);
                PlaceWorld(s, _yaw);
                Sky.SetTime(_t);
                while (_nextCue < _cues.Count && _t >= _cues[_nextCue].Time)
                {
                    var cue = _cues[_nextCue++];
                    Safe(cue.Act);
                }
            }
            if (_state == State.Ended && Time.time - _endedAt > AutoResetSeconds) ResetRide();
        }

        void Keys()
        {
            var kb = UnityEngine.InputSystem.Keyboard.current;
            if (kb == null) return;
            if (_state == State.Waiting && (kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame)) StartRide();
            if (kb.nKey.wasPressedThisFrame) ResetRide();
            // rehearsal: ] jumps ten seconds ahead (cues on the way still play)
            if (kb.rightBracketKey.wasPressedThisFrame && _state == State.Riding) _t += 10f;
        }
    }
}
