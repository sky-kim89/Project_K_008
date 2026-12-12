using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

// ============================================================
//  LocalizationManager.cs
//  Resources/Localization/LocalizationTable.txt 가 모든 UI 문구의 정본이다.
//
//  - 기존 enum 영문 키와 현재 한국어 문구를 모두 조회할 수 있다.
//  - 선택 언어 값이 비어 있으면 영어를 반환한다.
//  - 최초 실행은 기기 언어를 저장하되 Splash 만 영어로 표시한다.
//  - 다음 실행부터 Splash 도 저장된 언어를 사용한다.
// ============================================================

public enum GameLanguage
{
    Korean,
    English,
    Japanese,
    ChineseSimplified,
    ChineseTraditional,
    SpanishLatinAmerica,
    PortugueseBrazil,
    German,
    French,
    Indonesian,
}

/// <summary>
/// 고른 언어의 글자를 그릴 <b>기기 폰트</b>를 찾아 TMP 폴백으로 연결한다 (본문 전용).
///
/// ⚠ 언어 선택 드롭다운은 여기를 지나지 않는다 — 가나·한자를 미리 구운
///   LanguagePickerFont 가 기본 폰트의 폴백표에 박혀 있다
///   (`아이콘·텍스처 &gt; 언어 선택 폰트`). 그쪽은 런타임 코드가 관여하지 않는다.
/// </summary>
public static class LocalizationFontFallback
{
    /// <summary>런타임에 만들어 TMP 폴백에 넣은 폰트들. 파괴되면 목록에서 걷어내야 한다.</summary>
    static readonly List<TMP_FontAsset> _runtimeFonts = new();

    /// <summary>
    /// 파괴된 런타임 폰트를 TMP 폴백 목록에서 뺀다.
    ///
    /// ⚠ 안 빼면 TMP 가 그 폰트의 아틀라스를 읽다 터진다
    ///   "MissingReferenceException: m_AtlasTextures of TMP_FontAsset doesn't exist anymore".
    ///   런타임 폰트는 HideFlags.DontSave 라 플레이 모드를 나갈 때 파괴되는데,
    ///   TMP_Settings.fallbackFontAssets 와 이 클래스의 정적 캐시는 그대로 남는다
    ///   (도메인 리로드를 끄면 특히 잘 남는다).
    /// ⚠ 하나라도 잃었으면 '확인함' 표시를 푼다 — 안 그러면 다시 등록하지 않아
    ///   그 언어만 글자가 통째로 안 보인다.
    /// </summary>
    static void PruneDestroyed()
    {
        TMP_Settings.fallbackFontAssets?.RemoveAll(font => font == null);

        if (_runtimeFonts.RemoveAll(font => font == null) <= 0) return;

        _japaneseChecked           = false;
        _simplifiedChineseChecked  = false;
        _traditionalChineseChecked = false;
        _latinChecked              = false;
    }

    static void RegisterFallback(TMP_FontAsset font)
    {
        PruneDestroyed();
        _runtimeFonts.Add(font);

        var fallbacks = TMP_Settings.fallbackFontAssets;
        if (fallbacks != null && !fallbacks.Contains(font)) fallbacks.Add(font);
    }

    /// <summary>
    /// 씬이 열리기 <b>전에</b> 폴백 목록을 청소한다.
    ///
    /// ⚠ TMP 설정 에셋은 에디터 메모리에 그대로 남는다
    ///   디스크의 TMP Settings.asset 은 폴백이 비어 있지만, 지난 플레이에서 우리가 넣은 항목은
    ///   **로드된 에셋 인스턴스**에 남는다. 그 폰트들은 플레이를 나갈 때 파괴되므로,
    ///   다음 플레이의 첫 글자가 그려지는 순간 TMP 가 사라진 아틀라스를 읽어 터진다.
    ///   LocalizationManager 가 만들어질 때 청소해서는 이미 늦다 — 스플래시가 먼저 그려진다.
    /// </summary>
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void PruneBeforeSceneLoad()
    {
        _runtimeFonts.Clear();

        TMP_Settings.fallbackFontAssets?.RemoveAll(font => font == null);

        _japaneseChecked           = false;
        _simplifiedChineseChecked  = false;
        _traditionalChineseChecked = false;
        _latinChecked              = false;
    }

#if UNITY_EDITOR
    /// <summary>
    /// 플레이를 나갈 때 우리가 넣은 폴백을 되돌린다 — 파괴될 참조를 설정 에셋에 남기지 않는다.
    /// ⚠ 에디터에서만이다. 빌드에서는 앱이 통째로 내려가므로 남을 곳이 없다.
    /// </summary>
    [UnityEditor.InitializeOnLoadMethod]
    static void HookPlayModeExit()
    {
        UnityEditor.EditorApplication.playModeStateChanged -= OnPlayModeChanged;
        UnityEditor.EditorApplication.playModeStateChanged += OnPlayModeChanged;
    }

    static void OnPlayModeChanged(UnityEditor.PlayModeStateChange change)
    {
        if (change != UnityEditor.PlayModeStateChange.ExitingPlayMode) return;

        var fallbacks = TMP_Settings.fallbackFontAssets;
        if (fallbacks != null)
            foreach (TMP_FontAsset font in _runtimeFonts)
                fallbacks.Remove(font);

        _runtimeFonts.Clear();
    }
#endif

    // ⚠ 번들 CJK 폰트를 런타임에 만드는 길은 **없앴다**
    //   NotoSansCJKsc-Regular.otf(16MB)를 Resources 밖(_project/6.Fonts/Source)으로 옮겨 빌드에서 뺐다 —
    //   이제 그것은 `아이콘·텍스처 > 언어 선택 폰트` 가 쓰는 **굽는 재료**일 뿐이다.
    //   · 언어 선택 드롭다운의 가나·한자 → 미리 구운 LanguagePickerFont 가 기본 폰트의 폴백표에서 그린다
    //   · 본문 전체의 CJK        → 아래 기기 폰트가 그린다 (없으면 EnsureFont 가 경고한다)
    //   옛 BundledFont 로 검색해 찾아온 것이라면 위 둘 중 하나를 볼 것.

    static readonly (string family, string style)[] JapaneseFonts =
    {
        ("Noto Sans CJK JP", "Regular"),
        ("Noto Sans JP", "Regular"),
        ("Noto Sans Japanese", "Regular"),
        ("Yu Gothic UI", "Regular"),
        ("Yu Gothic", "Regular"),
        ("Meiryo", "Regular"),
        ("Hiragino Sans", "W3"),
        ("Hiragino Kaku Gothic ProN", "W3"),
    };

    static readonly (string family, string style)[] SimplifiedChineseFonts =
    {
        ("Noto Sans CJK SC", "Regular"),
        ("Noto Sans SC", "Regular"),
        ("Microsoft YaHei UI", "Regular"),
        ("Microsoft YaHei", "Regular"),
        ("SimHei", "Regular"),
        ("PingFang SC", "Regular"),
        ("Heiti SC", "Regular"),
        ("Droid Sans Fallback", "Regular"),
    };

