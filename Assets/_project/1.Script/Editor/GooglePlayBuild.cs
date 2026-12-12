using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Android;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using Unity.Android.Types;
using Unity.Notifications;
using UnityEngine;

// ============================================================
//  GooglePlayBuild.cs  [Editor]  (Project_K_004 · Project_K_001 출시 패치 이식, 2026-12-07)
//  Google Play 업로드용 AAB 를 한 번에 만든다.
//    Tools > Project K > 출시 설정 > Google Play AAB 빌드
//
//  하는 일
//    1. ReleasePlayerSettings.ApplyGooglePlay() — IL2CPP · ARM64 · API 26~36 · AAB · Release
//    2. 이 게임 고유값 — 패키지 이름 · 회사 · 앱 이름 · 버전 · 아이콘 · 업로드 키 서명 · 네이티브 심볼(AAB 안에)
//    3. Builds/GooglePlay/SoulVessel_<버전>_<versionCode>.aab 로 빌드
//    4. 성공하면 versionCode 를 1 올려 둔다 (Play 는 올릴 때마다 더 큰 값을 요구한다)
//
//  ⚠ 업로드 키는 프로젝트 루트 Keystore/ 에 있다 (.gitignore — 커밋 금지, 따로 백업).
//    2026-12-07 에 이 게임 전용으로 새로 만들었다 (PKCS12 · 별칭 upload · RSA 2048 · 10,000일 ·
//    SHA-256 D7:88:08:8F:…:C6:12). Unity 는 키 비밀번호를 저장하지 않으므로
//    Build Settings 창에서 손으로 빌드하지 말고 이 메뉴를 쓸 것.
//  ⚠ 패키지 이름은 Play 에 처음 올린 뒤로 바꿀 수 없다 (옛 개발용 com.Kim_Sky.Project_K_002).
//  앱 이름 — 한국어 홈 화면 이름은 Plugins/Android/AppName.androidlib/res/values-ko ("소울 베슬"),
//    그 밖 언어는 Product Name("Soul Vessel"). 알림 제목은 번역표 Notification.Title.
//    ⚠ Product Name 을 바꾸면 PC 세이브 폴더(persistentDataPath)도 바뀐다.
// ============================================================

public static class GooglePlayBuild
{
    public const string PackageName = "com.FunFunGames.SoulVessel";   // ⚠ 첫 업로드 뒤로 못 바꾼다
    public const string CompanyName = "FunFunGames";
    public const string ProductName = "Soul Vessel";
    public const string FirstReleaseVersion = "0.9.0";
    public const string IconPath = "Assets/_project/3.Textures/AppIcon/app_icon_v2.png";

    const string PropsPath = "Keystore/keystore.properties";
    const string OutDir    = "Builds/GooglePlay";

    [MenuItem(ProjectKMenu.Release + "Google Play AAB 빌드", priority = ProjectKMenu.ReleasePrio + 50)]
    static void BuildMenu()
    {
        Apply();
        ApplyKeystore(required: true);
        AssetDatabase.SaveAssets();
        ReleasePlayerSettings.Validate();

        int code = PlayerSettings.Android.bundleVersionCode;
        string path = $"{OutDir}/SoulVessel_{PlayerSettings.bundleVersion}_{code}.aab";
        Directory.CreateDirectory(OutDir);

        var options = new BuildPlayerOptions
        {
            scenes           = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray(),
            locationPathName = path,
            target           = BuildTarget.Android,
            targetGroup      = BuildTargetGroup.Android,
            options          = BuildOptions.None,
        };

        BuildReport report = BuildPipeline.BuildPlayer(options);
        if (report.summary.result != BuildResult.Succeeded)
        {
            Debug.LogError($"[Google Play] 빌드 실패 ({report.summary.result}) — 콘솔의 첫 에러를 볼 것.");
            return;
        }

        PlayerSettings.Android.bundleVersionCode = code + 1;
        AssetDatabase.SaveAssets();

        double mb = report.summary.totalSize / (1024.0 * 1024.0);
        Debug.Log($"[Google Play] {path} ({mb:F1} MB, versionCode {code}) — 다음 빌드는 versionCode {code + 1}.");
        EditorUtility.RevealInFinder(path);
    }

