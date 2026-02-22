using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

using System.IO;

namespace Auto
{
    public class Config
    {
        public const string CONFIG_LOCALE = "Locale";

        public static Locale ProgramLanguage { get; private set; }
        private static Dictionary<string, string> ConfigMap;

        static Config()
        {
            ConfigMap = new Dictionary<string, string>();

            string file = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Auto.conf");
            string line = null;
            string[] tokens = null;
            using (var fs = new FileStream(file, FileMode.Open))
            {
                using (var sr = new StreamReader(fs))
                {
                    while ((line = sr.ReadLine()) != null)
                    {
                        tokens = line.Split("=".ToCharArray(), StringSplitOptions.RemoveEmptyEntries);
                        if (tokens.Length == 2)
                        {
                            ConfigMap.Add(tokens[0], tokens[1]);
                        }
                    }
                }
            }

            string locale = null;
            if (ConfigMap.TryGetValue(CONFIG_LOCALE, out locale))
            {
                switch (locale)
                {
                    case "en_US":
                        ProgramLanguage = Locale.en_US;
                        break;
                    case "zh_TW":
                        ProgramLanguage = Locale.zh_TW;
                        break;
                    default:
                        ProgramLanguage = Locale.en_US;
                        break;
                }
            }
        }
    }
}