    static readonly (string family, string style)[] TraditionalChineseFonts =
    {
        ("Noto Sans CJK TC", "Regular"),
        ("Noto Sans TC", "Regular"),
        ("Microsoft JhengHei UI", "Regular"),
        ("Microsoft JhengHei", "Regular"),
        ("PingFang TC", "Regular"),
        ("Heiti TC", "Regular"),
        ("Droid Sans Fallback", "Regular"),
    };

    static readonly (string family, string style)[] LatinFonts =
    {
        ("Noto Sans", "Regular"),
        ("Roboto", "Regular"),
        ("Arial", "Regular"),
        ("Segoe UI", "Regular"),
        ("Helvetica", "Regular"),
        ("Liberation Sans", "Regular"),
    };

    static bool _japaneseChecked;
    static bool _japaneseAvailable;
    static bool _simplifiedChineseChecked;
    static bool _simplifiedChineseAvailable;
    static bool _traditionalChineseChecked;
    static bool _traditionalChineseAvailable;
    static bool _latinChecked;
    static bool _latinAvailable;

    public static bool EnsureFor(GameLanguage language)
    {
        PruneDestroyed();

        return language switch
        {
            GameLanguage.Japanese => EnsureFont(
                JapaneseFonts, "日本語", ref _japaneseChecked, ref _japaneseAvailable),
            GameLanguage.ChineseSimplified => EnsureFont(
                SimplifiedChineseFonts, "简体中文", ref _simplifiedChineseChecked, ref _simplifiedChineseAvailable),
            GameLanguage.ChineseTraditional => EnsureFont(
                TraditionalChineseFonts, "繁體中文", ref _traditionalChineseChecked, ref _traditionalChineseAvailable),
            GameLanguage.SpanishLatinAmerica or
            GameLanguage.PortugueseBrazil or
            GameLanguage.German or
            GameLanguage.French or
            GameLanguage.Indonesian => EnsureFont(
                LatinFonts, "œ", ref _latinChecked, ref _latinAvailable),
            _ => true,
        };
    }

    static bool EnsureFont(
        (string family, string style)[] candidates,
        string testCharacters,
        ref bool checkedFont,
        ref bool available)
    {
        if (checkedFont) return available;

        checkedFont = true;
        for (int i = 0; i < candidates.Length; i++)
        {
            var candidate = candidates[i];
            TMP_FontAsset font = TMP_FontAsset.CreateFontAsset(candidate.family, candidate.style);
            if (font == null) continue;
            bool supportsLabel = true;
            foreach (char character in testCharacters)
                supportsLabel &= font.HasCharacter(character, false, true);
            if (!supportsLabel)
            {
                UnityEngine.Object.Destroy(font);
                continue;
            }

            font.name = $"Runtime {candidate.family} {candidate.style}";
            font.hideFlags = HideFlags.DontSave;
            RegisterFallback(font);
            available = true;
            break;
        }

        // ⚠ 못 찾았으면 **못 찾았다고 말한다**
        //   예전엔 번들 폰트를 만들어 available = true 로 덮었다. 그 번들이 빌드에서 빠진 지금
        //   같은 자리에서 true 를 돌려주면 "폰트가 있다" 는 거짓말이 되고, 화면에는 □ 만 뜬다.
        //   드롭다운은 이 경로와 무관하다 — 구운 에셋이 따로 그린다.
        if (!available)
            Debug.LogWarning(
                $"[Localization] 이 기기에 \"{testCharacters}\" 를 그릴 폰트가 없습니다 — " +
                "해당 언어의 본문이 □ 로 보일 수 있습니다.");

        return available;
    }
}

public class LocalizationManager : SingletonPure<LocalizationManager>
{
    public const string TableResourcePath = "Localization/LocalizationTable";

    const string LanguagePrefKey = "ProjectK.Language";

    static readonly GameLanguage[] LanguageOrder =
    {
        GameLanguage.Korean,
        GameLanguage.English,
        GameLanguage.Japanese,
        GameLanguage.ChineseSimplified,
        GameLanguage.ChineseTraditional,
        GameLanguage.SpanishLatinAmerica,
        GameLanguage.PortugueseBrazil,
        GameLanguage.German,
        GameLanguage.French,
        GameLanguage.Indonesian,
    };

    /// <summary>
    /// 언어 선택 드롭다운에 뜨는 <b>고정 표기</b>. 각 언어를 그 언어의 글자로 적는다.
    ///
    /// ⚠ <b>번역하지 않는다. 표(LocalizationTable)를 지나지 않는다</b>
    ///   제 나라 말로 적혀 있어야 그 나라 사람이 제 언어를 찾는다. 지금 언어가 무엇이든
    ///   이 열 줄은 그대로다 — 그래서 <see cref="SetLanguage"/> 와 무관하고,
    ///   읽는 데 Instance(표 로딩)도 필요 없다.
    ///
    /// ⚠ <b>이 배열이 곧 폰트 굽기의 입력이다</b> — LanguagePickerFontCreator 가 여기서
    ///   글자를 뽑아 아틀라스를 굽는다. 언어를 더하면 폰트를 <b>다시 구울 것</b>.
    ///   안 구우면 그 줄만 □ 로 뜬다 (그 도구의 Verify 가 굽는 순간 잡아 준다).
    ///
    /// ⚠ 순서는 <see cref="LanguageOrder"/> 와 한 묶음이다 — 드롭다운 인덱스가 곧 그 배열의 자리다.
    /// </summary>
    public static readonly string[] SupportedLanguageNames =
    {
        "한국어",
        "English",
        "日本語",
        "简体中文",
        "繁體中文",
        "Español (Latinoamérica)",
        "Português (Brasil)",
        "Deutsch",
        "Français",
        "Bahasa Indonesia",
    };

    readonly Dictionary<string, Row> _byKey    = new(StringComparer.Ordinal);
    readonly Dictionary<string, Row> _byKorean = new(StringComparer.Ordinal);
    readonly Dictionary<string, Row> _byTranslation = new(StringComparer.Ordinal);
    readonly Dictionary<string, string> _renderedSources = new(StringComparer.Ordinal);
    readonly List<Row> _replaceRows = new();
    readonly List<Row> _reverseRows = new();
    readonly List<Template> _templates = new();
    readonly Dictionary<string, string> _cache = new(StringComparer.Ordinal);
    readonly bool _hadSavedLanguageAtStartup;

    // 키가 이 앞말로 시작하는 줄은 고유명사(용병 이름 등)다 — 완전 일치로만 쓰고 부분 치환에 태우지 않는다.
    //   "카이"(이름)가 "카이저" 속 같은 글자를 바꾸면 안 된다. 라틴 문자 언어 칸이 비어 있으면 영어 표기를 쓴다.
    public const string ProperNounPrefix = "Name.";

