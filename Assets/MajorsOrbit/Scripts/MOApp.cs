using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace CIS.MajorsOrbit
{
    /// <summary>Key light and ambient light for one place (the orbit or a world).</summary>
    [System.Serializable]
    public struct LightProfile
    {
        public Vector3 Direction;
        public Color Color;
        public float Intensity;
        public Color Ambient;
        /// <summary>Linear distance fog; off when <see cref="FogEnd"/> is 0.</summary>
        public Color FogColor;
        public float FogStart, FogEnd;

        public LightProfile(Vector3 direction, Color color, float intensity, Color ambient)
        {
            Direction = direction; Color = color; Intensity = intensity; Ambient = ambient;
            FogColor = Color.black; FogStart = 0f; FogEnd = 0f;
        }

        public LightProfile(Vector3 direction, Color color, float intensity, Color ambient, Color fogColor, float fogStart, float fogEnd)
        {
            Direction = direction; Color = color; Intensity = intensity; Ambient = ambient;
            FogColor = fogColor; FogStart = fogStart; FogEnd = fogEnd;
        }
    }

    /// <summary>
    /// MAJORS ORBIT — session owner. Put this on one empty GameObject (menu CIS ▸ Majors Orbit ▸ 1. Create Scene).
    /// It owns the single rig, the selection, the travel state machine and the worlds, and builds everything from code.
    /// Flow: orbit selection → portal preview → short fade → world → back to orbit.
    /// </summary>
    public class MOApp : MonoBehaviour
    {
        public static MOApp I { get; private set; }

        public MORig Rig { get; private set; }
        public MOAudio Audio { get; private set; }
        public OrbitSelection Selection { get; private set; }
        public TravelMachine Travel { get; private set; }
        public Observatory Orbit { get; private set; }
        public WorldBase CurrentWorld { get; private set; }
        /// <summary>The transition world between the orbit and a lab (null if it failed to build).</summary>
        public Gateway Gate { get; private set; }
        public MOPost Post { get; private set; }

        static readonly LightProfile OrbitLight = new LightProfile(-Observatory.SunDirection, new Color(1f, 0.95f, 0.88f), 1.55f, new Color(0.035f, 0.045f, 0.075f));

        readonly Dictionary<string, WorldBase> _worlds = new Dictionary<string, WorldBase>();
        /// <summary>The game chosen for each major (index into <see cref="GameCatalog.ForMajor"/>).</summary>
        readonly Dictionary<string, int> _gameChoice = new Dictionary<string, int>();
        public LabyrinthMode LabMode = LabyrinthMode.Quick;
        HubIntro _hubIntro;
        GameObject _creatorPlaque;
        Light _sun;
        LightProfile _light;
        Camera _previewCam;
        RenderTexture _previewRT;
        WorldBase _previewWorld;
        bool _ready, _moving, _android;
        GameObject _intro;

        void Awake()
        {
            I = this;
            _android = Application.platform == RuntimePlatform.Android;
            Selection = new OrbitSelection(MajorCatalog.All.Length, 0);
            Travel = new TravelMachine();
        }

        IEnumerator Start()
        {
            string problem = MajorCatalog.Validate();
            if (problem != null) Debug.LogError("[MajorsOrbit] Catalog problem: " + problem);

            Rig = new GameObject("Rig").AddComponent<MORig>();
            Rig.transform.SetParent(transform, false);
            Audio = gameObject.AddComponent<MOAudio>();
            Post = new GameObject("Post Processing").AddComponent<MOPost>();
            Post.transform.SetParent(transform, false);
            Post.Init(Rig.Cam);
            Post.SetGrade(MOGrade.Orbit);

            var sunGo = new GameObject("Key Light");
            sunGo.transform.SetParent(transform, false);
            _sun = sunGo.AddComponent<Light>();
            _sun.type = LightType.Directional;
            _sun.shadows = LightShadows.None;
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.fog = false;
            RenderSettings.skybox = null;
            ApplyLight(OrbitLight);

            _previewRT = new RenderTexture(_android ? 384 : 640, _android ? 636 : 1060, 16) { name = "Portal preview", antiAliasing = _android ? 1 : 2 };
            var camGo = new GameObject("Portal Preview Camera");
            camGo.transform.SetParent(transform, false);
            _previewCam = camGo.AddComponent<Camera>();
            _previewCam.targetTexture = _previewRT;
            _previewCam.stereoTargetEye = StereoTargetEyeMask.None;
            _previewCam.fieldOfView = 64f;
            _previewCam.nearClipPlane = 0.05f;
            _previewCam.farClipPlane = 60f;
            _previewCam.clearFlags = CameraClearFlags.SolidColor;
            _previewCam.backgroundColor = MOMat.Hex("#03060d");
            _previewCam.cullingMask &= ~((1 << MORig.FadeLayer) | (1 << 31));
            _previewCam.depth = -5f;
            _previewCam.enabled = false;
            RenderPipelineManager.beginCameraRendering += OnBeginCamera;
            RenderPipelineManager.endCameraRendering += OnEndCamera;

            Register(MajorCatalog.NetworkComputing, new GameObject("World Network Computing").AddComponent<NetworkLab>(), new Vector3(400f, 0f, 0f));
            Register(MajorCatalog.CyberSecurity, new GameObject("World Cyber Security").AddComponent<CyberLab>(), new Vector3(-400f, 0f, 0f));
            Register(MajorCatalog.DataScienceAI, new GameObject("World Data Science AI").AddComponent<AILab>(), new Vector3(0f, 0f, -400f));
            Register(MajorCatalog.SoftwareEngineering, new GameObject("World Software Engineering").AddComponent<SoftwareStudio>(), new Vector3(400f, 0f, -400f));
            Register(MajorCatalog.InformationSystems, new GameObject("World Information Systems").AddComponent<OrgCentre>(), new Vector3(-400f, 0f, -400f));
            Register(GameCatalog.Labyrinth, new GameObject("World Cipher Labyrinth").AddComponent<CipherLabyrinth>(), new Vector3(-400f, 0f, 400f), MajorCatalog.CyberSecurity);
            Register(GameCatalog.Partners, new GameObject("World Cipher Partners").AddComponent<CipherPartners>(), new Vector3(400f, 0f, 400f), MajorCatalog.CyberSecurity);
            string games = GameCatalog.Validate();
            if (games != null) Debug.LogError("[MajorsOrbit] Game catalog problem: " + games);
            foreach (var m in MajorCatalog.All) _gameChoice[m.Id] = 0; // the flagship comes first for cybersecurity

            yield return null; // let the rig find out whether a headset is active
            Rig.Place(Vector3.zero, 0f);

            // Startup: a calm dark space with the identity mark while the orbit is really being built.
            _intro = MOFactory.Empty("Intro", transform, new Vector3(0f, 1.62f, 2.4f));
            MOFactory.Quad(_intro.transform, new Vector3(0f, 0.12f, 0f), Vector2.one * 0.62f, MOMat.Glow(Color.white, MOMat.Tex("club")), "Identity");
            MOUI.Label(_intro.transform, new Vector3(0f, -0.3f, 0f), "CIS  ·  SCIENTIFIC CLUB", 0.045f, MOUI.Dim, TextAnchor.MiddleCenter, MOFont.Mono);
            var status = MOUI.Label(_intro.transform, new Vector3(0f, -0.4f, 0f), "Preparing orbit…", 0.04f, MOUI.Faint, TextAnchor.MiddleCenter, MOFont.Body);

            Orbit = new GameObject("Observatory").AddComponent<Observatory>();
            Orbit.transform.SetParent(transform, false);
            Orbit.Init(this, Rig.Cam);
            var build = Orbit.BuildSteps();
            Orbit.gameObject.SetActive(false);
            while (build.MoveNext())
            {
                status.Set("Preparing orbit…  " + Mathf.RoundToInt(Orbit.Progress * 70f) + "%");
                yield return null;
            }

            Gate = new GameObject("Gateway").AddComponent<Gateway>();
            Gate.transform.SetParent(transform, false);
            Gate.transform.localPosition = new Vector3(0f, 0f, 1500f);
            Gate.gameObject.SetActive(false);
            Gate.Init(Rig.Cam);
            var gateBuild = Gate.BuildSteps();
            while (true)
            {
                bool more;
                try { more = gateBuild.MoveNext(); }
                catch (System.Exception e)
                {
                    Debug.LogException(e);
                    Destroy(Gate.gameObject);
                    Gate = null; // travel still works, straight into the lab
                    break;
                }
                if (!more) break;
                status.Set("Preparing orbit…  " + (70 + Mathf.RoundToInt(Gate.Progress * 30f)) + "%");
                yield return null;
            }

            Selection.Changed += OnSelectionChanged;
            Audio.Ambience(MOAmbience.Space);
            Audio.ApplyVolumes();

            // The opening (15–25 s, skippable): staged in the hub around the visitor; the camera is never moved.
            status.Set("");
            _intro.SetActive(false);
            Orbit.gameObject.SetActive(true);
            Orbit.Refresh(true);
            _hubIntro = new GameObject("Hub intro").AddComponent<HubIntro>();
            _hubIntro.transform.SetParent(transform, false);
            yield return _hubIntro.Play(this, false);
            _intro.SetActive(true);
            _intro.transform.localPosition = new Vector3(0f, 0.72f, 2.2f);
            _intro.transform.localScale = Vector3.one * 0.42f;
            BuildCreatorPlaque();
            gameObject.AddComponent<TrailerDirector>().Init(this);
            var spectator = Rig.gameObject.AddComponent<MOSpectator>();
            spectator.Init(Rig);
            Post.EnableOn(spectator.Camera);
            _ready = true;
            ShowPortalFor(Selection.Index);
        }

        /// <summary>A small physical plaque at the hub's edge with the creator credit.</summary>
        void BuildCreatorPlaque()
        {
            _creatorPlaque = MOFactory.Empty("Creator plaque", transform, new Vector3(-1.05f, 0f, 2.75f));
            MOFactory.FaceViewer(_creatorPlaque.transform, Vector3.zero);
            var t = _creatorPlaque.transform;
            MOFactory.Box(t, new Vector3(0f, 0.45f, 0.06f), new Vector3(0.06f, 0.9f, 0.06f), Kit.Steel, "Post");
            var head = MOFactory.Empty("Plate", t, new Vector3(0f, 0.95f, 0f)).transform;
            head.localRotation = Quaternion.Euler(-25f, 0f, 0f);
            MOUI.Card(head, Vector3.zero, new Vector2(0.62f, 0.2f), 0.03f, MOUI.PanelBg, MOMat.Hex("#22d3b0"));
            MOFactory.Quad(head, new Vector3(-0.24f, 0f, MOUI.Z * 2f), Vector2.one * 0.14f, MOMat.Glow(Color.white, MOMat.Tex("club")), "Club emblem");
            MOUI.Label(head, new Vector3(0.05f, 0.03f, MOUI.Z * 2f), "Majors Orbit", 0.034f, MOUI.Dim, TextAnchor.MiddleCenter, MOFont.Mono);
            MOUI.Label(head, new Vector3(0.05f, -0.03f, MOUI.Z * 2f), "Built by Munther Al-Harasi", 0.034f, MOUI.Ink, TextAnchor.MiddleCenter, MOFont.Bold);
        }

        void OnDestroy()
        {
            RenderPipelineManager.beginCameraRendering -= OnBeginCamera;
            RenderPipelineManager.endCameraRendering -= OnEndCamera;
            if (_previewRT != null) _previewRT.Release();
            if (I == this) I = null;
        }

        void Register(string key, WorldBase world, Vector3 position, string majorId = null)
        {
            world.transform.SetParent(transform, false);
            world.transform.localPosition = position;
            world.Setup(this, MajorCatalog.ById(majorId ?? key));
            world.gameObject.SetActive(false);
            _worlds[key] = world;
        }

        // ------------------------------------------------------------------------------------------------- games

        /// <summary>The game currently chosen for a major.</summary>
        public GameDefinition GameFor(MajorDefinition major)
        {
            var list = GameCatalog.ForMajor(major.Id);
            int i;
            if (!_gameChoice.TryGetValue(major.Id, out i) || i < 0 || i >= list.Count) i = 0;
            return list[i];
        }

        public GameDefinition CurrentGame { get { return GameFor(MajorCatalog.All[Selection.Index]); } }

        /// <summary>Chooses a game for the selected major; the portal follows.</summary>
        public void SelectGame(int index)
        {
            if (!CanChangeSelection) return;
            var major = MajorCatalog.All[Selection.Index];
            var list = GameCatalog.ForMajor(major.Id);
            if (index < 0 || index >= list.Count) return;
            int current;
            _gameChoice.TryGetValue(major.Id, out current);
            if (current == index) return;
            _gameChoice[major.Id] = index;
            Audio.Click();
            Orbit.Refresh();
            ShowPortalFor(Selection.Index);
        }

        public void SetLabMode(LabyrinthMode mode)
        {
            LabMode = mode;
            CipherLabyrinth.NextMode = mode;
            Audio.Click();
            Orbit.Refresh();
        }

        // ------------------------------------------------------------------------------------------------ lighting

        void ApplyLight(LightProfile p)
        {
            _light = p;
            SetLight(p);
        }

        void SetLight(LightProfile p)
        {
            _sun.transform.rotation = Quaternion.LookRotation(p.Direction.normalized);
            _sun.color = p.Color;
            _sun.intensity = p.Intensity;
            RenderSettings.ambientLight = p.Ambient;
            RenderSettings.fog = p.FogEnd > 0f;
            if (p.FogEnd > 0f)
            {
                RenderSettings.fogMode = FogMode.Linear;
                RenderSettings.fogColor = p.FogColor;
                RenderSettings.fogStartDistance = p.FogStart;
                RenderSettings.fogEndDistance = p.FogEnd;
            }
        }

        // The portal's preview camera looks into a world that has its own lighting.
        void OnBeginCamera(ScriptableRenderContext context, Camera cam)
        {
            if (cam == _previewCam && _previewWorld != null) SetLight(_previewWorld.Lighting);
        }

        void OnEndCamera(ScriptableRenderContext context, Camera cam)
        {
            if (cam == _previewCam) SetLight(_light);
        }

        // --------------------------------------------------------------------------------------------- selection

        bool CanChangeSelection
        {
            get
            {
                var s = Travel.State;
                return _ready && (s == TravelState.OrbitIdle || s == TravelState.PreviewPreparing || s == TravelState.PreviewReady || s == TravelState.Failed);
            }
        }

        public void SelectMajor(int index)
        {
            if (!CanChangeSelection) return;
            Selection.Select(index); // selecting the current major does nothing at all
        }

        public void StepMajor(int direction)
        {
            if (!CanChangeSelection) return;
            if (direction > 0) Selection.Next(); else Selection.Previous();
        }

        void OnSelectionChanged(int index)
        {
            Audio.Click();
            Orbit.Refresh();
            ShowPortalFor(index);
        }

        /// <summary>Points the portal at the selected major. The latest selection always wins.</summary>
        void ShowPortalFor(int index)
        {
            var major = MajorCatalog.All[index];
            var game = GameFor(major);
            Orbit.Portal.SetGame(game);
            WorldBase world;
            if (!major.HasInterior || !_worlds.TryGetValue(game.WorldKey, out world))
            {
                Travel.Cancel();
                SetPreviewWorld(null);
                Orbit.Portal.ShowDormant(major, index);
                Orbit.RefreshExplore();
                return;
            }
            int token = Travel.BeginPreview(game.WorldKey);
            if (token < 0) return;
            SetPreviewWorld(null);
            Orbit.Portal.ShowPreparing(major, index, world.Built ? 1f : world.Progress);
            Orbit.RefreshExplore();
            StartCoroutine(PreparePreview(token, major, index, world));
        }

        public void RetryPreview()
        {
            if (Travel.State != TravelState.Failed) return;
            Audio.Click();
            ShowPortalFor(Selection.Index);
        }

        IEnumerator PreparePreview(int token, MajorDefinition major, int index, WorldBase world)
        {
            while (world.Building) yield return null; // another request is already building this world
            if (!world.Built)
            {
                world.Building = true;
                world.gameObject.SetActive(true);
                var steps = world.BuildSteps();
                string error = null;
                while (true)
                {
                    bool more;
                    try { more = steps.MoveNext(); }
                    catch (System.Exception e)
                    {
                        Debug.LogException(e);
                        error = e.Message;
                        break;
                    }
                    if (!more) break;
                    if (Travel.IsCurrent(token)) Orbit.Portal.ShowPreparing(major, index, world.Progress);
                    yield return null;
                }
                world.Building = false;
                if (error != null)
                {
                    world.ClearForRetry();
                    world.gameObject.SetActive(false);
                    if (Travel.Fail(token, error))
                    {
                        Orbit.Portal.ShowFailed(major, index, "Something in " + major.WorldName + " did not load.");
                        Orbit.RefreshExplore();
                        Audio.Bad();
                    }
                    yield break;
                }
                world.Built = true;
                world.gameObject.SetActive(false);
            }
            if (!Travel.IsCurrent(token)) yield break; // the visitor has already chosen something else
            SetPreviewWorld(world);
            yield return null; // one frame so the preview holds a real picture before it is shown
            if (!Travel.PreviewReady(token)) { if (_previewWorld == world) SetPreviewWorld(null); yield break; }
            Orbit.Portal.ShowReady(major, index, _previewRT);
            Orbit.RefreshExplore();
        }

        /// <summary>Only the active destination is ever rendered into the portal.</summary>
        void SetPreviewWorld(WorldBase world)
        {
            if (_previewWorld != null && _previewWorld != world && _previewWorld != CurrentWorld) _previewWorld.gameObject.SetActive(false);
            _previewWorld = world;
            if (world != null)
            {
                world.gameObject.SetActive(true);
                PlacePreviewCamera();
            }
            _previewCam.enabled = world != null;
        }

        void PlacePreviewCamera()
        {
            var rot = Quaternion.Euler(4f, _previewWorld.PreviewYaw, 0f);
            var pos = _previewWorld.transform.TransformPoint(_previewWorld.PreviewLocal);
            // the view shifts a little with the visitor's head, like looking through a window
            var head = Orbit.Portal.transform.InverseTransformPoint(Rig.HeadPosition);
            var shift = Vector3.ClampMagnitude(new Vector3(head.x, head.y - 1.6f, 0f) * 0.45f, 0.5f);
            _previewCam.transform.SetPositionAndRotation(pos + rot * shift, rot);
        }

        void LateUpdate()
        {
            if (_previewWorld == null || CurrentWorld != null || Orbit == null || Orbit.Portal == null) return;
            PlacePreviewCamera();
            // a standalone headset renders the preview every third frame; a PC renders it every frame
            _previewCam.enabled = !_android || Time.frameCount % 3 == 0;
        }

        // ------------------------------------------------------------------------------------------------- travel

        public void EnterSelected()
        {
            CipherLabyrinth.NextMode = LabMode;
            int token = Travel.BeginTravel(); // refuses unless the preview is ready, so a double press cannot start twice
            if (token < 0) return;
            StartCoroutine(TravelIn(token, _previewWorld));
        }

        IEnumerator TravelIn(int token, WorldBase world)
        {
            Audio.Whoosh();
            Orbit.Withdraw();
            yield return Orbit.Portal.Emphasis();
            yield return Rig.FadeTo(1f, MOTween.Fade);

            if (world == null || !Travel.Arriving(token))
            {
                Orbit.Restore();
                yield return Rig.FadeTo(0f, MOTween.Fade);
                yield break;
            }
            SetPreviewWorld(null);
            Orbit.gameObject.SetActive(false);
            if (_intro != null) _intro.SetActive(false);

            // The gateway: a sky platform with the great gate at the end of the runway. The visitor moves toward it
            // in short blink steps (never a moving camera); a trigger press goes straight in.
            if (Gate != null && Gate.Built)
            {
                Gate.gameObject.SetActive(true);
                Gate.SetDestination(world.Major, MajorCatalog.IndexOf(world.Major.Id));
                ApplyLight(Gate.Lighting);
                Post.SetGrade(MOGrade.Gateway);
                Audio.Ambience(MOAmbience.Wind);
                Rig.Place(Gate.StartPoint, Gate.transform.eulerAngles.y);
                yield return null;
                StartCoroutine(AdaptExposure(1.6f, 2.4f)); // stepping out into bright daylight
                yield return Rig.FadeTo(0f, 0.5f);
                yield return Gate.Crossing(this);
                yield return Rig.FadeTo(1f, 0.3f);
                Gate.gameObject.SetActive(false);
            }

            world.gameObject.SetActive(true);
            CurrentWorld = world;
            ApplyLight(world.Lighting);
            Post.SetGrade(world.Grade);
            Audio.Ambience(MOAmbience.Lab);
            Rig.Place(world.transform.TransformPoint(world.ArrivalLocal), world.ArrivalYaw);
            world.OnEnter();
            Travel.Arrived(token);
            Darken(world);
            yield return null;
            StartCoroutine(PowerUp(world));
            yield return Rig.FadeTo(0f, MOTween.Fade);
        }

        // ------------------------------------------------------------------------------------- cinematic arrival

        /// <summary>The room starts dark: every light off, ambient low, exposure down.</summary>
        void Darken(WorldBase world)
        {
            if (MOTween.ReducedMotion) return;
            var lights = world.Lights;
            for (int i = 0; i < lights.Count; i++) lights[i].intensity = 0f;
            _sun.intensity = _light.Intensity * 0.1f;
            RenderSettings.ambientLight = _light.Ambient * 0.25f;
            Post.ExposureOffset = -2.2f;
        }

        /// <summary>
        /// The room powers up: lights come on one after another from the visitor outward (with a short flicker),
        /// ambient light and exposure rise, a low hum swells. The camera is never moved.
        /// </summary>
        IEnumerator PowerUp(WorldBase world)
        {
            if (MOTween.ReducedMotion)
            {
                world.RestoreLights();
                yield break;
            }
            var lights = world.Lights;
            var bases = world.LightBase;
            Audio.PowerUp();
            const float total = 2.8f;
            float t = 0f;
            while (t < total && CurrentWorld == world)
            {
                t += Time.deltaTime;
                for (int i = 0; i < lights.Count; i++)
                {
                    float k = (t - 0.25f - i * 0.16f) / 0.45f;
                    float level;
                    if (k <= 0f) level = 0f;
                    else if (k >= 1f) level = 1f;
                    else if (k < 0.45f) level = Random.value > 0.45f ? 0.85f : 0.08f; // the flicker of a lamp starting
                    else level = Mathf.SmoothStep(0.6f, 1f, (k - 0.45f) / 0.55f);
                    lights[i].intensity = bases[i] * level;
                }
                float e = MOTween.Ease(MOEase.Out, t / total);
                _sun.intensity = _light.Intensity * Mathf.Lerp(0.1f, 1f, e);
                RenderSettings.ambientLight = _light.Ambient * Mathf.Lerp(0.25f, 1f, e);
                Post.ExposureOffset = Mathf.Lerp(-2.2f, 0f, e);
                yield return null;
            }
            world.RestoreLights();
            if (CurrentWorld == world) SetLight(_light);
            Post.ExposureOffset = 0f;
        }

        IEnumerator AdaptExposure(float from, float seconds)
        {
            if (MOTween.ReducedMotion) { Post.ExposureOffset = 0f; yield break; }
            float t = 0f;
            while (t < seconds)
            {
                t += Time.deltaTime;
                Post.ExposureOffset = Mathf.Lerp(from, 0f, MOTween.Ease(MOEase.Out, t / seconds));
                yield return null;
            }
            Post.ExposureOffset = 0f;
        }

        public void ReturnToOrbit()
        {
            int token = Travel.BeginReturn();
            if (token < 0) return;
            StartCoroutine(TravelBack(token));
        }

        IEnumerator TravelBack(int token)
        {
            Audio.Whoosh();
            yield return Rig.FadeTo(1f, MOTween.Fade);
            var world = CurrentWorld;
            if (world != null)
            {
                world.OnExit();
                world.gameObject.SetActive(false);
            }
            CurrentWorld = null;
            _previewWorld = null;
            Rig.Locomotion = true;
            Rig.Typing = false;
            Orbit.gameObject.SetActive(true);
            if (_intro != null) _intro.SetActive(true);
            Orbit.Restore();
            ApplyLight(OrbitLight);
            Post.SetGrade(MOGrade.Orbit);
            Post.ExposureOffset = 0f;
            Audio.Ambience(MOAmbience.Space);
            Rig.Place(Vector3.zero, 0f);
            Travel.Returned(token);
            Orbit.Refresh(true);
            ShowPortalFor(Selection.Index); // the selected major is kept; its portal comes back
            yield return null;
            yield return Rig.FadeTo(0f, MOTween.Fade);
        }

        /// <summary>Comfort move inside a world: a very short fade, then the visitor stands at the new spot.</summary>
        public void MoveVisitor(Vector3 worldPosition, float yaw)
        {
            if (_moving || CurrentWorld == null) return;
            StartCoroutine(MoveRoutine(worldPosition, yaw));
        }

        IEnumerator MoveRoutine(Vector3 worldPosition, float yaw)
        {
            _moving = true;
            Audio.Tick();
            yield return Rig.FadeTo(1f, 0.12f);
            Rig.Place(worldPosition, yaw);
            yield return Rig.FadeTo(0f, 0.16f);
            _moving = false;
        }

        // ----------------------------------------------------------------------------------------------- settings

        public void Recenter()
        {
            Audio.Click();
            Rig.Recenter();
        }

        public void ToggleMotion()
        {
            MOTween.ReducedMotion = !MOTween.ReducedMotion;
            Audio.Click();
            Orbit.RefreshSettings();
        }

        public void ToggleSound()
        {
            Audio.Muted = !Audio.Muted;
            Audio.Click();
            Orbit.RefreshSettings();
        }

        /// <summary>How many of a game's missions are done (0, 0 when its world has not been opened, or it has none).</summary>
        public void GameProgress(GameDefinition game, out int done, out int total)
        {
            done = 0; total = 0;
            WorldBase w;
            if (game == null || !_worlds.TryGetValue(game.WorldKey, out w) || !w.Built) return;
            done = w.Missions.Done;
            total = w.Missions.Total;
        }

        // ------------------------------------------------------------------------------------------ capture

        /// <summary>For the trailer director: the world registered under a key (built on demand).</summary>
        public WorldBase WorldByKey(string key)
        {
            WorldBase w;
            return _worlds.TryGetValue(key, out w) ? w : null;
        }

        /// <summary>Builds a world if needed (used by the trailer director; gameplay builds through the portal).</summary>
        public IEnumerator EnsureBuilt(WorldBase world)
        {
            while (world.Building) yield return null;
            if (world.Built) yield break;
            world.Building = true;
            world.gameObject.SetActive(true);
            var steps = world.BuildSteps();
            while (steps.MoveNext()) yield return null;
            world.Building = false;
            world.Built = true;
        }

        /// <summary>Shows one place for a capture camera: its lighting and grade, the others hidden.</summary>
        public void ShowForCapture(WorldBase world)
        {
            foreach (var w in _worlds.Values) if (w != world && w != CurrentWorld) w.gameObject.SetActive(false);
            if (Gate != null) Gate.gameObject.SetActive(false);
            if (world == null)
            {
                Orbit.gameObject.SetActive(true);
                ApplyLight(OrbitLight);
                Post.SetGrade(MOGrade.Orbit);
                return;
            }
            Orbit.gameObject.SetActive(false);
            world.gameObject.SetActive(true);
            world.RestoreLights();
            ApplyLight(world.Lighting);
            Post.SetGrade(world.Grade);
        }

        // ------------------------------------------------------------------------------------- language, intro

        public void ToggleLanguage()
        {
            Loc.Lang = Loc.Arabic ? Language.English : Language.Arabic;
            MOSettings.Save();
            Audio.Click();
            Orbit.RebuildText();
            ShowPortalFor(Selection.Index);
        }

        /// <summary>Plays the opening again from the hub (Replay Intro).</summary>
        public void ReplayIntro()
        {
            if (Travel.State == TravelState.Transitioning || Travel.State == TravelState.InWorld || _hubIntro == null) return;
            Audio.Click();
            StartCoroutine(_hubIntro.Play(this, true));
        }

        /// <summary>For the next visitor: every mission in every world back to its start, and the first major selected.</summary>
        public void ResetSession()
        {
            foreach (var w in _worlds.Values)
                if (w.Built) w.ResetMissions();
            foreach (var m in MajorCatalog.All) _gameChoice[m.Id] = 0;
            LabMode = LabyrinthMode.Quick;
            CipherLabyrinth.NextMode = LabyrinthMode.Quick;
            if (Travel.State == TravelState.OrbitIdle || Travel.State == TravelState.PreviewReady || Travel.State == TravelState.PreviewPreparing || Travel.State == TravelState.Failed)
            {
                if (!Selection.Select(0) && Orbit != null) Orbit.Refresh();
            }
        }

        void Update()
        {
            var kb = UnityEngine.InputSystem.Keyboard.current;
            if (kb != null && kb.f5Key.wasPressedThisFrame && Rig != null && !Rig.Typing) ResetSession();
        }
    }
}
