using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace Vessel.Core.Util
{
    public enum JsonKind { Null, Bool, Number, String, Array, Object }

    /// <summary>JSON 값 하나. 객체는 넣은 순서대로 키를 기억한다(쓰기 결과가 결정론적).</summary>
    public sealed class JsonValue
    {
        public JsonKind Kind;
        public bool Bool;
        public double Number;
        public string String;
        public List<JsonValue> Items;              // Array
        public List<string> Keys;                  // Object: 순서
        public Dictionary<string, JsonValue> Map;  // Object: 조회

        public static JsonValue Null() { return new JsonValue { Kind = JsonKind.Null }; }
        public static JsonValue From(bool b) { return new JsonValue { Kind = JsonKind.Bool, Bool = b }; }
        public static JsonValue From(double n) { return new JsonValue { Kind = JsonKind.Number, Number = n }; }
        public static JsonValue From(string s) { return s == null ? Null() : new JsonValue { Kind = JsonKind.String, String = s }; }
        public static JsonValue NewArray() { return new JsonValue { Kind = JsonKind.Array, Items = new List<JsonValue>() }; }
        public static JsonValue NewObject() { return new JsonValue { Kind = JsonKind.Object, Keys = new List<string>(), Map = new Dictionary<string, JsonValue>() }; }

        /// <summary>객체에 키를 넣거나 바꿈.</summary>
        public JsonValue Set(string key, JsonValue value)
        {
            if (Kind != JsonKind.Object) throw new InvalidOperationException("not an object");
            if (!Map.ContainsKey(key)) Keys.Add(key);
            Map[key] = value ?? Null();
            return this;
        }

        public JsonValue Add(JsonValue value)
        {
            if (Kind != JsonKind.Array) throw new InvalidOperationException("not an array");
            Items.Add(value ?? Null());
            return this;
        }

        /// <summary>객체의 키 값. 없거나 객체가 아니면 null.</summary>
        public JsonValue Get(string key)
        {
            if (Kind != JsonKind.Object) return null;
            JsonValue v;
            return Map.TryGetValue(key, out v) ? v : null;
        }

        public int Count { get { return Kind == JsonKind.Array ? Items.Count : (Kind == JsonKind.Object ? Keys.Count : 0); } }
        public JsonValue this[int index] { get { return Items[index]; } }
    }

    public sealed class JsonFormatException : Exception
    {
        public JsonFormatException(string message, int position) : base(message + " (위치 " + position + ")") { }
    }

    /// <summary>의존 없는 작은 JSON 읽기·쓰기. 숫자는 InvariantCulture.</summary>
    public static class MiniJson
    {
        public static JsonValue Parse(string text)
        {
            if (text == null) throw new JsonFormatException("입력이 null", 0);
            var p = new Parser(text);
            p.SkipWs();
            JsonValue v = p.ReadValue(0);
            p.SkipWs();
            if (p.Pos != text.Length) throw new JsonFormatException("값 뒤에 남은 글자", p.Pos);
            return v;
        }

        public static string Write(JsonValue value)
        {
            var sb = new StringBuilder();
            WriteValue(sb, value);
            return sb.ToString();
        }

        static void WriteValue(StringBuilder sb, JsonValue v)
        {
            if (v == null) { sb.Append("null"); return; }
            switch (v.Kind)
            {
                case JsonKind.Null: sb.Append("null"); break;
                case JsonKind.Bool: sb.Append(v.Bool ? "true" : "false"); break;
                case JsonKind.Number:
                    if (double.IsNaN(v.Number) || double.IsInfinity(v.Number)) throw new InvalidOperationException("JSON은 NaN·무한을 못 담음");
                    sb.Append(v.Number.ToString("R", CultureInfo.InvariantCulture));
                    break;
                case JsonKind.String: WriteString(sb, v.String); break;
                case JsonKind.Array:
                    sb.Append('[');
                    for (int i = 0; i < v.Items.Count; i++)
                    {
                        if (i > 0) sb.Append(',');
                        WriteValue(sb, v.Items[i]);
                    }
                    sb.Append(']');
                    break;
                case JsonKind.Object:
                    sb.Append('{');
                    for (int i = 0; i < v.Keys.Count; i++)
                    {
                        if (i > 0) sb.Append(',');
                        WriteString(sb, v.Keys[i]);
                        sb.Append(':');
                        WriteValue(sb, v.Map[v.Keys[i]]);
                    }
                    sb.Append('}');
                    break;
            }
        }

        static void WriteString(StringBuilder sb, string s)
        {
            sb.Append('"');
            for (int i = 0; i < s.Length; i++)
            {
                char c = s[i];
                switch (c)
                {
                    case '"': sb.Append("\\\""); break;
                    case '\\': sb.Append("\\\\"); break;
                    case '\n': sb.Append("\\n"); break;
                    case '\r': sb.Append("\\r"); break;
                    case '\t': sb.Append("\\t"); break;
                    case '\b': sb.Append("\\b"); break;
                    case '\f': sb.Append("\\f"); break;
                    default:
                        if (c < 0x20) sb.Append("\\u").Append(((int)c).ToString("x4", CultureInfo.InvariantCulture));
                        else sb.Append(c);
                        break;
                }
            }
            sb.Append('"');
        }

        sealed class Parser
        {
            const int MaxDepth = 64;
            readonly string s;
            public int Pos;

            public Parser(string text) { s = text; }

            public void SkipWs()
            {
                while (Pos < s.Length)
                {
                    char c = s[Pos];
                    if (c == ' ' || c == '\t' || c == '\n' || c == '\r') Pos++;
                    else break;
                }
            }

            JsonFormatException Fail(string msg) { return new JsonFormatException(msg, Pos); }

            static bool IsDigit(char c) { return c >= '0' && c <= '9'; }

            public JsonValue ReadValue(int depth)
            {
                if (depth > MaxDepth) throw Fail("너무 깊음");
                if (Pos >= s.Length) throw Fail("값이 없음");
                char c = s[Pos];
                switch (c)
                {
                    case '{': return ReadObject(depth);
                    case '[': return ReadArray(depth);
                    case '"': return JsonValue.From(ReadString());
                    case 't': Expect("true"); return JsonValue.From(true);
                    case 'f': Expect("false"); return JsonValue.From(false);
                    case 'n': Expect("null"); return JsonValue.Null();
                    default:
                        if (c == '-' || (c >= '0' && c <= '9')) return JsonValue.From(ReadNumber());
                        throw Fail("알 수 없는 글자 '" + c + "'");
                }
            }

            void Expect(string word)
            {
                if (Pos + word.Length > s.Length || string.CompareOrdinal(s, Pos, word, 0, word.Length) != 0) throw Fail(word + " 기대");
                Pos += word.Length;
            }

            JsonValue ReadObject(int depth)
            {
                Pos++; // {
                var obj = JsonValue.NewObject();
                SkipWs();
                if (Pos < s.Length && s[Pos] == '}') { Pos++; return obj; }
                while (true)
                {
                    SkipWs();
                    if (Pos >= s.Length || s[Pos] != '"') throw Fail("키(문자열) 기대");
                    string key = ReadString();
                    SkipWs();
                    if (Pos >= s.Length || s[Pos] != ':') throw Fail("':' 기대");
                    Pos++;
                    SkipWs();
                    obj.Set(key, ReadValue(depth + 1));
                    SkipWs();
                    if (Pos >= s.Length) throw Fail("객체가 안 닫힘");
                    if (s[Pos] == ',') { Pos++; continue; }
                    if (s[Pos] == '}') { Pos++; return obj; }
                    throw Fail("',' 또는 '}' 기대");
                }
            }

            JsonValue ReadArray(int depth)
            {
                Pos++; // [
                var arr = JsonValue.NewArray();
                SkipWs();
                if (Pos < s.Length && s[Pos] == ']') { Pos++; return arr; }
                while (true)
                {
                    SkipWs();
                    arr.Add(ReadValue(depth + 1));
                    SkipWs();
                    if (Pos >= s.Length) throw Fail("배열이 안 닫힘");
                    if (s[Pos] == ',') { Pos++; continue; }
                    if (s[Pos] == ']') { Pos++; return arr; }
                    throw Fail("',' 또는 ']' 기대");
                }
            }

            string ReadString()
            {
                Pos++; // "
                var sb = new StringBuilder();
                while (true)
                {
                    if (Pos >= s.Length) throw Fail("문자열이 안 닫힘");
                    char c = s[Pos++];
                    if (c == '"') return sb.ToString();
                    if (c < 0x20) throw Fail("문자열 안 제어 문자");
                    if (c != '\\') { sb.Append(c); continue; }
                    if (Pos >= s.Length) throw Fail("이스케이프가 잘림");
                    char e = s[Pos++];
                    switch (e)
                    {
                        case '"': sb.Append('"'); break;
                        case '\\': sb.Append('\\'); break;
                        case '/': sb.Append('/'); break;
                        case 'n': sb.Append('\n'); break;
                        case 'r': sb.Append('\r'); break;
                        case 't': sb.Append('\t'); break;
                        case 'b': sb.Append('\b'); break;
                        case 'f': sb.Append('\f'); break;
                        case 'u':
                            if (Pos + 4 > s.Length) throw Fail("\\u 가 잘림");
                            int code;
                            if (!int.TryParse(s.Substring(Pos, 4), NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out code)) throw Fail("\\u 16진수 아님");
                            sb.Append((char)code);
                            Pos += 4;
                            break;
                        default: throw Fail("모르는 이스케이프 \\" + e);
                    }
                }
            }

            double ReadNumber()
            {
                int start = Pos;
                if (s[Pos] == '-') Pos++;
                if (Pos >= s.Length) throw Fail("숫자가 잘림");
                if (s[Pos] == '0') Pos++;
                else if (s[Pos] >= '1' && s[Pos] <= '9') { while (Pos < s.Length && IsDigit(s[Pos])) Pos++; }
                else throw Fail("숫자 기대");
                if (Pos < s.Length && s[Pos] == '.')
                {
                    Pos++;
                    if (Pos >= s.Length || !IsDigit(s[Pos])) throw Fail("소수점 뒤 숫자 기대");
                    while (Pos < s.Length && IsDigit(s[Pos])) Pos++;
                }
                if (Pos < s.Length && (s[Pos] == 'e' || s[Pos] == 'E'))
                {
                    Pos++;
                    if (Pos < s.Length && (s[Pos] == '+' || s[Pos] == '-')) Pos++;
                    if (Pos >= s.Length || !IsDigit(s[Pos])) throw Fail("지수 숫자 기대");
                    while (Pos < s.Length && IsDigit(s[Pos])) Pos++;
                }
                return double.Parse(s.Substring(start, Pos - start), NumberStyles.Float, CultureInfo.InvariantCulture);
            }
        }
    }
}
