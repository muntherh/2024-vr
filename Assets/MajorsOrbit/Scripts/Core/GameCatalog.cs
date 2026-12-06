using System.Collections.Generic;

namespace CIS.MajorsOrbit
{
    public enum Players { Solo, TwoPerson }

    /// <summary>One playable game in the Discovery Hub: what the portal shows before the visitor enters.</summary>
    public sealed class GameDefinition
    {
        public string Id, Title, TitleAr, MajorId, Location, LocationAr;
        /// <summary>The world it is played in (existing worlds use their major's id).</summary>
        public string WorldKey;
        /// <summary>Design targets, to be checked in playtests.</summary>
        public string Minutes, MinutesFull;
        public int Difficulty; // 1 easy, 2 medium, 3 harder
        public Players Players;
        public string Objective, ObjectiveAr;
        public bool HasModes, Flagship;
    }

    public static class GameCatalog
    {
        public const string Labyrinth = "cipher-labyrinth", Partners = "cipher-partners";

        public static readonly GameDefinition[] All =
        {
            new GameDefinition
            {
                Id = Labyrinth, Title = "The Cipher Labyrinth", TitleAr = "متاهة الشفرة", MajorId = MajorCatalog.CyberSecurity,
                Location = "Corrupted research facility", LocationAr = "منشأة أبحاث مخترقة", WorldKey = Labyrinth,
                Minutes = "6–10", MinutesFull = "15–20", Difficulty = 2, Players = Players.Solo, HasModes = true, Flagship = true,
                Objective = "Solve six security challenges, recover the letters, decode the terminal, then fight your way out.",
                ObjectiveAr = "حلّ ستة تحديات أمنية، واجمع الحروف، وافكّ شفرة المحطة، ثم قاتل لتخرج من المتاهة.",
            },
            new GameDefinition
            {
                Id = Partners, Title = "Cipher Partners", TitleAr = "شركاء الشفرة", MajorId = MajorCatalog.CyberSecurity,
                Location = "Vault room", LocationAr = "غرفة الخزنة", WorldKey = Partners,
                Minutes = "5–8", Difficulty = 2, Players = Players.TwoPerson,
                Objective = "Open the vault together: the headset player describes what they see, the partner holds the printed codebook.",
                ObjectiveAr = "افتحا الخزنة معًا: لابس النظارة يصف ما يراه، وشريكه يحمل كتيّب الرموز المطبوع.",
            },
            new GameDefinition
            {
                Id = "security-lab", Title = "Security Lab", TitleAr = "مختبر الأمن", MajorId = MajorCatalog.CyberSecurity,
                Location = "Security operations room", LocationAr = "غرفة العمليات الأمنية", WorldKey = MajorCatalog.CyberSecurity,
                Minutes = "6–10", Difficulty = 1, Players = Players.Solo,
                Objective = "Investigate phishing, set least-privilege access, and contain an incident.",
                ObjectiveAr = "حقّق في رسائل التصيّد، وامنح أقل الصلاحيات، واحتوِ حادثة أمنية.",
            },
            new GameDefinition
            {
                Id = "packet-runner", Title = "Packet Runner", TitleAr = "مسار الحزم", MajorId = MajorCatalog.NetworkComputing,
                Location = "Network Lab", LocationAr = "مختبر الشبكات", WorldKey = MajorCatalog.NetworkComputing,
                Minutes = "4–8", Difficulty = 1, Players = Players.Solo,
                Objective = "Cable devices, join two networks through a router, and repair a broken path until the packet arrives.",
                ObjectiveAr = "وصّل الأجهزة، واربط شبكتين عبر الموجّه، وأصلح المسار المعطّل حتى تصل الحزمة.",
            },
            new GameDefinition
            {
                Id = "debug-reactor", Title = "Debug Reactor", TitleAr = "مفاعل التصحيح", MajorId = MajorCatalog.SoftwareEngineering,
                Location = "Software Studio", LocationAr = "استوديو البرمجيات", WorldKey = MajorCatalog.SoftwareEngineering,
                Minutes = "4–7", Difficulty = 2, Players = Players.Solo,
                Objective = "Build and fix programs from instruction blocks: a door feature, an off-by-one bug, and the reactor start-up sequence.",
                ObjectiveAr = "ابنِ برامج من مكعبات التعليمات وأصلحها: ميزة باب، وخطأ حدّي، وتسلسل تشغيل المفاعل.",
            },
            new GameDefinition
            {
                Id = "signal-classifier", Title = "Signal Classifier", TitleAr = "مصنّف الإشارات", MajorId = MajorCatalog.DataScienceAI,
                Location = "AI Lab", LocationAr = "مختبر الذكاء الاصطناعي", WorldKey = MajorCatalog.DataScienceAI,
                Minutes = "4–8", Difficulty = 2, Players = Players.Solo,
                Objective = "Label examples, train a small real classifier, test it on unseen examples, and fix bad data.",
                ObjectiveAr = "صنّف الأمثلة، ودرّب مصنّفًا صغيرًا حقيقيًا، واختبره على أمثلة جديدة، وأصلح البيانات الخاطئة.",
            },
            new GameDefinition
            {
                Id = "operations-control", Title = "Operations Control", TitleAr = "مركز العمليات", MajorId = MajorCatalog.InformationSystems,
                Location = "University loan centre", LocationAr = "مركز إعارة المعدات", WorldKey = MajorCatalog.InformationSystems,
                Minutes = "4–6", Difficulty = 1, Players = Players.Solo,
                Objective = "Fix a broken request workflow, repair inconsistent records, and choose the report that answers a real decision.",
                ObjectiveAr = "أصلح سير الطلبات، وصحّح السجلات المتعارضة، واختر التقرير الذي يجيب عن قرار حقيقي.",
            },
        };