    static readonly System.Text.RegularExpressions.Regex RichTag =
        new(@"<[^<>]+>", System.Text.RegularExpressions.RegexOptions.CultureInvariant);

    // 한국어 문장 속 색 태그 안에 Get 으로 받은 번역어가 끼면(부상 <color>Excellent</color>) 원문 복원 때 그 조각을
    //   기호 키로 되돌려 두고, 번역할 때 그 언어의 값으로 채운다 — 언어를 바꿔도 조각이 옛 언어로 남지 않는다.
    static readonly System.Text.RegularExpressions.Regex TaggedText =
        new(@">([^<>]+)<", System.Text.RegularExpressions.RegexOptions.CultureInvariant);

    static bool IsSymbolKey(string key) => key.IndexOf('.') > 0 && !ContainsKorean(key);

    string KeyPieces(string text)
        => TaggedText.Replace(text, m => _renderedSources.TryGetValue(m.Groups[1].Value, out string key) &&
            IsSymbolKey(key) && _byKey.ContainsKey(key) ? ">" + key + "<" : m.Value);

    string FillKeys(string text, GameLanguage language)
        => text.IndexOf('.') < 0 || text.IndexOf('>') < 0 ? text
            : TaggedText.Replace(text, m => IsSymbolKey(m.Groups[1].Value) && _byKey.TryGetValue(m.Groups[1].Value, out Row row)
                ? ">" + Value(row, language) + "<" : m.Value);

    GameLanguage _language;

    public event Action LanguageChanged;

    public GameLanguage CurrentLanguage => _language;
    public GameLanguage SplashLanguage => _hadSavedLanguageAtStartup ? _language : GameLanguage.English;
    public int CurrentLanguageIndex
    {
        get
        {
            for (int i = 0; i < LanguageOrder.Length; i++)
                if (LanguageOrder[i] == _language) return i;
            return 1;
        }
    }

    public LocalizationManager()
    {
        // ⚠ 드롭다운 표기와 언어 순서는 한 묶음이다 — 어긋나면 "일본어를 골랐는데 중국어가 켜진다"
        //   가 되는데, 화면만 보고는 원인을 짚을 수 없다. 조용히 틀리느니 여기서 터뜨린다.
        if (SupportedLanguageNames.Length != LanguageOrder.Length)
            Debug.LogError(
                $"[Localization] 드롭다운 표기 {SupportedLanguageNames.Length}개와 " +
                $"언어 순서 {LanguageOrder.Length}개가 어긋났습니다 — 둘은 같은 자리를 가리켜야 합니다.");

        LoadTable();

        _hadSavedLanguageAtStartup = PlayerPrefs.HasKey(LanguagePrefKey);
        _language = _hadSavedLanguageAtStartup
            ? ParseLanguage(PlayerPrefs.GetString(LanguagePrefKey))
            : DeviceLanguage(Application.systemLanguage);
        LocalizationFontFallback.EnsureFor(_language);
        SortReverseRows();

        if (!_hadSavedLanguageAtStartup)
            SaveLanguage();

#if UNITY_EDITOR
        CheckNumericSources();
#endif
    }

#if UNITY_EDITOR
    void CheckNumericSources()
    {
        // A translated mercenary count must never turn an unrelated currency into a count.
        Remember("30", "30명");
        Remember("1,200", "1,200명");
        Debug.Assert(SourceForRendered("30") == "30");
        Debug.Assert(SourceForRendered("1,200") == "1,200");
        Debug.Assert(SourceForRendered("+15.5%") == "+15.5%");
    }
#endif

    public void SetLanguage(GameLanguage language)
    {
        if (_language == language) return;

        _language = language;
        _cache.Clear();
        LocalizationFontFallback.EnsureFor(language);
        SortReverseRows();
        SaveLanguage();
        LanguageChanged?.Invoke();
    }

    public void SetLanguageIndex(int index) => SetLanguage(LanguageOrder[index]);

    public string Get(string key) => GetAndRemember(key, _language);

    public string Format(string key, params object[] args)
    {
        if (!TryGetRow(key, out Row row))
            return string.Format(key, args);

        object[] sourceArgs = SourceArgs(args);
        object[] targetArgs = TranslateArgs(sourceArgs, _language);
        string source = string.Format(row.Korean, sourceArgs);
        string result = string.Format(Plurals(Value(row, _language),
            h => h < sourceArgs.Length ? Convert.ToString(sourceArgs[h], System.Globalization.CultureInfo.InvariantCulture) : null, _language), targetArgs);
        Remember(result, source);
        return result;
    }

    public string GetForSplash(string key)
        => GetAndRemember(key, SplashLanguage);

    // 코드가 그 언어로 직접 조립한 글(장비 이름 "Lame de bronze de qualité")은 원문 복원 때 낱말을 한국어로 되돌리지 않는다 —
    //   되돌리면 다시 낱말 번역을 거쳐 한국어 어순으로 돌아간다. 긴 것부터 둔다 (짧은 것이 긴 것 속에 있을 수 있다).
    readonly List<string> _kept = new();
    readonly HashSet<string> _keptSet = new(StringComparer.Ordinal);

    public string Keep(string text)
    {
        if (string.IsNullOrEmpty(text) || !HasLetters(text) || !_keptSet.Add(text)) return text;
        if (_kept.Count >= 4096) { _kept.Clear(); _keptSet.Clear(); _keptSet.Add(text); }
        int at = 0;
        while (at < _kept.Count && _kept[at].Length >= text.Length) at++;
        _kept.Insert(at, text);
        return text;
    }

    /// <summary>이미 번역되어 TMP 에 들어온 문자열에서 원래 한국어 키 문구를 복원한다.</summary>
    public string SourceForRendered(string rendered)
    {
        if (rendered == null) return string.Empty; // runtime-built TMP before its first assignment
        // Numbers are shared by currencies and stats; never infer a Korean count suffix.
        if (!HasLetters(rendered)) return rendered;
        if (_language == GameLanguage.Korean) return rendered;
        if (ContainsKorean(rendered)) return rendered.IndexOf('>') >= 0 ? KeyPieces(rendered) : rendered;
        // 기호 키(Notification.Title 처럼)는 그 자체가 원문이다 — 역치환에 태우면 키 속 영어 낱말이 바뀐다 (Project_K_004 수정 이식)
        if (_byKey.ContainsKey(rendered)) return rendered;
        if (_renderedSources.TryGetValue(rendered, out string source)) return source;
        if (_byTranslation.TryGetValue(rendered, out Row exact))
            return exact.Korean;

        string result = rendered;
        List<string> held = null;
        for (int k = 0; k < _kept.Count; k++)
            if (result.IndexOf(_kept[k], StringComparison.Ordinal) >= 0)
            {
                held ??= new List<string>();
                result = result.Replace(_kept[k], "" + held.Count + "");
                held.Add(_kept[k]);
            }
        for (int i = 0; i < _reverseRows.Count; i++)
        {
            Row row = _reverseRows[i];
            string localized = Value(row, _language);
            if (localized.Length >= 2 && localized.Length <= 128 && HasLetters(localized) &&
                localized != row.Korean &&
                result.IndexOf(localized, StringComparison.Ordinal) >= 0)
                result = result.Replace(localized, row.Korean);
        }
        if (held != null)
            for (int k = 0; k < held.Count; k++) result = result.Replace("" + k + "", held[k]);
        return result;
    }

