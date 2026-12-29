using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace HSRTimer
{
    /// <summary>
    /// Explicit BCL-only JSON writer/parser for <see cref="PbStoreFile"/>.
    /// Avoids <c>UnityEngine.JsonUtility</c>, which in Unity 2017 silently drops
    /// <c>List&lt;T&gt;</c> fields whose element types contain <c>long</c> fields.
    /// </summary>
    internal static class PbJson
    {
        public static string Write(PbStoreFile data)
        {
            if (data == null)
                data = new PbStoreFile();

            var sb = new StringBuilder(2048);
            sb.Append("{\n");
            sb.Append("  \"format_version\": ").Append(data.format_version.ToString(CultureInfo.InvariantCulture)).Append(",\n");

            List<IlPbRecord> il = data.il ?? new List<IlPbRecord>();
            sb.Append("  \"il\": [");
            if (il.Count > 0)
            {
                sb.Append('\n');
                for (int i = 0; i < il.Count; i++)
                {
                    IlPbRecord r = il[i];
                    if (r == null) continue;
                    sb.Append("    {\n");
                    sb.Append("      \"level_key\": "); AppendEscapedString(sb, r.level_key); sb.Append(",\n");
                    sb.Append("      \"category_key\": "); AppendEscapedString(sb, r.category_key); sb.Append(",\n");
                    sb.Append("      \"total_ms\": ").Append(r.total_ms.ToString(CultureInfo.InvariantCulture)).Append(",\n");
                    sb.Append("      \"created_at\": "); AppendEscapedString(sb, r.created_at); sb.Append('\n');
                    sb.Append("    }");
                    if (i < il.Count - 1) sb.Append(',');
                    sb.Append('\n');
                }
                sb.Append("  ");
            }
            sb.Append("],\n");

            List<MlPbRecord> ml = data.ml ?? new List<MlPbRecord>();
            sb.Append("  \"ml\": [");
            if (ml.Count > 0)
            {
                sb.Append('\n');
                for (int i = 0; i < ml.Count; i++)
                {
                    MlPbRecord r = ml[i];
                    if (r == null) continue;
                    sb.Append("    {\n");
                    sb.Append("      \"end_level\": ").Append(r.end_level.ToString(CultureInfo.InvariantCulture)).Append(",\n");
                    sb.Append("      \"standard_category\": "); AppendEscapedString(sb, r.standard_category); sb.Append(",\n");
                    sb.Append("      \"category_key\": "); AppendEscapedString(sb, r.category_key); sb.Append(",\n");
                    sb.Append("      \"total_ms\": ").Append(r.total_ms.ToString(CultureInfo.InvariantCulture)).Append(",\n");
                    sb.Append("      \"created_at\": "); AppendEscapedString(sb, r.created_at); sb.Append('\n');
                    sb.Append("    }");
                    if (i < ml.Count - 1) sb.Append(',');
                    sb.Append('\n');
                }
                sb.Append("  ");
            }
            sb.Append("]\n");
            sb.Append("}\n");
            return sb.ToString();
        }

        public static PbStoreFile Parse(string json)
        {
            if (string.IsNullOrEmpty(json))
                return null;

            int idx = 0;
            object rootObj = ParseValue(json, ref idx);
            var root = rootObj as Dictionary<string, object>;
            if (root == null)
                return null;

            var file = new PbStoreFile
            {
                format_version = GetInt(root, "format_version", PbStore.FormatVersion),
                il = new List<IlPbRecord>(),
                ml = new List<MlPbRecord>(),
            };

            List<object> ilArr = GetArray(root, "il");
            if (ilArr != null)
            {
                for (int i = 0; i < ilArr.Count; i++)
                {
                    var obj = ilArr[i] as Dictionary<string, object>;
                    if (obj == null) continue;
                    string levelKey = GetString(obj, "level_key", "");
                    if (string.IsNullOrEmpty(levelKey)) continue;
                    file.il.Add(new IlPbRecord
                    {
                        level_key = levelKey,
                        category_key = GetString(obj, "category_key", "Any"),
                        total_ms = GetLong(obj, "total_ms", 0L),
                        created_at = GetString(obj, "created_at", ""),
                    });
                }
            }

            List<object> mlArr = GetArray(root, "ml");
            if (mlArr != null)
            {
                for (int i = 0; i < mlArr.Count; i++)
                {
                    var obj = mlArr[i] as Dictionary<string, object>;
                    if (obj == null) continue;
                    int endLevel = GetInt(obj, "end_level", -1);
                    if (endLevel < 1) continue;
                    file.ml.Add(new MlPbRecord
                    {
                        end_level = endLevel,
                        standard_category = GetString(obj, "standard_category", ""),
                        category_key = GetString(obj, "category_key", "Any"),
                        total_ms = GetLong(obj, "total_ms", 0L),
                        created_at = GetString(obj, "created_at", ""),
                    });
                }
            }

            return file;
        }

        private static void AppendEscapedString(StringBuilder sb, string value)
        {
            if (value == null)
            {
                sb.Append("\"\"");
                return;
            }
            sb.Append('"');
            for (int i = 0; i < value.Length; i++)
            {
                char c = value[i];
                switch (c)
                {
                    case '"': sb.Append("\\\""); break;
                    case '\\': sb.Append("\\\\"); break;
                    case '\b': sb.Append("\\b"); break;
                    case '\f': sb.Append("\\f"); break;
                    case '\n': sb.Append("\\n"); break;
                    case '\r': sb.Append("\\r"); break;
                    case '\t': sb.Append("\\t"); break;
                    default:
                        if (c < 0x20)
                            sb.Append("\\u").Append(((int)c).ToString("x4", CultureInfo.InvariantCulture));
                        else
                            sb.Append(c);
                        break;
                }
            }
            sb.Append('"');
        }

        private static object ParseValue(string s, ref int i)
        {
            SkipWs(s, ref i);
            if (i >= s.Length)
                throw new FormatException("unexpected end of JSON");

            char c = s[i];
            if (c == '{') return ParseObject(s, ref i);
            if (c == '[') return ParseArray(s, ref i);
            if (c == '"') return ParseString(s, ref i);
            if (c == 't') { Expect(s, ref i, "true"); return true; }
            if (c == 'f') { Expect(s, ref i, "false"); return false; }
            if (c == 'n') { Expect(s, ref i, "null"); return null; }
            return ParseNumber(s, ref i);
        }

        private static Dictionary<string, object> ParseObject(string s, ref int i)
        {
            var result = new Dictionary<string, object>(StringComparer.Ordinal);
            i++; // '{'
            SkipWs(s, ref i);
            if (i < s.Length && s[i] == '}')
            {
                i++;
                return result;
            }
            while (true)
            {
                SkipWs(s, ref i);
                if (i >= s.Length || s[i] != '"')
                    throw new FormatException("expected key at offset " + i);
                string key = ParseString(s, ref i);
                SkipWs(s, ref i);
                if (i >= s.Length || s[i] != ':')
                    throw new FormatException("expected ':' at offset " + i);
                i++;
                result[key] = ParseValue(s, ref i);
                SkipWs(s, ref i);
                if (i >= s.Length)
                    throw new FormatException("unterminated object");
                if (s[i] == ',') { i++; continue; }
                if (s[i] == '}') { i++; return result; }
                throw new FormatException("expected ',' or '}' at offset " + i);
            }
        }

        private static List<object> ParseArray(string s, ref int i)
        {
            var result = new List<object>();
            i++; // '['
            SkipWs(s, ref i);
            if (i < s.Length && s[i] == ']')
            {
                i++;
                return result;
            }
            while (true)
            {
                result.Add(ParseValue(s, ref i));
                SkipWs(s, ref i);
                if (i >= s.Length)
                    throw new FormatException("unterminated array");
                if (s[i] == ',') { i++; continue; }
                if (s[i] == ']') { i++; return result; }
                throw new FormatException("expected ',' or ']' at offset " + i);
            }
        }

        private static string ParseString(string s, ref int i)
        {
            i++; // '"'
            var sb = new StringBuilder();
            while (true)
            {
                if (i >= s.Length)
                    throw new FormatException("unterminated string");
                char c = s[i++];
                if (c == '"') return sb.ToString();
                if (c != '\\') { sb.Append(c); continue; }
                if (i >= s.Length)
                    throw new FormatException("unterminated escape");
                char e = s[i++];
                switch (e)
                {
                    case '"': sb.Append('"'); break;
                    case '\\': sb.Append('\\'); break;
                    case '/': sb.Append('/'); break;
                    case 'b': sb.Append('\b'); break;
                    case 'f': sb.Append('\f'); break;
                    case 'n': sb.Append('\n'); break;
                    case 'r': sb.Append('\r'); break;
                    case 't': sb.Append('\t'); break;
                    case 'u':
                        if (i + 4 > s.Length)
                            throw new FormatException("truncated unicode escape");
                        sb.Append((char)int.Parse(s.Substring(i, 4), NumberStyles.HexNumber, CultureInfo.InvariantCulture));
                        i += 4;
                        break;
                    default:
                        throw new FormatException("bad escape '\\" + e + "'");
                }
            }
        }

        private static object ParseNumber(string s, ref int i)
        {
            int start = i;
            if (i < s.Length && (s[i] == '-' || s[i] == '+')) i++;
            bool isFloat = false;
            while (i < s.Length)
            {
                char c = s[i];
                if (char.IsDigit(c)) { i++; continue; }
                if (c == '.' || c == 'e' || c == 'E') { isFloat = true; i++; continue; }
                if ((c == '+' || c == '-') && i > start && (s[i - 1] == 'e' || s[i - 1] == 'E')) { i++; continue; }
                break;
            }
            string token = s.Substring(start, i - start);
            if (!isFloat)
            {
                long lv;
                if (long.TryParse(token, NumberStyles.Integer, CultureInfo.InvariantCulture, out lv))
                    return lv;
            }
            double dv;
            if (double.TryParse(token, NumberStyles.Float, CultureInfo.InvariantCulture, out dv))
                return dv;
            throw new FormatException("bad number '" + token + "'");
        }

        private static void Expect(string s, ref int i, string literal)
        {
            if (i + literal.Length > s.Length || string.CompareOrdinal(s, i, literal, 0, literal.Length) != 0)
                throw new FormatException("expected '" + literal + "' at offset " + i);
            i += literal.Length;
        }

        private static void SkipWs(string s, ref int i)
        {
            while (i < s.Length && (s[i] == ' ' || s[i] == '\t' || s[i] == '\n' || s[i] == '\r'))
                i++;
        }

        private static string GetString(Dictionary<string, object> o, string key, string fallback)
        {
            object v;
            if (o.TryGetValue(key, out v) && v is string)
                return (string)v;
            return fallback;
        }

        private static int GetInt(Dictionary<string, object> o, string key, int fallback)
        {
            long v = GetLong(o, key, fallback);
            if (v < int.MinValue) return int.MinValue;
            if (v > int.MaxValue) return int.MaxValue;
            return (int)v;
        }

        private static long GetLong(Dictionary<string, object> o, string key, long fallback)
        {
            object v;
            if (!o.TryGetValue(key, out v) || v == null) return fallback;
            if (v is long) return (long)v;
            if (v is double) return (long)Math.Round((double)v);
            if (v is string)
            {
                long parsed;
                if (long.TryParse((string)v, NumberStyles.Integer, CultureInfo.InvariantCulture, out parsed))
                    return parsed;
            }
            return fallback;
        }

        private static List<object> GetArray(Dictionary<string, object> o, string key)
        {
            object v;
            return o.TryGetValue(key, out v) ? v as List<object> : null;
        }
    }
}