        public static GameDefinition ById(string id)
        {
            foreach (var g in All) if (g.Id == id) return g;
            return null;
        }

        public static List<GameDefinition> ForMajor(string majorId)
        {
            var list = new List<GameDefinition>();
            foreach (var g in All) if (g.MajorId == majorId) list.Add(g);
            return list;
        }

        public static string Validate()
        {
            var ids = new HashSet<string>();
            foreach (var g in All)
            {
                if (!ids.Add(g.Id)) return "Duplicate game id " + g.Id;
                if (MajorCatalog.ById(g.MajorId) == null) return "Unknown major for " + g.Id;
                if (string.IsNullOrEmpty(g.Title) || string.IsNullOrEmpty(g.TitleAr) || string.IsNullOrEmpty(g.Objective) || string.IsNullOrEmpty(g.ObjectiveAr)) return "Missing text for " + g.Id;
            }
            foreach (var m in MajorCatalog.All)
                if (ForMajor(m.Id).Count == 0) return "No game for " + m.Id;
            return null;
        }
    }

    public enum Language { English, Arabic }

    /// <summary>
    /// Menu text in English and Arabic (hub, settings, credits, results headings). Game content inside the worlds is
    /// English. Arabic strings are stored in logical order and shaped for display by <see cref="ArabicShaper"/>.
    /// </summary>
    public static class Loc
    {
        public static Language Lang = Language.English;
        public static bool Arabic { get { return Lang == Language.Arabic; } }

