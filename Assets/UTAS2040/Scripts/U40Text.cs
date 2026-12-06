using System.Collections.Generic;

namespace CIS.UTAS2040
{
    /// <summary>One caption: an Arabic line (shown large) and its English line (shown small under it).</summary>
    public struct U40Line
    {
        public string Id, Ar, En;
        public U40Line(string id, string ar, string en) { Id = id; Ar = ar; En = en; }
    }

    /// <summary>
    /// Every word the visitor reads, in one place, Arabic first. A narration clip named vo_&lt;id&gt; in
    /// Resources/UTAS2040/Audio plays with its caption when it exists (record them with any Arabic voice).
    /// Everything shown about 2040 is a student vision, not an official plan; the experience says so on screen.
    /// </summary>
    public static class U40Text
    {
        public static readonly Dictionary<string, U40Line> Lines = new Dictionary<string, U40Line>();

        static void L(string id, string ar, string en) { Lines[id] = new U40Line(id, ar, en); }

        static U40Text()
        {
            L("title", "تلفريك ٢٠٤٠", "SKY RAIL 2040");
            L("subtitle", "جامعة التقنية والعلوم التطبيقية في رؤية عُمان ٢٠٤٠", "UTAS in Oman Vision 2040");
            L("disclaimer", "تصوّر طلابي من النادي العلمي — ليس مخططًا رسميًا", "A student vision by the Scientific Club, not an official plan");
            L("press", "اضغط «ابدأ الرحلة»", "Press Start");
            L("start", "ابدأ الرحلة", "Start");
            L("again", "رحلة جديدة", "New ride");
            L("loading", "نجهّز الرحلة…", "Preparing the ride…");

            L("welcome", "أهلًا بك في جامعة التقنية والعلوم التطبيقية — مسقط", "Welcome to UTAS Muscat");
            L("past", "رحلتنا تبدأ من الماضي: قلاع عُمان وحصونها", "Our ride starts in the past: the forts of Oman");
            L("falaj", "حارات من الطين، ونخيل يرويه الفلج… هكذا عاش أجدادنا", "Mud-brick quarters and palms watered by the falaj: how our grandparents lived");
            L("recent", "ثم سنواتنا القريبة: صروح نعرفها ونزورها اليوم", "Then recent years: landmarks we know and visit today");
            L("today", "هذه جامعتنا اليوم، في ٢٠٢٦", "This is our university today, in 2026");
            L("us", "نحن طلاب تقنية المعلومات في النادي العلمي… وهكذا نتخيّلها في ٢٠٤٠", "We are the IT students of the Scientific Club, and this is how we imagine it in 2040");
            L("jump", "نفس الجامعة… بعد أربعة عشر عامًا", "The same university, fourteen years later");
            L("campus", "حرم ذكي يعمل بالشمس، ويتعلّم فيه الطلاب مع الذكاء الاصطناعي", "A smart campus powered by the sun, where students learn alongside AI");
            L("point", "أشر إلى أي مبنى واضغط لترى توأمه الرقمي", "Point at a building and press to see its digital twin");
            L("city", "٢٠٤٠ كما ترسمها المخططات: مدينة السلطان هيثم… والخدمة تصلك في دقيقة", "2040 as the plans draw it: Sultan Haitham City, a service in a minute");
            L("service", "طلب ترخيص… تمّت الموافقة في ٥٨ ثانية", "A licence request, approved in 58 seconds");
            L("museum", "متحف عُمان عبر الزمان: يحكي قصة عُمان من أول الزمان", "Oman Across Ages Museum tells the story of Oman from the beginning");
            L("energy", "طاقة نظيفة: الشمس والرياح والهيدروجين الأخضر", "Clean energy: sun, wind and green hydrogen");
            L("portal", "بوابة إلى الدقم: موانئ وصناعة… وانطلاق إلى الفضاء", "A gateway to Duqm: ports, industry and a launch to space");
            L("people", "ومهما تطوّرت التقنية… يبقى الإنسان في قلبها", "However far technology goes, people stay at its heart");
            L("builders", "طلاب اليوم هم من يبنون عُمان ٢٠٤٠", "Today's students are the ones who build Oman 2040");
            L("summit", "قمة الرحلة… انظر إلى مسقط", "The summit. Look at Muscat");
            L("dream", "هذه جامعتنا كما نحلم بها", "This is our university as we dream it");
            L("path", "والطريق يبدأ من تخصصك اليوم", "And the road starts with your major today");
            L("thanks", "شكرًا لزيارتك — النادي العلمي CIS", "Thank you for visiting — CIS Scientific Club");

            // the four themes of Oman Vision 2040 (shown on the cabin dashboard as the ride passes each one)
            L("p.people", "الإنسان والمجتمع", "People & Society");
            L("p.economy", "الاقتصاد والتنمية", "Economy & Development");
            L("p.gov", "الحوكمة والأداء المؤسسي", "Governance & Performance");
            L("p.env", "بيئة مستدامة", "Sustainable Environment");

            // campus 2040 buildings (digital twins)
            L("b.ai", "مختبر الذكاء الاصطناعي", "AI Lab");
            L("b.ai.d", "نماذج يدرّبها الطلاب لخدمة الصحة والتعليم", "Models trained by students for health and education");
            L("b.cyber", "مركز الأمن السيبراني", "Cybersecurity Centre");
            L("b.cyber.d", "مركز عمليات يحمي شبكات الوطن على مدار الساعة", "An operations centre protecting national networks around the clock");
            L("b.robot", "مختبر الروبوتات والدرونات", "Robotics & Drones Lab");
            L("b.robot.d", "روبوتات للتوصيل والإنقاذ يصممها الطلاب", "Delivery and rescue robots designed by students");
            L("b.data", "مركز البيانات الأخضر", "Green Data Centre");
            L("b.data.d", "حوسبة سحابية تعمل بالطاقة الشمسية", "Cloud computing powered by the sun");
            L("b.startup", "حاضنة الشركات الناشئة", "Startup Hub");
            L("b.startup.d", "مشاريع تخرّج تتحوّل إلى شركات تقنية عُمانية", "Graduation projects that become Omani tech companies");

            // city landmarks
            L("c.city", "مدينة السلطان هيثم ٢٠٤٠", "Sultan Haitham City 2040 — a student vision");
            L("c.hospital", "المستشفى المرجعي", "Referral Hospital");
            L("c.gov", "مركز الخدمات الحكومية", "Government Service Centre");
            L("c.home", "بيت مواطن", "A citizen's home");
            L("c.visitor", "مركز معلومات الزوار", "Visitor Information Centre");
            L("c.mall", "المركز التجاري", "Commercial Centre");
            L("c.care", "مركز الرعاية المتخصصة", "Specialised Care Centre");
            L("c.mobility", "مركز التنقل الذكي", "Smart Mobility Hub");
            L("c.innov", "مركز الابتكار", "Innovation Centre");
            L("c.green", "جناح الاستدامة", "Sustainability Pavilion");
            L("museum.name", "متحف عُمان عبر الزمان", "Oman Across Ages Museum");
            L("h.fort", "قلاع وحصون عُمان", "Forts of Oman (inspired by Nizwa and Jabreen)");
            L("h.village", "الحارات القديمة والأفلاج", "Old quarters and the aflaj");
            L("r.mosque", "مستوحى من جامع السلطان قابوس الأكبر", "Inspired by the Sultan Qaboos Grand Mosque");
            L("c.port", "ميناء ذكي", "Smart Port");
            L("e.solar", "مزرعة شمسية", "Solar Farm");
            L("e.wind", "رياح بحرية", "Offshore Wind");
            L("e.h2", "هيدروجين أخضر", "Green Hydrogen");
            L("duqm", "الدقم ٢٠٤٠", "Duqm 2040");
        }

        public static U40Line Get(string id)
        {
            U40Line l;
            return Lines.TryGetValue(id, out l) ? l : new U40Line(id, id, id);
        }

        public static string Ar(string id) { return Get(id).Ar; }
        public static string En(string id) { return Get(id).En; }
    }
}
