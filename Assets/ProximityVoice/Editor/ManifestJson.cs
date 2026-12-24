// Adds one package and its scoped registry to the text of Packages/manifest.json, keeping every other entry.
// Pure C#. Strings and numbers are kept as their raw JSON text, so nothing gets re-encoded.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace ProximityVoice.EditorTools
{
    public static class ManifestJson
    {
        private class Obj : List<KeyValuePair<string, object>>
        {
            public object Get(string key) => this.FirstOrDefault(p => p.Key == Quote(key)).Value;
            public void Add(string key, object value) => Add(new KeyValuePair<string, object>(Quote(key), value));
        }

        /// <summary>The new manifest text, or <paramref name="json"/> itself when nothing is missing.</summary>
        public static string AddPackage(string json, string package, string version, string registryName, string url, string scope)
        {
            int at = 0;
            var root = Parse(json, ref at) as Obj;
            if (root == null) throw new FormatException("manifest.json is not a JSON object.");
            bool changed = false;

            var dependencies = Child<Obj>(root, "dependencies", ref changed);
            if (dependencies.Get(package) == null)
            {
                dependencies.Add(package, Quote(version));
                changed = true;
            }

            var registries = Child<List<object>>(root, "scopedRegistries", ref changed);
            bool hasScope = registries.OfType<Obj>().Any(r => r.Get("scopes") is List<object> s && s.Contains(Quote(scope)));
            if (!hasScope)
            {
                Obj registry = registries.OfType<Obj>().FirstOrDefault(r => (r.Get("url") as string)?.TrimEnd('"', '/') == "\"" + url);
                if (registry == null)
                {
                    registry = new Obj();
                    registry.Add("name", Quote(registryName));
                    registry.Add("url", Quote(url));
                    registries.Add(registry);
                }
                Child<List<object>>(registry, "scopes", ref changed).Add(Quote(scope));
                changed = true;
            }

            if (!changed) return json;
            var text = new StringBuilder();
            Write(text, root, "");
            return text.Append('\n').ToString();
        }

        private static string Quote(string value) => "\"" + value + "\"";

        private static T Child<T>(Obj parent, string key, ref bool changed) where T : class, new()
        {
            object value = parent.Get(key);
            if (value is T found) return found;
            if (value != null) throw new FormatException($"\"{key}\" in manifest.json has an unexpected type.");
            var created = new T();
            parent.Add(key, created);
            changed = true;
            return created;
        }

        private static char Peek(string json, ref int at)
        {
            while (at < json.Length && (char.IsWhiteSpace(json[at]) || json[at] == '\uFEFF')) at++;
            if (at >= json.Length) throw new FormatException("manifest.json ends too early.");
            return json[at];
        }

        private static void Expect(string json, ref int at, char c)
        {
            if (Peek(json, ref at) != c) throw new FormatException($"manifest.json: '{c}' expected at position {at}.");
            at++;
        }

        private static object Parse(string json, ref int at)
        {
            char first = Peek(json, ref at);
            if (first == '{' || first == '[')
            {
                at++;
                var obj = first == '{' ? new Obj() : null;
                var list = first == '[' ? new List<object>() : null;
                char close = first == '{' ? '}' : ']';
                while (Peek(json, ref at) != close)
                {
                    if (obj != null)
                    {
                        var key = (string)Parse(json, ref at);
                        Expect(json, ref at, ':');
                        obj.Add(new KeyValuePair<string, object>(key, Parse(json, ref at)));
                    }
                    else list.Add(Parse(json, ref at));
                    if (Peek(json, ref at) != close) Expect(json, ref at, ',');
                }
                at++;
                return (object)obj ?? list;
            }

            int start = at;
            if (first == '"')
            {
                for (at++; at < json.Length && json[at] != '"'; at++)
                    if (json[at] == '\\') at++;
                Expect(json, ref at, '"');
            }
            else
            {
                while (at < json.Length && ",}] \t\r\n".IndexOf(json[at]) < 0) at++;
                if (at == start) throw new FormatException($"manifest.json: value expected at position {at}.");
            }
            return json.Substring(start, at - start);
        }

        private static void Write(StringBuilder text, object value, string indent)
        {
            string inner = indent + "  ";
            if (value is Obj obj)
            {
                text.Append('{');
                for (int i = 0; i < obj.Count; i++)
                {
                    text.Append(i == 0 ? "\n" : ",\n").Append(inner).Append(obj[i].Key).Append(": ");
                    Write(text, obj[i].Value, inner);
                }
                if (obj.Count > 0) text.Append('\n').Append(indent);
                text.Append('}');
            }
            else if (value is List<object> list)
            {
                text.Append('[');
                for (int i = 0; i < list.Count; i++)
                {
                    text.Append(i == 0 ? "\n" : ",\n").Append(inner);
                    Write(text, list[i], inner);
                }
                if (list.Count > 0) text.Append('\n').Append(indent);
                text.Append(']');
            }
            else text.Append((string)value);
        }
    }
}