    /// <summary>
    /// TMP 에 최종 조립된 문구를 번역한다. 완전 일치를 우선하고,
    /// 숫자가 끼어드는 런타임 문구는 짧은 표 항목을 긴 순서로 치환한다.
    /// </summary>
    public string LocalizeText(string source, bool splash = false)
    {
        GameLanguage language = splash && !_hadSavedLanguageAtStartup
            ? GameLanguage.English
            : _language;

        if (string.IsNullOrEmpty(source)) return source ?? string.Empty;
        source = FillKeys(source, language);
        if (TryGetRow(source, out Row exact))
            return Value(exact, language);

        if (language == GameLanguage.Korean || !ContainsKorean(source))
            return source;

        if (language == _language && _cache.TryGetValue(source, out string cached)) return cached;

        string result = Translate(source, language, 0);
        if (language == _language)
        {
            if (_cache.Count >= 8192) _cache.Clear();
            _cache[source] = result;
            Remember(result, source);
        }
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        if (ContainsKorean(result)) NoteUntranslated(source, result, language);
#endif
        return result;
    }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
    // 번역 점검: 한국어가 남은 문장을 한 번씩 persistentDataPath/untranslated.txt 에 적는다 (빌드에는 없음).
    //   형식: 언어 <TAB> 원문 <TAB> 결과  (줄바꿈은 \n)
    static readonly HashSet<string> _untranslated = new();
    public static string UntranslatedPath => System.IO.Path.Combine(Application.persistentDataPath, "untranslated.txt");

    static void NoteUntranslated(string source, string result, GameLanguage language)
    {
        if (!_untranslated.Add(language + "\t" + source)) return;
        try
        {
            System.IO.File.AppendAllText(UntranslatedPath,
                language + "\t" + source.Replace("\n", "\\n") + "\t" + result.Replace("\n", "\\n") + "\n");
        }
        catch (Exception) { }
    }
#endif

    // ── 문장 번역 (2026-12-07) ─────────────────────────────────
    //   코드가 조립한 문장은 표에 통째로 없다. 순서대로 시도한다.
    //   ① 완전 일치  ② 틀 일치 — 표의 "{0}의 체력 {1}" 줄이 "카이의 체력 30" 을 잡아 인자를 번역해 끼운다
    //   ③ 줄마다(\n)  ④ 서식 태그(<color> 등) 사이 글 조각마다  ⑤ 표의 낱말을 긴 것부터 바꾸는 부분 치환
    string Translate(string source, GameLanguage language, int depth)
    {
        if (!ContainsKorean(source)) return source;
        if (TryGetRow(source, out Row exact)) return Value(exact, language);
        if (TryTemplate(source, language, depth, out string templated)) return templated;

        if (source.IndexOf('\n') >= 0)
        {
            string[] lines = source.Split('\n');
            for (int i = 0; i < lines.Length; i++)
                lines[i] = TranslatePiece(lines[i], language, depth);
            return string.Join("\n", lines);
        }
        return TranslatePiece(source, language, depth);
    }

    string TranslatePiece(string piece, GameLanguage language, int depth)
    {
        if (!ContainsKorean(piece)) return piece;
        if (TryGetRow(piece, out Row exact)) return Value(exact, language);
        if (TryTemplate(piece, language, depth, out string templated)) return templated;

        if (piece.IndexOf('<') >= 0 && RichTag.IsMatch(piece))
        {
            var sb = new System.Text.StringBuilder(piece.Length + 16);
            int at = 0;
            foreach (System.Text.RegularExpressions.Match tag in RichTag.Matches(piece))
            {
                sb.Append(TranslateRun(piece.Substring(at, tag.Index - at), language, depth));
                sb.Append(tag.Value);
                at = tag.Index + tag.Length;
            }
            sb.Append(TranslateRun(piece.Substring(at), language, depth));
            return sb.ToString();
        }
        return TranslateRun(piece, language, depth);
    }

    string TranslateRun(string run, GameLanguage language, int depth)
    {
        if (!ContainsKorean(run)) return run;
        if (TryGetRow(run, out Row exact)) return Value(exact, language);

        // 표의 줄이 틀보다 먼저다 — 틀("{0}의 {1}")이 "…싣습니다.  " 같은 설명문을 통째로 찢지 않게
        // 공백만 먼저 뗀다 — 마침표로 끝나는 설명문 ("…싣습니다.  ") 은 마침표째 표에 있다
        string spaced = run.Trim();
        int lead = spaced.Length > 0 ? run.IndexOf(spaced, StringComparison.Ordinal) : 0;
        bool hasSpaced = spaced.Length != run.Length && spaced.Length > 0;
        if (hasSpaced && TryGetRow(spaced, out Row bare))
            return run.Substring(0, lead) + Value(bare, language) + run.Substring(lead + spaced.Length);

        // 앞뒤 공백·글머리표는 떼어 보고 다시 붙인다 ("  · 독 저항" → "독 저항")
        int a = 0, b = run.Length;
        while (a < b && (char.IsWhiteSpace(run[a]) || run[a] is '·' or '•' or '-' or '—' or '(' or '[' or '\'' or '"')) a++;
        while (b > a && (char.IsWhiteSpace(run[b - 1]) || run[b - 1] is '·' or '•' or ')' or ']' or ':' or ',' or '.' or '\'' or '"' or '!' or '?')) b--;
        bool hasCore = (a > 0 || b < run.Length) && b > a;
        string core = hasCore ? run.Substring(a, b - a) : run;
        if (hasCore && TryGetRow(core, out Row trimmed))
            return run.Substring(0, a) + Value(trimmed, language) + run.Substring(b);

        if (TryTemplate(run, language, depth, out string templated)) return templated;
        if (hasSpaced && TryTemplate(spaced, language, depth, out string bareTemplate))
            return run.Substring(0, lead) + bareTemplate + run.Substring(lead + spaced.Length);
        if (hasCore && TryTemplate(core, language, depth, out string trimmedTemplate))
            return run.Substring(0, a) + trimmedTemplate + run.Substring(b);

        // "핀 (리더십)" — 괄호 앞과 안을 따로 (이름·성향처럼 둘 다 표에 있을 때)
        if (depth < 4 && spaced.Length > 0)
        {
            var paren = Parenthesized.Match(spaced);
            if (paren.Success)
            {
                string head = TranslateRun(paren.Groups[1].Value, language, depth + 1);
                string inner = TranslateRun(paren.Groups[3].Value, language, depth + 1);
                if (!ContainsKorean(head) && !ContainsKorean(inner))
                    return run.Substring(0, lead) + head + paren.Groups[2].Value + "(" + inner + ")" + run.Substring(lead + spaced.Length);
            }
        }

        // " · " 로 이은 나열 ("엘프 · 검사 · Lv.6 · 신중함") 은 조각마다 번역한다
        if (depth < 4 && run.IndexOf(" · ", StringComparison.Ordinal) < 0)
        {
            var tail = NumberTail.Match(run.TrimEnd());
            if (tail.Success)
            {
                string head = tail.Groups[1].Value;
                string done = TranslateRun(head, language, depth + 1);
                if (!ContainsKorean(done)) return done + tail.Groups[2].Value + run.Substring(run.TrimEnd().Length);
            }
        }
        if (depth < 4 && run.IndexOf(" · ", StringComparison.Ordinal) >= 0)
        {
            string[] items = run.Split(new[] { " · " }, StringSplitOptions.None);
            for (int i = 0; i < items.Length; i++) items[i] = TranslateRun(items[i], language, depth + 1);
            return string.Join(" · ", items);
        }

        string result = run;
        for (int i = 0; i < _replaceRows.Count; i++)
        {
            Row row = _replaceRows[i];
            if (result.IndexOf(row.Korean, StringComparison.Ordinal) >= 0)
                result = ReplaceWord(result, row.Korean, Value(row, language));
        }
        // 끝까지 한국어가 남으면: 틀을 반쯤 채운 결과와 견줘 한국어가 덜 남는 쪽
        if (depth <= 3 && TryTemplate(run, language, depth, true, out string loose) && KoreanCount(loose) < KoreanCount(result))
            return loose;
        return result;
    }