        static readonly Dictionary<string, string[]> Table = new Dictionary<string, string[]>
        {
            { "hub.title", new[] { "MAJORS ORBIT", "مدار التخصصات" } },
            { "hub.subtitle", new[] { "The Cipher Protocol", "بروتوكول الشفرة" } },
            { "hub.line", new[] { "Five worlds. Find your future.", "خمسة عوالم. اكتشف مستقبلك." } },
            { "tab.games", new[] { "Games", "الألعاب" } },
            { "tab.overview", new[] { "Overview", "نظرة عامة" } },
            { "tab.learn", new[] { "What You'll Learn", "ماذا ستتعلم" } },
            { "tab.careers", new[] { "Career Paths", "المسارات المهنية" } },
            { "game.enter", new[] { "Enter", "ادخل" } },
            { "game.preparing", new[] { "Preparing…", "جارٍ التحضير…" } },
            { "game.unavailable", new[] { "World unavailable", "العالم غير متاح" } },
            { "game.minutes", new[] { "min", "دقيقة" } },
            { "game.solo", new[] { "Single player", "لاعب واحد" } },
            { "game.two", new[] { "Two people (solo option)", "شخصان (مع خيار فردي)" } },
            { "game.diff1", new[] { "Easy", "سهل" } },
            { "game.diff2", new[] { "Medium", "متوسط" } },
            { "game.diff3", new[] { "Harder", "أصعب" } },
            { "game.quick", new[] { "Quick Play", "لعب سريع" } },
            { "game.full", new[] { "Full Adventure", "المغامرة الكاملة" } },
            { "game.location", new[] { "Where", "المكان" } },
            { "game.time", new[] { "Time", "المدة" } },
            { "game.level", new[] { "Level", "المستوى" } },
            { "game.mode", new[] { "Players", "اللاعبون" } },
            { "game.flagship", new[] { "FLAGSHIP", "اللعبة الرئيسية" } },
            { "menu.settings", new[] { "Settings", "الإعدادات" } },
            { "menu.credits", new[] { "Credits", "الشكر" } },
            { "menu.intro", new[] { "Replay Intro", "إعادة المقدمة" } },
            { "menu.tutorial", new[] { "How to Play", "طريقة اللعب" } },
            { "menu.reset", new[] { "New Visitor", "زائر جديد" } },
            { "menu.language", new[] { "العربية", "English" } },
            { "menu.recenter", new[] { "Recenter", "إعادة التمركز" } },
            { "menu.back", new[] { "Back", "رجوع" } },
            { "set.locomotion", new[] { "Movement", "الحركة" } },
            { "set.teleport", new[] { "Teleport", "انتقال فوري" } },
            { "set.smooth", new[] { "Teleport + smooth", "انتقال + حركة سلسة" } },
            { "set.vignette", new[] { "Comfort vignette", "تعتيم الأطراف للراحة" } },
            { "set.stance", new[] { "Stance", "الوضعية" } },
            { "set.standing", new[] { "Standing", "واقف" } },
            { "set.seated", new[] { "Seated", "جالس" } },
            { "set.hand", new[] { "Main hand", "اليد الرئيسية" } },
            { "set.right", new[] { "Right", "اليمنى" } },
            { "set.left", new[] { "Left", "اليسرى" } },
            { "set.subtitles", new[] { "Subtitles", "الترجمة النصية" } },
            { "set.music", new[] { "Music", "الموسيقى" } },
            { "set.effects", new[] { "Effects", "المؤثرات" } },
            { "set.ambience", new[] { "Ambience", "الأجواء" } },
            { "set.motion", new[] { "Motion", "الحركة البصرية" } },
            { "set.intensity", new[] { "Combat intensity", "شدة القتال" } },
            { "set.on", new[] { "On", "تشغيل" } },
            { "set.off", new[] { "Off", "إيقاف" } },
            { "set.full", new[] { "Full", "كاملة" } },
            { "set.reduced", new[] { "Reduced", "مخفّفة" } },
            { "set.normal", new[] { "Normal", "عادية" } },
            { "set.height", new[] { "Height", "الارتفاع" } },
            { "credits.title", new[] { "Credits", "الشكر" } },
            { "credits.built", new[] { "Built by Munther Al-Harasi", "Built by Munther Al-Harasi" } },
            { "credits.club", new[] { "CIS · Scientific Club, UTAS Muscat", "جماعة CIS · النادي العلمي، جامعة التقنية بمسقط" } },
            { "credits.fonts", new[] { "Fonts: Inter, Montserrat, JetBrains Mono, IBM Plex Sans Arabic (SIL Open Font License)", "الخطوط: Inter و Montserrat و JetBrains Mono و IBM Plex Sans Arabic (رخصة SIL المفتوحة)" } },
            { "credits.art", new[] { "Textures, sound and models generated from code for this project.", "الخامات والأصوات والمجسّمات مولّدة برمجيًا لهذا المشروع." } },
            { "tutorial.body", new[] {
                "Point with the laser and press the trigger (or pinch thumb and index finger) to select.\nPoint at the floor and select to teleport. Thumbstick left or right turns.\nIn the labyrinth, select the energy pistol to hold it; the trigger of that hand fires. Grip puts it away.",
                "وجّه الليزر واضغط الزناد (أو اقرص بالإبهام والسبابة) للاختيار.\nوجّه إلى الأرض واختر للانتقال. حرّك العصا يمينًا أو يسارًا للالتفات.\nفي المتاهة: اختر مسدس الطاقة لتمسكه، وزناد تلك اليد يطلق. زر القبضة يعيده إلى مكانه." } },
            { "intro.skip", new[] { "Select to skip", "اختر للتخطي" } },
            { "intro.enter", new[] { "Choose a world to begin", "اختر عالمًا لتبدأ" } },
        };

        public static string T(string key)
        {
            string[] v;
            if (!Table.TryGetValue(key, out v)) return key;
            return v[Arabic ? 1 : 0];
        }

        public static string Title(GameDefinition g) { return Arabic ? g.TitleAr : g.Title; }
        public static string Objective(GameDefinition g) { return Arabic ? g.ObjectiveAr : g.Objective; }
        public static string Location(GameDefinition g) { return Arabic ? g.LocationAr : g.Location; }
        public static string Title(MajorDefinition m) { return Arabic ? m.TitleAr : m.Title; }

        /// <summary>All keys that have no Arabic text (for tests).</summary>
        public static List<string> Missing()
        {
            var list = new List<string>();
            foreach (var pair in Table) if (pair.Value.Length < 2 || string.IsNullOrEmpty(pair.Value[1])) list.Add(pair.Key);
            return list;
        }
    }
}
