using System;
using System.Collections.Generic;
using System.Globalization;
using Vessel.Core.Util;

namespace Vessel.Core.Meta
{
    /// <summary>저장 문자열이 JSON 객체가 아님(깨진 JSON은 MiniJson의 JsonFormatException).</summary>
    public sealed class SaveFormatException : Exception
    {
        public SaveFormatException(string message) : base(message) { }
    }

    /// <summary>
    /// MetaState ↔ JSON 문자열 (계획 2장·M4, 기획서 12.8). 파일 IO 없음(View/SaveFile이 vessel_save.json을 읽고 씀).
    /// - 맨 위 "version". 모르는 항목은 무시, 없는 항목은 기본값, 타입이 틀린 항목도 기본값.
    /// - 깨진 JSON → JsonFormatException, 객체가 아니면 SaveFormatException (View가 .bak으로 다시 시도).
    /// - 옛 버전은 Migrate에서 올림(지금은 1뿐이라 자리만).
    /// - 출력은 정렬 모음 순서 그대로라 같은 상태 → 같은 문자열.
    /// </summary>
    public static class SaveCodec
    {
        public static string Save(MetaState m)
        {
            var root = JsonValue.NewObject();
            root.Set("version", N(MetaState.CurrentVersion));
            root.Set("embers", N(m.Embers));
            root.Set("totalEmbers", N(m.TotalEmbersEarned));
            root.Set("reincarnations", N(m.Reincarnations));
            root.Set("rebirthStage", N(m.RebirthStage));
            root.Set("rebirthXp", N(m.RebirthXp));
            root.Set("imprints", IntMap(m.Imprints));
            root.Set("unlocked", Strings(m.Unlocked));
            var zones = JsonValue.NewArray();
            foreach (int z in m.ZonesCleared) zones.Add(N(z));
            root.Set("zonesCleared", zones);
            root.Set("mastery", IntMap(m.JobMastery));
            root.Set("inherited", Strings(m.InheritedTalents));
            var codex = JsonValue.NewObject();
            codex.Set("stages", Strings(m.SeenSkillStages));
            codex.Set("fusions", Strings(m.SeenFusions));
            codex.Set("souls", Strings(m.SeenSouls));
            codex.Set("enemies", IntMap(m.EnemyKills));
            root.Set("codex", codex);
            root.Set("counters", IntMap(m.Counters));
            var best = JsonValue.NewObject();
            foreach (var kv in m.BestSurvival) best.Set(kv.Key.ToString(CultureInfo.InvariantCulture), N(kv.Value));
            root.Set("bestSurvival", best);
            root.Set("lastJob", JsonValue.From(m.LastJob));
            root.Set("lastZone", N(m.LastZone));
            root.Set("tutorial", Strings(m.TutorialShown));
            var settings = JsonValue.NewObject();
            foreach (var kv in m.Settings) settings.Set(kv.Key, JsonValue.From(kv.Value));
            root.Set("settings", settings);
            root.Set("unsettledEmbers", N(m.UnsettledEmbers));
            return MiniJson.Write(root);
        }