    /// <summary>빌드 없이 설정만 적용한다 (Player Settings 를 확인하고 싶을 때).</summary>
    [MenuItem(ProjectKMenu.Release + "Google Play 설정만 적용 (빌드 안 함)", priority = ProjectKMenu.ReleasePrio + 51)]
    public static void Apply()
    {
        ReleasePlayerSettings.ApplyGooglePlay();
        ApplyAndroidNotificationDefaults();

        PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, PackageName);
        PlayerSettings.companyName = CompanyName;
        PlayerSettings.productName = ProductName;
        if (PlayerSettings.bundleVersion == "0.0.1") PlayerSettings.bundleVersion = FirstReleaseVersion;
        ApplyIcon();

        // Android 16(API 36) 은 대화면에서 방향 고정을 무시한다 — 게임 카테고리면 예외다.
        // ProjectSettings 의 androidAppCategory: 3 (Game) 으로 이미 켜져 있다.

        // 네이티브 크래시 스택을 Play Console 에서 읽도록 심볼 표를 AAB 안에 넣는다.
        UserBuildSettings.DebugSymbols.level  = DebugSymbolLevel.SymbolTable;
        UserBuildSettings.DebugSymbols.format = DebugSymbolFormat.IncludeInBundle;

        // 설정만 적용할 때는 키가 없어도 멈추지 않는다 — 빌드(BuildMenu)는 반드시 요구한다
        ApplyKeystore(required: false);
        AssetDatabase.SaveAssets();
        Debug.Log($"[Google Play] {PackageName} · {PlayerSettings.productName} · {PlayerSettings.bundleVersion} ({PlayerSettings.Android.bundleVersionCode}) 설정 적용.");
    }

    [MenuItem(ProjectKMenu.Release + "출시 설정 점검", priority = ProjectKMenu.ReleasePrio + 30)]
    static void ValidateMenu() => ReleasePlayerSettings.Validate();

    public static void ApplyAndroidNotificationDefaults()
    {
        NotificationSettings.AndroidSettings.RescheduleOnDeviceRestart = true;
        NotificationSettings.AndroidSettings.ExactSchedulingOption =
            AndroidExactSchedulingOption.ExactWhenAvailable;
    }

    // 기본 아이콘 하나만 넣는다 — 유니티가 Android 크기(레거시·라운드)를 모두 이것으로 만든다 (Project_K_001 · 004 와 같다).
    static void ApplyIcon()
    {
        AssetDatabase.ImportAsset(IconPath);
        var icon = AssetDatabase.LoadAssetAtPath<Texture2D>(IconPath);
        if (icon == null)
        {
            Debug.LogWarning($"[Google Play] 아이콘을 찾지 못했다: {IconPath}");
            return;
        }
        PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { icon }, IconKind.Any);
    }

    static void ApplyKeystore(bool required)
    {
        if (!File.Exists(PropsPath))
        {
            string msg = $"[Google Play] {PropsPath} 가 없다 — 업로드 키스토어 백업본을 프로젝트 루트 Keystore/ 에 되돌려 놓을 것.";
            if (required) throw new BuildFailedException(msg);
            Debug.LogWarning(msg + " (설정은 적용했다 — 빌드 전에 넣을 것)");
            return;
        }

        var props = File.ReadAllLines(PropsPath)
            .Where(l => l.Length > 0 && l[0] != '#' && l.Contains('='))
            .ToDictionary(l => l[..l.IndexOf('=')].Trim(), l => l[(l.IndexOf('=') + 1)..].Trim());

        PlayerSettings.Android.useCustomKeystore = true;
        PlayerSettings.Android.keystoreName = Path.GetFullPath(Path.Combine("Keystore", props["storeFile"]));
        PlayerSettings.Android.keystorePass = props["storePassword"];
        PlayerSettings.Android.keyaliasName = props["keyAlias"];
        PlayerSettings.Android.keyaliasPass = props["keyPassword"];
    }
}
