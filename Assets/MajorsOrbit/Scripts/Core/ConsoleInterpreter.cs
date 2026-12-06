using System.Collections.Generic;

namespace CIS.MajorsOrbit
{
    public sealed class ConsoleReply
    {
        public readonly List<string> Lines = new List<string>();
        public bool Exit;
        public bool Clear;
        public bool Solved;
        /// <summary>False when the input was not understood (unknown command or bad argument).</summary>
        public bool Understood = true;

        public ConsoleReply Add(string line) { Lines.Add(line); return this; }
    }

    /// <summary>
    /// The security console's command line: a small fixed vocabulary for the cipher exercise. It is a simulation
    /// parser — it never runs code and never touches the operating system.
    /// </summary>
    public sealed class ConsoleInterpreter
    {
        public const int MaxInput = 80;
        public readonly CipherExercise Exercise;

        public ConsoleInterpreter(CipherExercise exercise) { Exercise = exercise; }

        public static readonly string[] HelpLines =
        {
            "help               show this list",
            "mission            show the coded message again",
            "key <0-25>         set the key and decode with it",
            "decrypt <key>      same as key",
            "decrypt <key> <text>   decode your own text",
            "encrypt <key> <text>   encode your own text",
            "check              verify the decoded message",
            "hint               get a hint",
            "next               go to the next mission",
            "reset              start all missions again",
            "exit               leave the console",
        };

        public ConsoleReply Run(string input)
        {
            var reply = new ConsoleReply();
            if (input == null) input = string.Empty;
            if (input.Length > MaxInput) input = input.Substring(0, MaxInput);
            string line = input.Trim();
            if (line.Length == 0) return reply;

            string cmd, rest;
            int sp = line.IndexOf(' ');
            if (sp < 0) { cmd = line; rest = string.Empty; }
            else { cmd = line.Substring(0, sp); rest = line.Substring(sp + 1).Trim(); }
            cmd = cmd.ToLowerInvariant();

            switch (cmd)
            {
                case "help":
                case "?":
                    foreach (var h in HelpLines) reply.Add(h);
                    return reply;
                case "mission":
                    reply.Add(Exercise.Current.Title);
                    reply.Add("coded:   " + Exercise.Ciphertext);
                    reply.Add("key " + Exercise.Key + " ->  " + Exercise.Output);
                    return reply;
                case "key":
                    return SetKey(reply, rest);
                case "decrypt":
                case "decode":
                    return Transform(reply, rest, false);
                case "encrypt":
                case "encode":
                    return Transform(reply, rest, true);
                case "check":
                    if (Exercise.Check())
                    {
                        reply.Solved = true;
                        reply.Add("CORRECT. Message decoded: " + Exercise.Output);
                        reply.Add(Exercise.AllSolved ? "All missions complete. Type reset to play again." : "Type next for the next mission.");
                    }
                    else reply.Add("Not yet. \"" + Exercise.Output + "\" is not readable English. Try another key or type hint.");
                    return reply;
                case "hint":
                    reply.Add(Exercise.NextHint());
                    return reply;
                case "next":
                    Exercise.NextMission();
                    reply.Add(Exercise.Current.Title);
                    reply.Add("coded:   " + Exercise.Ciphertext);
                    return reply;
                case "reset":
                    Exercise.Reset();
                    reply.Clear = true;
                    reply.Add("Exercise reset. " + Exercise.Current.Title);
                    reply.Add("coded:   " + Exercise.Ciphertext);
                    return reply;
                case "clear":
                    reply.Clear = true;
                    return reply;
                case "exit":
                case "quit":
                    reply.Exit = true;
                    reply.Add("Closing console.");
                    return reply;
                default:
                    reply.Understood = false;
                    reply.Add("Unknown command \"" + cmd + "\". Type help to see what this console can do.");
                    return reply;
            }
        }

        ConsoleReply SetKey(ConsoleReply reply, string arg)
        {
            int key;
            if (!TryKey(arg, out key))
            {
                reply.Understood = false;
                return reply.Add("The key must be a whole number from 0 to 25, for example: key 3");
            }
            Exercise.SetKey(key);
            return reply.Add("key " + Exercise.Key + " ->  " + Exercise.Output);
        }

        ConsoleReply Transform(ConsoleReply reply, string rest, bool encrypt)
        {
            string keyText, text;
            int sp = rest.IndexOf(' ');
            if (sp < 0) { keyText = rest; text = string.Empty; }
            else { keyText = rest.Substring(0, sp); text = rest.Substring(sp + 1).Trim(); }

            int key;
            if (!TryKey(keyText, out key))
            {
                reply.Understood = false;
                return reply.Add("Usage: " + (encrypt ? "encrypt" : "decrypt") + " <key 0-25> <text>");
            }
            if (text.Length == 0)
            {
                if (encrypt)
                {
                    reply.Understood = false;
                    return reply.Add("Usage: encrypt <key 0-25> <text>");
                }
                Exercise.SetKey(key);
                return reply.Add("key " + Exercise.Key + " ->  " + Exercise.Output);
            }
            string result = encrypt ? ShiftCipher.Encrypt(text, key) : ShiftCipher.Decrypt(text, key);
            return reply.Add(result);
        }

        static bool TryKey(string text, out int key)
        {
            key = 0;
            if (string.IsNullOrEmpty(text) || text.Length > 2) return false;
            foreach (char c in text)
                if (c < '0' || c > '9') return false;
            key = int.Parse(text);
            return key >= 0 && key <= 25;
        }
    }
}
