using System.Globalization;

namespace Vessel.Core.Meta
{
    /// <summary>
    /// 설정 (기획서 12.3 S16): 소리 · 화면 · 조작 · 언어. 저장은 MetaState.Settings(문자열 값)의 구획 —
    /// 모르는 값·깨진 값은 기본값(SaveCodec과 같은 원칙). 값 바꾸는 도우미는 화면 버튼 한 번 = 한 단계.
    /// </summary>
    public sealed class GameSettings
    {
        public int Master = 100, Music = 70, Sfx = 80;   // 0~100, 10 단위
        public int Shake = 2;                             // 0 끔 · 1 약 · 2 보통
        public int FxBrightness = 100;                    // 100 / 70 / 40 (%)
        public bool DamageNumbers = true;
        public bool Fullscreen = true;
        public bool ColorAssist;                          // 붉은 장판에 빗금
        public bool AutoUltimate;
        public bool KeyHints = true;
        public string Language = "ko";                    // "ko" / "en"

        public const string KMaster = "master", KMusic = "music", KSfx = "sfx", KShake = "shake", KFx = "fx", KNumbers = "numbers",
            KFullscreen = "fullscreen", KColorAssist = "colorAssist", KAutoUlt = "autoUlt", KKeyHints = "keyHints", KLang = "lang";

        public static GameSettings Read(MetaState m)
        {
            var g = new GameSettings();
            if (m == null) return g;
            var s = m.Settings;
            g.Master = Volume(s, KMaster, g.Master);
            g.Music = Volume(s, KMusic, g.Music);
            g.Sfx = Volume(s, KSfx, g.Sfx);
            int shake = Int(s, KShake, g.Shake);
            g.Shake = shake >= 0 && shake <= 2 ? shake : 2;
            int fx = Int(s, KFx, g.FxBrightness);
            g.FxBrightness = fx == 100 || fx == 70 || fx == 40 ? fx : 100;
            g.DamageNumbers = Bool(s, KNumbers, g.DamageNumbers);
            g.Fullscreen = Bool(s, KFullscreen, g.Fullscreen);
            g.ColorAssist = Bool(s, KColorAssist, g.ColorAssist);
            g.AutoUltimate = Bool(s, KAutoUlt, g.AutoUltimate);
            g.KeyHints = Bool(s, KKeyHints, g.KeyHints);
            string lang;
            if (s.TryGetValue(KLang, out lang) && (lang == "ko" || lang == "en")) g.Language = lang;
            return g;
        }

        public void Write(MetaState m)
        {
            var s = m.Settings;
            s[KMaster] = I(Master); s[KMusic] = I(Music); s[KSfx] = I(Sfx);
            s[KShake] = I(Shake); s[KFx] = I(FxBrightness);
            s[KNumbers] = B(DamageNumbers); s[KFullscreen] = B(Fullscreen); s[KColorAssist] = B(ColorAssist);
            s[KAutoUlt] = B(AutoUltimate); s[KKeyHints] = B(KeyHints);
            s[KLang] = Language;
        }

        // ---- 화면 버튼 한 번 = 한 단계 ----
        public static int StepVolume(int v, int dir)
        {
            int n = v + (dir >= 0 ? 10 : -10);
            return n < 0 ? 0 : n > 100 ? 100 : n;
        }

        public void CycleShake() { Shake = (Shake + 1) % 3; }

        public void CycleBrightness() { FxBrightness = FxBrightness == 100 ? 70 : FxBrightness == 70 ? 40 : 100; }

        public void CycleLanguage() { Language = Language == "ko" ? "en" : "ko"; }

        /// <summary>흔들림 세기 배율(끔 0 · 약 0.5 · 보통 1).</summary>
        public float ShakeScale { get { return Shake == 0 ? 0f : Shake == 1 ? 0.5f : 1f; } }

        public string ShakeName { get { return Shake == 0 ? "끔" : Shake == 1 ? "약" : "보통"; } }

        // ---- 읽기 도우미 ----
        static int Volume(System.Collections.Generic.IDictionary<string, string> s, string key, int fallback)
        {
            int v = Int(s, key, fallback);
            return v < 0 || v > 100 ? fallback : v;
        }

        static int Int(System.Collections.Generic.IDictionary<string, string> s, string key, int fallback)
        {
            string text;
            int v;
            if (s.TryGetValue(key, out text) && int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out v)) return v;
            return fallback;
        }

        static bool Bool(System.Collections.Generic.IDictionary<string, string> s, string key, bool fallback)
        {
            string text;
            if (!s.TryGetValue(key, out text)) return fallback;
            if (text == "1" || text == "true") return true;
            if (text == "0" || text == "false") return false;
            return fallback;
        }

        static string I(int v) { return v.ToString(CultureInfo.InvariantCulture); }
        static string B(bool v) { return v ? "1" : "0"; }
    }
}