    static readonly System.Text.RegularExpressions.Regex Parenthesized = new(
        @"^([^()]+?)( ?)\(([^()]+)\)$", System.Text.RegularExpressions.RegexOptions.CultureInvariant);

    // "이름 숫자" whose name is a table row as a whole: the name translated, the number kept
    bool NamedNumber(string run, GameLanguage language, out string result)
    {
        result = null;
        string body = run.TrimEnd();
        var tail = NumberTail.Match(body);
        if (!tail.Success || !TryGetRow(tail.Groups[1].Value, out Row name)) return false;
        result = Value(name, language) + tail.Groups[2].Value + run.Substring(body.Length);
        return true;
    }

    // "넉백 저항 <color=#..>+7%</color>": the longest name row the text starts with (ending at a space or a tag), when
    //   all after it is free of Korean — the name stays whole ("Résistance au recul"), the rest as it is
    bool NamedLead(string run, GameLanguage language, out string result)
    {
        result = null;
        Row best = default;
        int end = -1;
        for (int i = 1; i < run.Length && i <= 64; i++)
        {
            if (run[i] != ' ' && run[i] != '<') continue;
            if (TryGetRow(run.Substring(0, i), out Row row)) { best = row; end = i; }
            if (run[i] == '<') break;
        }
        if (end < 0 || ContainsKorean(run.Substring(end))) return false;
        result = Value(best, language) + run.Substring(end);
        return true;
    }

    bool _holeHadKorean; // the last template TryTemplate took filled a hole holding Korean (not just a number or a name row)

    static int KoreanCount(string text)
    {
        int n = 0;
        for (int i = 0; i < text.Length; i++) if (text[i] >= '가' && text[i] <= '힣') n++;
        return n;
    }

    // 낱말 머리에서만 바꾼다 — "재사용" 속 "사용", "응급 처치" 는 그대로 두고 "처치" 하나만 바꾸지 않게.
    //   (뒤는 조사가 붙을 수 있어 묻지 않는다)
    static string ReplaceWord(string text, string korean, string value)
    {
        var sb = new System.Text.StringBuilder(text.Length + 16);
        int at = 0;
        while (true)
        {
            int hit = text.IndexOf(korean, at, StringComparison.Ordinal);
            if (hit < 0) break;
            bool head = hit == 0 || text[hit - 1] < '가' || text[hit - 1] > '힣';
            sb.Append(text, at, hit - at);
            sb.Append(head ? value : korean);
            at = hit + korean.Length;
        }
        sb.Append(text, at, text.Length - at);
        return sb.ToString();
    }

    // 낱말 단위: "숙련의 명장의 비단 사령술사 두건" 처럼 띄어 쓴 낱말(또는 이어진 낱말 묶음)이
    //   모두 표에 그대로 있으면 낱말마다 번역해 같은 순서로 잇는다 (장비 이름 등).
    //   숫자·라틴 낱말이 섞이면 쓰지 않는다 — 그런 문장은 틀("부상 저항 {0}%")이 더 맞다.
    // 한 글자 낱말은 장비·이름에 흔하다 ("불꽃의 뿔", "청동 낫") — 다만 뜻이 여럿인 글자는 낱말로 따로 쓰지 않는다 ("탈출 중")
    const string Ambiguous = "중상하등전후내외";

    bool TryWords(string source, GameLanguage language, out string result)
    {
        result = null;
        if (source.IndexOf(' ') < 0) return false;
        string[] words = source.Split(' ');
        if (words.Length > 8) return false;
        for (int i = 0; i < words.Length; i++)
            if (words[i].Length == 0 || !IsHangulWord(words[i])) return false;

        var parts = new List<string>(words.Length);
        int at = 0;
        while (at < words.Length)
        {
            int take = 0;
            Row found = default;
            for (int n = words.Length - at; n >= 1; n--)
            {
                if (at == 0 && n == words.Length) continue; // the whole run was tried as an exact row already
                string phrase = string.Join(" ", words, at, n);
                if ((phrase.Length < 2 && Ambiguous.IndexOf(phrase[0]) >= 0) || !TryGetRow(phrase, out Row row)) continue;
                found = row; take = n; break;
            }
            if (take == 0) return false;
            parts.Add(Value(found, language));
            at += take;
        }
        result = string.Join(" ", parts);
        return true;
    }

    // 자리가 서식 태그를 반만 품으면 ("<color=#..>급소 노리기 2/2" + " 필요</color>") 그 틀은 버린다 —
    //   태그 사이 조각마다 번역하는 길이 더 맞다.
    static bool HoleCutsTag(System.Text.RegularExpressions.Match match)
    {
        for (int g = 1; g < match.Groups.Count; g++)
        {
            string hole = match.Groups[g].Value;
            if (hole.IndexOf('<') >= 0 && CountOpen(hole) != CountClose(hole)) return true;
        }
        return false;
    }

    static int CountOpen(string s) { int n = 0; for (int i = 0; i + 1 < s.Length; i++) if (s[i] == '<' && s[i + 1] != '/') n++; return n; }
    static int CountClose(string s) { int n = 0; for (int i = 0; i + 1 < s.Length; i++) if (s[i] == '<' && s[i + 1] == '/') n++; return n; }

