using System.Collections.Generic;

namespace CIS.MajorsOrbit
{
    /// <summary>Everything the experience shows about one major. One catalog feeds every screen.</summary>
    public sealed class MajorDefinition
    {
        public string Id;
        public string Short;
        public string Title;
        public string TitleAr;
        public string Caption;
        public string Overview;
        public string[] Topics;
        public string[] Careers;
        /// <summary>Accent colour as #rrggbb.</summary>
        public string Accent;
        /// <summary>Texture key of the planet (Resources/Tex/planet_KEY).</summary>
        public string PlanetKey;
        /// <summary>True when a walk-in world exists for this major.</summary>
        public bool HasInterior;
        public string WorldName;
        public string EnterLabel;
        /// <summary>The specialist, as in "What a network specialist does".</summary>
        public string Specialist;
        /// <summary>A short explanation of what people in this field do.</summary>
        public string Role;
        /// <summary>Completion summary: what the learner did in this world.</summary>
        public string Experienced;
    }

    public static class MajorCatalog
    {
        public const string InformationSystems = "information-systems";
        public const string NetworkComputing = "network-computing";
        public const string CyberSecurity = "cyber-information-security";
        public const string DataScienceAI = "data-science-ai";
        public const string SoftwareEngineering = "software-engineering";

        /// <summary>Introductory guidance, not a verified curriculum and not a promise of employment.</summary>
        public const string Disclaimer = "Introductory guide. Ask the department for the official study plan.";