        public static MetaState Load(string text)
        {
            JsonValue root = MiniJson.Parse(text);
            if (root.Kind != JsonKind.Object) throw new SaveFormatException("저장 맨 위가 객체가 아님");
            int version = Int(root.Get("version"), 1);
            root = Migrate(root, version);

            var m = new MetaState();
            m.Embers = Int(root.Get("embers"), 0);
            m.TotalEmbersEarned = Int(root.Get("totalEmbers"), 0);
            m.Reincarnations = Int(root.Get("reincarnations"), 0);
            m.RebirthStage = Int(root.Get("rebirthStage"), 0);
            m.RebirthXp = Int(root.Get("rebirthXp"), 0);
            ReadIntMap(root.Get("imprints"), m.Imprints);
            foreach (var s in ReadStrings(root.Get("unlocked"))) m.Unlocked.Add(s);
            JsonValue zones = root.Get("zonesCleared");
            if (zones != null && zones.Kind == JsonKind.Array)
                for (int i = 0; i < zones.Count; i++) if (zones[i].Kind == JsonKind.Number) m.ZonesCleared.Add((int)zones[i].Number);
            ReadIntMap(root.Get("mastery"), m.JobMastery);
            m.InheritedTalents.AddRange(ReadStrings(root.Get("inherited")));
            JsonValue codex = root.Get("codex");
            if (codex != null && codex.Kind == JsonKind.Object)
            {
                foreach (var s in ReadStrings(codex.Get("stages"))) m.SeenSkillStages.Add(s);
                foreach (var s in ReadStrings(codex.Get("fusions"))) m.SeenFusions.Add(s);
                foreach (var s in ReadStrings(codex.Get("souls"))) m.SeenSouls.Add(s);
                ReadIntMap(codex.Get("enemies"), m.EnemyKills);
            }
            ReadIntMap(root.Get("counters"), m.Counters);
            JsonValue best = root.Get("bestSurvival");
            if (best != null && best.Kind == JsonKind.Object)
                for (int i = 0; i < best.Keys.Count; i++)
                {
                    int zone;
                    JsonValue v = best.Map[best.Keys[i]];
                    if (int.TryParse(best.Keys[i], NumberStyles.Integer, CultureInfo.InvariantCulture, out zone) && v.Kind == JsonKind.Number) m.BestSurvival[zone] = (float)v.Number;
                }
            m.LastJob = Str(root.Get("lastJob"), "swordsman");
            m.LastZone = Int(root.Get("lastZone"), 1);
            foreach (var s in ReadStrings(root.Get("tutorial"))) m.TutorialShown.Add(s);
            JsonValue settings = root.Get("settings");
            if (settings != null && settings.Kind == JsonKind.Object)
                for (int i = 0; i < settings.Keys.Count; i++)
                {
                    JsonValue v = settings.Map[settings.Keys[i]];
                    if (v.Kind == JsonKind.String) m.Settings[settings.Keys[i]] = v.String;
                }
            m.UnsettledEmbers = Int(root.Get("unsettledEmbers"), 0);
            m.Version = MetaState.CurrentVersion;
            Unlocks.Evaluate(m); // 처음부터 열린 것(검사·1구역)이 빠진 옛 저장도 채움
            return m;
        }

        /// <summary>옛 형식을 지금 형식으로 올리는 자리. 버전 2가 생기면 여기서 이름 바꾸기·기본값 채우기.</summary>
        static JsonValue Migrate(JsonValue root, int fromVersion)
        {
            // if (fromVersion < 2) { … }
            return root;
        }

        // ---- 도우미 ----

        static JsonValue N(double v) { return JsonValue.From(v); }

        static JsonValue IntMap(IEnumerable<KeyValuePair<string, int>> map)
        {
            var o = JsonValue.NewObject();
            foreach (var kv in map) o.Set(kv.Key, N(kv.Value));
            return o;
        }

        static JsonValue Strings(IEnumerable<string> list)
        {
            var a = JsonValue.NewArray();
            foreach (var s in list) a.Add(JsonValue.From(s));
            return a;
        }

        static int Int(JsonValue v, int fallback)
        {
            return v != null && v.Kind == JsonKind.Number ? (int)Math.Round(v.Number) : fallback;
        }

        static string Str(JsonValue v, string fallback)
        {
            return v != null && v.Kind == JsonKind.String ? v.String : fallback;
        }

        static void ReadIntMap(JsonValue v, IDictionary<string, int> into)
        {
            if (v == null || v.Kind != JsonKind.Object) return;
            for (int i = 0; i < v.Keys.Count; i++)
            {
                JsonValue x = v.Map[v.Keys[i]];
                if (x.Kind == JsonKind.Number) into[v.Keys[i]] = (int)Math.Round(x.Number);
            }
        }

        static List<string> ReadStrings(JsonValue v)
        {
            var list = new List<string>();
            if (v == null || v.Kind != JsonKind.Array) return list;
            for (int i = 0; i < v.Count; i++) if (v[i].Kind == JsonKind.String) list.Add(v[i].String);
            return list;
        }
    }
}