    // 끝에 붙은 숫자 꼬리 ("운 14" "출혈 Lv.1" "공격력×50%" "급소 노리기 2/2") 는 떼고 앞만 번역한다.
    static readonly System.Text.RegularExpressions.Regex NumberTail = new(
        @"^(.*?[가-힣\)\]])(\s*(?:Lv\.\d+|[-+−]?\d[\d.,]*%?|×\s?[\d.,]+%?|\d+\s?/\s?\d+))$",
        System.Text.RegularExpressions.RegexOptions.CultureInvariant);

    static bool IsHangulWord(string word)
    {
        for (int i = 0; i < word.Length; i++)
            if (word[i] < '가' || word[i] > '힣') return false;
        return true;
    }

    bool TryTemplate(string source, GameLanguage language, int depth, out string result) =>
        TryTemplate(source, language, depth, false, out result);

    // loose: false — 한국어가 하나도 남지 않게 채워지는 틀만 (아니면 다음 틀, 그다음엔 조각 번역으로 넘긴다)
    //        true  — 맞는 첫 틀 그대로 (마지막 수단)
    bool TryTemplate(string source, GameLanguage language, int depth, bool loose, out string result)
    {
        result = null;
        _holeHadKorean = false;
        if (TryWords(source, language, out result)) return true;
        if (depth > 3) return false;
        // " · " 나열은 조각마다 번역하는 길이 있다 — 틀이 나열의 앞·뒤 일부만 잡지 않게 한다
        bool listed = !loose && depth < 4 && source.IndexOf(" · ", StringComparison.Ordinal) >= 0;
        // 1) 문장 전체  2) 앞부분 (코드가 틀 뒤에 + 로 덧붙인 경우)  3) 뒷부분 (틀 앞에 덧붙인 경우)
        for (int mode = 0; mode < 3; mode++)
        for (int i = 0; i < _templates.Count; i++)
        {
            // 앞·뒤 일부만 잡는 틀("위력 {0}%")보다, 숫자 앞 이름 전체가 표에 있으면("마법 위력" + " 50%") 그쪽이 맞다
            if (mode == 1 && i == 0 && !loose && NamedNumber(source, language, out string whole)) { result = whole; return true; }
            Template template = _templates[i];
            if (source.Length < template.LiteralLength) continue;
            if (source.IndexOf(template.Anchor, StringComparison.Ordinal) < 0) continue;
            var pattern = mode == 0 ? template.Pattern : mode == 1 ? template.Prefix : template.Suffix;
            if (pattern == null || (mode > 0 && template.LiteralLength < 3)) continue;
            if (mode > 0 && listed && template.Row.Korean.IndexOf(" · ", StringComparison.Ordinal) < 0) continue;
            var match = pattern.Match(source);
            if (!match.Success || HoleCutsTag(match)) continue;

            string rest = mode == 1 ? source.Substring(match.Length) : mode == 2 ? source.Substring(0, match.Index) : "";
            string body = Fill(template, match, language, depth);
            string filled = mode == 1 ? body + Translate(rest, language, depth + 1)
                          : mode == 2 ? Translate(rest, language, depth + 1) + body
                          : body;
            if (!loose && ContainsKorean(filled)) continue;
            _holeHadKorean = false;
            for (int g = 1; g < match.Groups.Count; g++)
                if (ContainsKorean(match.Groups[g].Value) && !TryGetRow(match.Groups[g].Value, out _)) { _holeHadKorean = true; break; }
            // "마법 위력 50%": the name is a row of its own — a looser template ("마법 {0}") whose hole swallowed
            //   a Korean word must not split it ("Magique Puissance 50%")
            if (!loose && _holeHadKorean)
            {
                if (NamedNumber(source, language, out string named)) filled = named;
                else if (NamedLead(source, language, out string lead)) filled = lead;
            }
            result = filled;
            return true;
        }
        return false;
    }

    string Fill(Template template, System.Text.RegularExpressions.Match match, GameLanguage language, int depth)
    {
        {
            string target = Plurals(Value(template.Row, language),
                h => h < template.HoleCount ? match.Groups[template.HoleGroup[h]].Value : null, language);
            var sb = new System.Text.StringBuilder(target.Length + 32);
            for (int k = 0; k < target.Length; k++)
            {
                char c = target[k];
                if (c == '{' && k + 2 < target.Length && char.IsDigit(target[k + 1]))
                {
                    int close = target.IndexOf('}', k + 1);
                    if (close > k && int.TryParse(target.AsSpan(k + 1, close - k - 1), out int index) &&
                        index < template.HoleCount)
                    {
                        string arg = match.Groups[template.HoleGroup[index]].Value;
                        sb.Append(Translate(arg, language, depth + 1));
                        k = close;
                        continue;
                    }
                }
                sb.Append(c);
            }
            return sb.ToString();
        }
    }

    // ── 단수·복수 ──
    //  번역 속 "[0:case|cases]" = {0} 에 든 수에 맞는 낱말 ("1 case" / "3 cases").
    //  영어·독일어·스페인어는 1 만 단수, 프랑스어·포르투갈어(브라질)는 0·1(과 1.x)이 단수.
    //  수는 원문(한국어 표기, 쉼표 = 천 단위) 쪽 값으로 본다. 태그 속 숫자(#40E0D0)는 거른다.
    static readonly System.Text.RegularExpressions.Regex PluralToken =
        new(@"\[(\d):([^|\[\]]*)\|([^\[\]]*)\]", System.Text.RegularExpressions.RegexOptions.CultureInvariant);
    static readonly System.Text.RegularExpressions.Regex FirstNumber =
        new(@"\d[\d,]*(?:\.\d+)?", System.Text.RegularExpressions.RegexOptions.CultureInvariant);

    static string Plurals(string text, Func<int, string> numberOf, GameLanguage language)
    {
        if (string.IsNullOrEmpty(text) || text.IndexOf('[') < 0) return text;
        return PluralToken.Replace(text, m => IsOne(numberOf(m.Groups[1].Value[0] - '0'), language) ? m.Groups[2].Value : m.Groups[3].Value);
    }

    static bool IsOne(string number, GameLanguage language)
    {
        if (string.IsNullOrEmpty(number)) return false;
        var found = FirstNumber.Match(RichTag.Replace(number, ""));
        if (!found.Success || !double.TryParse(found.Value.Replace(",", ""), System.Globalization.NumberStyles.Float,
                System.Globalization.CultureInfo.InvariantCulture, out double n)) return false;
        return language == GameLanguage.French || language == GameLanguage.PortugueseBrazil ? n < 2 : n == 1;
    }