        public static readonly MajorDefinition[] All =
        {
            new MajorDefinition
            {
                Id = InformationSystems, Short = "IS", Title = "Information Systems", TitleAr = "نظم المعلومات",
                Caption = "Where technology meets organizations.",
                Overview = "Connect people, processes, and technology to help organizations make better decisions and work more effectively.",
                Topics = new[] { "Systems analysis and design", "Database management", "Business processes and enterprise systems", "Requirements gathering", "Digital transformation" },
                Careers = new[] { "Systems Analyst", "Business Analyst", "Enterprise Applications Specialist" },
                Accent = "#f0b35a", PlanetKey = "is", HasInterior = true, WorldName = "Connected Organization", EnterLabel = "Enter the Loan Centre",
                Specialist = "an information systems specialist",
                Role = "Information systems specialists connect people, processes, data and technology so an organization runs well. They design workflows, keep records consistent, and turn data into decisions.",
                Experienced = "You designed a loan workflow and watched a request move through it, repaired records that did not match, and chose the report that answers a real purchasing question.",
            },
            new MajorDefinition
            {
                Id = NetworkComputing, Short = "NET", Title = "Network Computing", TitleAr = "حوسبة الشبكات",
                Caption = "Connect systems. Keep information moving.",
                Overview = "Understand how devices, servers, and services communicate, and learn how reliable computing networks are designed and managed.",
                Topics = new[] { "Networking fundamentals and protocols", "Routing and switching", "Network administration", "Cloud and distributed infrastructure", "Monitoring and troubleshooting" },
                Careers = new[] { "Network Engineer", "Network Administrator", "Infrastructure Support Engineer" },
                Accent = "#3fb6ff", PlanetKey = "net", HasInterior = true, WorldName = "Network Lab", EnterLabel = "Enter the Network Lab",
                Specialist = "a network specialist",
                Role = "Network specialists design, connect and maintain the networks that carry an organization's data: cables and wireless, switches and routers, addresses, and the monitoring that finds faults before users do.",
                Experienced = "You joined two computers through a switch, linked two networks with a router, and found and repaired a fault by reading what the test told you.",
            },
            new MajorDefinition
            {
                Id = CyberSecurity, Short = "SEC", Title = "Cyber and Information Security", TitleAr = "الأمن السيبراني وأمن المعلومات",
                Caption = "Protect the systems people rely on.",
                Overview = "Learn how to protect systems, networks, and information by identifying risks, strengthening defenses, and responding to incidents.",
                Topics = new[] { "Security fundamentals", "Network and system defense", "Cryptography concepts", "Incident response and digital forensics", "Risk management and ethical security testing" },
                Careers = new[] { "Security Analyst", "SOC Analyst", "Information Security Specialist" },
                Accent = "#2fe0b5", PlanetKey = "sec", HasInterior = true, WorldName = "Security Lab", EnterLabel = "Enter the Security Lab",
                Specialist = "a security specialist",
                Role = "Security specialists protect systems and information. They spot suspicious activity, limit who can reach what, respond when something goes wrong, and help people work safely.",
                Experienced = "You judged suspicious messages by their clues, gave each role only the access it needs, and contained and cleaned an affected workstation.",
            },
            new MajorDefinition
            {
                Id = DataScienceAI, Short = "AI", Title = "Data Science and Artificial Intelligence", TitleAr = "علم البيانات والذكاء الاصطناعي",
                Caption = "Discover patterns. Build intelligence.",
                Overview = "Turn data into useful insights and build intelligent systems that recognize patterns, support decisions, and solve problems.",
                Topics = new[] { "Programming for data analysis", "Statistics and data preparation", "Machine learning", "Data visualization", "Responsible AI and model evaluation" },
                Careers = new[] { "Data Analyst", "Data Scientist", "Machine Learning Engineer" },
                Accent = "#b08cff", PlanetKey = "ai", HasInterior = true, WorldName = "AI Lab", EnterLabel = "Enter the AI Lab",
                Specialist = "a data scientist or AI engineer",
                Role = "Data scientists and AI engineers turn data into predictions. They collect and clean data, train models, test them on cases the model has never seen, and explain what the results can and cannot tell us.",
                Experienced = "You predicted against a model and saw its reasons, trained a small classifier with your own labels and tested it, and saw how the quality of data changes the result.",
            },
            new MajorDefinition
            {
                Id = SoftwareEngineering, Short = "SE", Title = "Software Engineering", TitleAr = "هندسة البرمجيات",
                Caption = "Turn ideas into reliable software.",
                Overview = "Design, build, test, and maintain dependable software through structured engineering practices and collaborative development.",
                Topics = new[] { "Programming and software design", "Requirements engineering", "Software architecture", "Testing and quality assurance", "Version control and development workflows" },
                Careers = new[] { "Software Engineer", "Application Developer", "Software Quality Engineer" },
                Accent = "#ff8a5c", PlanetKey = "se", HasInterior = true, WorldName = "Software Studio", EnterLabel = "Enter the Software Studio",
                Specialist = "a software engineer",
                Role = "Software engineers turn requirements into reliable software. They design the logic, build it, find and fix defects, test it against clear cases, and release it for people to use.",
                Experienced = "You built a feature from a requirement, found and fixed a defect by reproducing it, and released only after every test passed.",
            },
        };

        public static int IndexOf(string id)
        {
            for (int i = 0; i < All.Length; i++)
                if (All[i].Id == id) return i;
            return -1;
        }

        public static MajorDefinition ById(string id)
        {
            int i = IndexOf(id);
            return i < 0 ? null : All[i];
        }

        /// <summary>Returns null when the catalog is sound, else a description of the first problem.</summary>
        public static string Validate()
        {
            if (All.Length != 5) return "The catalog must hold exactly five majors.";
            var ids = new HashSet<string>();
            foreach (var m in All)
            {
                if (string.IsNullOrEmpty(m.Id) || !ids.Add(m.Id)) return "Duplicate or empty major id: " + m.Id;
                if (string.IsNullOrEmpty(m.Title) || string.IsNullOrEmpty(m.Overview)) return "Missing title or overview: " + m.Id;
                if (m.Topics == null || m.Topics.Length == 0) return "Missing topics: " + m.Id;
                if (m.Careers == null || m.Careers.Length == 0) return "Missing careers: " + m.Id;
                if (m.Accent == null || m.Accent.Length != 7 || m.Accent[0] != '#') return "Bad accent colour: " + m.Id;
                if (string.IsNullOrEmpty(m.PlanetKey)) return "Missing planet key: " + m.Id;
            }
            return null;
        }
    }
}
