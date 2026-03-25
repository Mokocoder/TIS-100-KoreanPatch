using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;

namespace TIS100Korean
{
    static class Translations
    {
        static readonly Dictionary<string, string> _map = new Dictionary<string, string>();
        static readonly List<KeyValuePair<Regex, string>> _patterns = new List<KeyValuePair<Regex, string>>();

        public static void Load(string path)
        {
            if (!File.Exists(path)) return;
            Parse(File.ReadAllText(path, Encoding.UTF8));

            var upper = new Dictionary<string, string>();
            foreach (var kv in _map)
            {
                var u = kv.Key.ToUpperInvariant();
                if (u != kv.Key && !_map.ContainsKey(u))
                    upper[u] = kv.Value;
            }
            foreach (var kv in upper)
                _map[kv.Key] = kv.Value;
        }

        public static string Get(string s)
        {
            if (string.IsNullOrEmpty(s)) return null;
            string r;
            return _map.TryGetValue(s, out r) ? r : null;
        }

        public static string Translate(string s)
        {
            if (string.IsNullOrEmpty(s)) return null;
            string r;
            if (_map.TryGetValue(s, out r) && r.Length > 0) return r;
            if (_map.TryGetValue(s.Trim(), out r) && r.Length > 0) return r;
            for (int i = 0; i < _patterns.Count; i++)
                if (_patterns[i].Key.IsMatch(s))
                    return _patterns[i].Key.Replace(s, _patterns[i].Value);
            return null;
        }

        static void Parse(string json)
        {
            int i = 0;
            SkipWs(json, ref i);
            if (i >= json.Length || json[i] != '{') return;
            i++;
            ReadObject(json, ref i);
        }

        static void ReadObject(string json, ref int i)
        {
            while (i < json.Length)
            {
                SkipWs(json, ref i);
                if (i >= json.Length || json[i] == '}') { i++; return; }
                if (json[i] == ',') { i++; continue; }

                var key = ReadStr(json, ref i);
                if (key == null) return;
                SkipWs(json, ref i);
                if (i >= json.Length || json[i] != ':') return;
                i++;
                SkipWs(json, ref i);

                if      (json[i] == '{') { i++; ReadObject(json, ref i); }
                else if (json[i] == '[') { i++; ReadPatterns(json, ref i); }
                else if (json[i] == '"')
                {
                    var val = ReadStr(json, ref i);
                    if (val != null) _map[key] = val;
                }
                else
                {
                    while (i < json.Length && json[i] != ',' && json[i] != '}') i++;
                }
            }
        }

        static void ReadPatterns(string json, ref int i)
        {
            while (i < json.Length)
            {
                SkipWs(json, ref i);
                if (json[i] == ']') { i++; return; }
                if (json[i] == ',') { i++; continue; }
                if (json[i] != '{') return;
                i++;

                string pat = null, rep = null;
                while (i < json.Length)
                {
                    SkipWs(json, ref i);
                    if (json[i] == '}') { i++; break; }
                    if (json[i] == ',') { i++; continue; }
                    var k = ReadStr(json, ref i);
                    SkipWs(json, ref i);
                    if (i < json.Length && json[i] == ':') i++;
                    SkipWs(json, ref i);
                    var v = ReadStr(json, ref i);
                    if (k == "pattern") pat = v;
                    else if (k == "replacement") rep = v;
                }
                if (pat != null && rep != null)
                {
                    try { _patterns.Add(new KeyValuePair<Regex, string>(new Regex(pat), rep)); }
                    catch { }
                }
            }
        }

        static void SkipWs(string s, ref int i)
        {
            while (i < s.Length && s[i] <= ' ') i++;
        }

        static string ReadStr(string json, ref int i)
        {
            if (i >= json.Length || json[i] != '"') return null;
            i++;
            var sb = new StringBuilder();
            while (i < json.Length)
            {
                var c = json[i];
                if (c == '"') { i++; return sb.ToString(); }
                if (c == '\\' && i + 1 < json.Length)
                {
                    i++;
                    switch (json[i])
                    {
                        case '"':  sb.Append('"');  break;
                        case '\\': sb.Append('\\'); break;
                        case '/':  sb.Append('/');  break;
                        case 'n':  sb.Append('\n'); break;
                        case 'r':  sb.Append('\r'); break;
                        case 't':  sb.Append('\t'); break;
                        case 'u':
                            if (i + 4 < json.Length)
                            {
                                sb.Append((char)Convert.ToInt32(json.Substring(i + 1, 4), 16));
                                i += 4;
                            }
                            break;
                        default: sb.Append(json[i]); break;
                    }
                }
                else sb.Append(c);
                i++;
            }
            return sb.ToString();
        }
    }
}