    /// <summary>표의 "{0}…{1}" 줄 하나. 글자 부분이 긴 틀부터 맞춰 본다 (구체적인 틀이 먼저).</summary>
    sealed class Template
    {
        public Row Row;
        string _body;                  // ^ $ 없는 정규식 본문 — 처음 쓸 때 만든다 (시작이 느려지지 않게)
        bool _startsWithText, _endsWithText;
        System.Text.RegularExpressions.Regex _pattern, _prefix, _suffix;
        const System.Text.RegularExpressions.RegexOptions Options =
            System.Text.RegularExpressions.RegexOptions.CultureInvariant | System.Text.RegularExpressions.RegexOptions.Singleline;
        public System.Text.RegularExpressions.Regex Pattern => _pattern ??= new("^" + _body + "$", Options);
        // 글자로 끝나는 틀만 — 문장 앞부분과 맞춘다 / 글자로 시작하는 틀만 — 문장 뒷부분과 맞춘다
        //   낱말 가운데서는 끊지 않는다 — "주무기" 속 "무기 {0}", "재사용" 속 "사용 …" 이 맞지 않게
        public System.Text.RegularExpressions.Regex Prefix => !_endsWithText ? null
            : _prefix ??= new("^" + _body + (IsHangul(Row.Korean[Row.Korean.Length - 1]) ? "(?![가-힣])" : ""), Options);
        // 숫자 자리로 시작하는 틀 ("{0}일차 {1}:{2}") 도 뒷부분과 맞춘다 — 숫자 앞에서 끊기게 한다 ("달빛 1일차 09:57")
        public System.Text.RegularExpressions.Regex Suffix => !_startsWithText && !_startsWithNumber ? null
            : _suffix ??= new((_startsWithNumber ? @"(?<![\d.,])" : IsHangul(Row.Korean[0]) ? "(?<![가-힣])" : "") + _body + "$", Options);
        static bool IsHangul(char c) => c >= '가' && c <= '힣';
        bool _startsWithNumber;
        public string Anchor;         // 가장 긴 글자 조각 — 이것이 없으면 정규식을 돌리지 않는다
        public int LiteralLength;
        public int HoleCount;
        public int[] HoleGroup;        // {n} → 정규식 그룹 번호 (같은 {n} 이 두 번 나오면 첫 자리)

        static readonly string[] Counters =
        {
            "초", "분", "시간", "일", "개", "회", "칸", "층", "명", "배", "차", "번", "중첩", "단계", "마리", "점", "골드", "턴", "%", "kg",
        };

        static bool CounterFollows(string k, int at)
        {
            foreach (string unit in Counters)
                if (string.CompareOrdinal(k, at, unit, 0, unit.Length) == 0) return true;
            return false;
        }

        public static Template TryBuild(Row row)
        {
            string k = row.Korean;
            if (k.IndexOf('{') < 0) return null;
            var pattern = new System.Text.StringBuilder();
            var literal = new System.Text.StringBuilder();
            string anchor = "";
            int literalLength = 0, groups = 0, maxHole = -1;
            var holeGroup = new Dictionary<int, int>();
            int i = 0;
            while (i < k.Length)
            {
                char c = k[i];
                if (c == '{' && i + 1 < k.Length && k[i + 1] == '{') { literal.Append('{'); i += 2; continue; }
                if (c == '}' && i + 1 < k.Length && k[i + 1] == '}') { literal.Append('}'); i += 2; continue; }
                if (c == '{')
                {
                    int close = k.IndexOf('}', i);
                    if (close < 0 || !int.TryParse(k.AsSpan(i + 1, close - i - 1), out int hole)) return null;
                    Flush();
                    groups++;
                    if (!holeGroup.ContainsKey(hole)) holeGroup[hole] = groups;
                    // "{0}초" "{0}개" — 단위가 바로 붙은 자리는 숫자만 받는다.
                    //   아니면 "{0}초" 하나가 "동작 0.3초 · 재사용 30" 을 통째로 자리로 삼킨다.
                    pattern.Append(CounterFollows(k, close + 1) ? @"([-+−]?\d[\d.,]*)" : "(.+?)");
                    maxHole = Math.Max(maxHole, hole);
                    i = close + 1;
                    continue;
                }
                literal.Append(c);
                i++;
            }
            Flush();
            if (maxHole < 0 || !ContainsKorean(anchor)) return null;

            var map = new int[maxHole + 1];
            for (int h = 0; h <= maxHole; h++) map[h] = holeGroup.TryGetValue(h, out int g) ? g : 0;
            return new Template
            {
                Row = row,
                _body = pattern.ToString(),
                _startsWithText = k.Length > 0 && !(k[0] == '{' && (k.Length < 2 || k[1] != '{')),
                _startsWithNumber = k.Length > 2 && k[0] == '{' && k[1] != '{' && k.IndexOf('}') > 0 && CounterFollows(k, k.IndexOf('}') + 1),
                _endsWithText = k.Length > 0 && !(k[k.Length - 1] == '}' && (k.Length < 2 || k[k.Length - 2] != '}')),
                Anchor = anchor,
                LiteralLength = literalLength,
                HoleCount = maxHole + 1,
                HoleGroup = map,
            };

            void Flush()
            {
                if (literal.Length == 0) return;
                string part = literal.ToString();
                pattern.Append(System.Text.RegularExpressions.Regex.Escape(part));
                literalLength += part.Length;
                if (part.Length > anchor.Length && ContainsKorean(part)) anchor = part;
                literal.Clear();
            }
        }
    }

    public bool HasEntry(string key) => TryGetRow(key, out _);

