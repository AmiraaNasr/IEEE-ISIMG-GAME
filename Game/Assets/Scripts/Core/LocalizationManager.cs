using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace IEEE.Noosphere.Core
{
    /// <summary>
    /// Externalized localization lookup service reading JSON dictionaries from StreamingAssets/Localization.
    /// Supports English by default and drop-in French/Arabic JSON files without C# edits.
    /// </summary>
    public class LocalizationManager : MonoBehaviour
    {
        private readonly Dictionary<string, string> _strings = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        public string CurrentLanguage { get; private set; } = "en";

        [Serializable]
        private class RawLocalizationWrapper
        {
            public string language;
        }

        public void LoadLanguage(string languageCode)
        {
            CurrentLanguage = string.IsNullOrEmpty(languageCode) ? "en" : languageCode;
            _strings.Clear();

            string path = Path.Combine(Application.streamingAssetsPath, "Localization", $"{CurrentLanguage}.json");
            if (!File.Exists(path))
            {
                Debug.LogWarning($"[LocalizationManager] Missing localization file at {path}");
                return;
            }

            string json = File.ReadAllText(path);
            ParseEntriesObject(json);
        }

        private void ParseEntriesObject(string json)
        {
            // Lightweight parser for {"entries": {"key": "value", ...}} without external JSON packages
            int entriesIdx = json.IndexOf("\"entries\"", StringComparison.Ordinal);
            if (entriesIdx < 0) return;

            int braceStart = json.IndexOf('{', entriesIdx);
            if (braceStart < 0) return;

            int depth = 0;
            int i = braceStart;
            int braceEnd = -1;
            bool inStr = false;
            for (; i < json.Length; i++)
            {
                char c = json[i];
                if (c == '"' && (i == 0 || json[i - 1] != '\\')) inStr = !inStr;
                if (inStr) continue;
                if (c == '{') depth++;
                else if (c == '}')
                {
                    depth--;
                    if (depth == 0) { braceEnd = i; break; }
                }
            }
            if (braceEnd <= braceStart) return;

            string body = json.Substring(braceStart + 1, braceEnd - braceStart - 1);
            int pos = 0;
            while (pos < body.Length)
            {
                string key = ReadQuotedString(body, ref pos);
                if (key == null) break;
                int colon = body.IndexOf(':', pos);
                if (colon < 0) break;
                pos = colon + 1;
                string val = ReadQuotedString(body, ref pos);
                if (val == null) break;
                _strings[key] = val;
            }
        }

        private static string ReadQuotedString(string text, ref int pos)
        {
            int start = text.IndexOf('"', pos);
            if (start < 0) return null;
            var sb = new System.Text.StringBuilder();
            for (int i = start + 1; i < text.Length; i++)
            {
                char c = text[i];
                if (c == '\\' && i + 1 < text.Length)
                {
                    char next = text[i + 1];
                    sb.Append(next == 'n' ? '\n' : next);
                    i++;
                    continue;
                }
                if (c == '"')
                {
                    pos = i + 1;
                    return sb.ToString();
                }
                sb.Append(c);
            }
            return null;
        }

        public string Get(string key, string fallback = null)
        {
            if (string.IsNullOrEmpty(key)) return fallback ?? string.Empty;
            if (_strings.TryGetValue(key, out string val)) return val;
            return fallback ?? key;
        }

        public string Format(string key, params object[] args)
        {
            string template = Get(key, key);
            try { return string.Format(template, args); }
            catch { return template; }
        }

        public bool HasKey(string key) => _strings.ContainsKey(key);
    }
}