    void LoadTable()
    {
        TextAsset asset = Resources.Load<TextAsset>(TableResourcePath);
        if (asset == null)
            throw new InvalidOperationException($"Localization table not found: Resources/{TableResourcePath}.txt");

        string[] lines = asset.text.Split('\n');
        for (int lineNo = 1; lineNo < lines.Length; lineNo++)
        {
            string line = lines[lineNo].TrimEnd('\r');
            if (string.IsNullOrWhiteSpace(line) || line[0] == '#') continue;

            string[] columns = line.Split('\t');
            if (columns.Length < 6 || columns.Length > 11)
                throw new FormatException($"Localization table line {lineNo + 1} must have 6 to 11 columns.");

            string english = Decode(columns[2]);

            var row = new Row(
                Decode(columns[0]), Decode(columns[1]), english, Decode(columns[3]),
                Decode(columns[4]), Decode(columns[5]),
                columns.Length > 6  ? Decode(columns[6])  : english,
                columns.Length > 7  ? Decode(columns[7])  : english,
                columns.Length > 8  ? Decode(columns[8])  : english,
                columns.Length > 9  ? Decode(columns[9])  : english,
                columns.Length > 10 ? Decode(columns[10]) : english);
            if (string.IsNullOrEmpty(row.Key) || string.IsNullOrEmpty(row.Korean))
                throw new FormatException($"Localization table line {lineNo + 1} has an empty key or Korean value.");
            if (_byKey.ContainsKey(row.Key))
                throw new FormatException($"Duplicate localization key: {row.Key}");

            _byKey.Add(row.Key, row);
            _byKorean.TryAdd(row.Korean, row);
            AddTranslation(row.English, row);
            AddTranslation(row.Japanese, row);
            AddTranslation(row.ChineseSimplified, row);
            AddTranslation(row.ChineseTraditional, row);
            AddTranslation(row.SpanishLatinAmerica, row);
            AddTranslation(row.PortugueseBrazil, row);
            AddTranslation(row.German, row);
            AddTranslation(row.French, row);
            AddTranslation(row.Indonesian, row);
        }

        // 부분 치환 후보: 두 글자 이상 · 128자 이하 · 틀({0}) 아님 · 고유명사 아님
        //   한 글자 줄("명"·"초"·"일")은 다른 낱말 속 같은 글자까지 바꿔 버린다.
        _replaceRows.AddRange(_byKorean.Values);
        _replaceRows.RemoveAll(row => row.Korean.Length > 128 || row.Korean.Length < 2 ||
                                      row.Korean.IndexOf('{') >= 0 ||
                                      row.Key.StartsWith(ProperNounPrefix, StringComparison.Ordinal));
        _replaceRows.Sort((a, b) => b.Korean.Length.CompareTo(a.Korean.Length));

        foreach (Row row in _byKorean.Values)
        {
            Template template = Template.TryBuild(row);
            if (template != null) _templates.Add(template);
        }
        _templates.Sort((a, b) => b.LiteralLength != a.LiteralLength
            ? b.LiteralLength.CompareTo(a.LiteralLength)
            : a.HoleCount.CompareTo(b.HoleCount));

        _reverseRows.AddRange(_byKorean.Values);
        _reverseRows.RemoveAll(row => row.Korean.IndexOf('{') >= 0);
    }

    void AddTranslation(string value, Row row)
    {
        if (!string.IsNullOrEmpty(value))
            _byTranslation.TryAdd(value, row);
    }

    string GetAndRemember(string key, GameLanguage language)
    {
        if (!TryGetRow(key, out Row row)) return key;

        string result = Value(row, language);
        // 원문으로 키를 기억한다 — 기호 키 줄의 한국어가 다른 줄의 한국어 키와 같을 수 있다 (Project_K_004 수정 이식)
        Remember(result, row.Key);
        return result;
    }

    object[] SourceArgs(object[] args)
    {
        var result = new object[args.Length];
        for (int i = 0; i < args.Length; i++)
            result[i] = args[i] is string value ? SourceForRendered(value) : args[i];
        return result;
    }

    object[] TranslateArgs(object[] sourceArgs, GameLanguage language)
    {
        var result = new object[sourceArgs.Length];
        for (int i = 0; i < sourceArgs.Length; i++)
            result[i] = sourceArgs[i] is string value ? LocalizeText(value, language) : sourceArgs[i];
        return result;
    }

    string LocalizeText(string source, GameLanguage language)
    {
        if (TryGetRow(source, out Row exact)) return Value(exact, language);
        if (language == GameLanguage.Korean || !ContainsKorean(source)) return source;
        return Translate(source, language, 0);
    }

    void Remember(string rendered, string source)
    {
        if (rendered == source || !HasLetters(rendered)) return;
        if (_renderedSources.Count >= 8192) _renderedSources.Clear();
        _renderedSources[rendered] = source;
    }

    bool TryGetRow(string key, out Row row)
        => _byKey.TryGetValue(key, out row) || _byKorean.TryGetValue(key, out row);

    static string Value(Row row, GameLanguage language)
    {
        string value = language switch
        {
            GameLanguage.Korean => row.Korean,
            GameLanguage.Japanese => row.Japanese,
            GameLanguage.ChineseSimplified => row.ChineseSimplified,
            GameLanguage.ChineseTraditional => row.ChineseTraditional,
            GameLanguage.SpanishLatinAmerica => row.SpanishLatinAmerica,
            GameLanguage.PortugueseBrazil => row.PortugueseBrazil,
            GameLanguage.German => row.German,
            GameLanguage.French => row.French,
            GameLanguage.Indonesian => row.Indonesian,
            _ => row.English,
        };
        return string.IsNullOrEmpty(value) ? row.English : value;
    }

    static GameLanguage DeviceLanguage(SystemLanguage language)
        => language switch
        {
            SystemLanguage.Korean   => GameLanguage.Korean,
            SystemLanguage.Japanese => GameLanguage.Japanese,
            SystemLanguage.ChineseSimplified => GameLanguage.ChineseSimplified,
            SystemLanguage.ChineseTraditional => GameLanguage.ChineseTraditional,
            SystemLanguage.Spanish => GameLanguage.SpanishLatinAmerica,
            SystemLanguage.Portuguese => GameLanguage.PortugueseBrazil,
            SystemLanguage.German => GameLanguage.German,
            SystemLanguage.French => GameLanguage.French,
            SystemLanguage.Indonesian => GameLanguage.Indonesian,
            _ => GameLanguage.English,
        };

    static GameLanguage ParseLanguage(string value)
        => Enum.TryParse(value, out GameLanguage language) ? language : GameLanguage.English;

    static bool ContainsKorean(string value)
    {
        for (int i = 0; i < value.Length; i++)
            if (value[i] is >= '\uac00' and <= '\ud7a3') return true;
        return false;
    }

    static bool HasLetters(string value)
    {
        if (string.IsNullOrEmpty(value)) return false; // TMP created at runtime reports its text before it is set
        foreach (char c in value)
            if (char.IsLetter(c)) return true;
        return false;
    }

    static string Decode(string value)
        => value.Replace("\\n", "\n").Replace("\\t", "\t");

    void SaveLanguage()
    {
        PlayerPrefs.SetString(LanguagePrefKey, _language.ToString());
        PlayerPrefs.Save();
    }

    void SortReverseRows()
        => _reverseRows.Sort((a, b) =>
            Value(b, _language).Length.CompareTo(Value(a, _language).Length));

    readonly struct Row
    {
        public readonly string Key;
        public readonly string Korean;
        public readonly string English;
        public readonly string Japanese;
        public readonly string ChineseSimplified;
        public readonly string ChineseTraditional;
        public readonly string SpanishLatinAmerica;
        public readonly string PortugueseBrazil;
        public readonly string German;
        public readonly string French;
        public readonly string Indonesian;

        public Row(
            string key,
            string korean,
            string english,
            string japanese,
            string chineseSimplified,
            string chineseTraditional,
            string spanishLatinAmerica,
            string portugueseBrazil,
            string german,
            string french,
            string indonesian)
        {
            Key     = key;
            Korean  = korean;
            English = english;
            Japanese = japanese;
            ChineseSimplified = chineseSimplified;
            ChineseTraditional = chineseTraditional;
            SpanishLatinAmerica = spanishLatinAmerica;
            PortugueseBrazil = portugueseBrazil;
            German = german;
            French = french;
            Indonesian = indonesian;
        }
    }
}
