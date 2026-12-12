using UnityEngine;

// ============================================================
//  BackButtonHandler.cs
//  Android 뒤로가기 버튼 (PC 에서는 Esc — 유니티가 같은 키로 준다).
//  (Project_K_004 · Project_K_001 에서 이식 — 2026-12-07. 이 게임의 팝업·세이브에 맞췄다)
//
//  ■ 누르면 일어나는 일 — 위에서부터 먼저 맞는 것 하나
//    ① 팝업이 떠 있다   맨 위 팝업을 닫는다 — 바깥 클릭과 같다 (BlockBackgroundClose 면 아무 일도 없다)
//    ② 그 밖           Android: "한 번 더 누르면 종료" 안내 → 2초 안에 다시 누르면 저장하고 종료
//                      PC     : 아무 일도 없다 (창을 닫는 것이 종료다)
//
//  씬에 놓지 않는다 — 앱 시작 때 스스로 만들어져 씬이 바뀌어도 남는다.
// ============================================================

public sealed class BackButtonHandler : MonoBehaviour
{
    /// <summary>첫 뒤로가기 뒤 이 시간(초) 안에 다시 눌러야 종료된다. Android 짧은 토스트와 같은 길이.</summary>
    const float ExitConfirmSeconds = 2f;

    static int _consumedFrame = -1;

    float _exitArmedUntil;

    /// <summary>이번 프레임의 뒤로가기는 내가 썼다 — 같은 키를 직접 읽는 쪽이 생기면 그쪽이 부른다.</summary>
    public static void Consume() => _consumedFrame = Time.frameCount;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Install()
    {
        _consumedFrame = -1;

        var go = new GameObject("[BackButton]");
        DontDestroyOnLoad(go);
        go.AddComponent<BackButtonHandler>();
    }

    // LateUpdate — 같은 키를 Update 에서 읽는 쪽이 먼저 Consume 할 수 있게
    void LateUpdate()
    {
        if (!Input.GetKeyDown(KeyCode.Escape)) return;
        if (_consumedFrame == Time.frameCount) return;

        var popups = PopupManager.Instance;
        if (popups != null && popups.HasAnyOpen)
        {
            var top = popups.Top;
            if (top != null && !top.BlockBackgroundClose) popups.CloseTop();
            return;
        }

        ConfirmExit();
    }

    void ConfirmExit()
    {
        if (Application.platform != RuntimePlatform.Android) return;

        if (Time.unscaledTime < _exitArmedUntil)
        {
            if (SoulMercenaries.SoulCampaign.Current != null)
                SoulMercenaries.SoulSave.Save(SoulMercenaries.SoulCampaign.Current, immediate: true);
            UserDataManager.Instance.SaveAll();
            Application.Quit();
            return;
        }

        _exitArmedUntil = Time.unscaledTime + ExitConfirmSeconds;
        ShowToast(LocalizationManager.Instance.Get("한 번 더 누르면 종료됩니다"));
    }

    /// <summary>Android 기본 토스트 (짧게). UI 스레드에서만 띄울 수 있다.</summary>
    static void ShowToast(string message)
    {
#if UNITY_ANDROID
        using var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
        var activity = player.GetStatic<AndroidJavaObject>("currentActivity");

        activity.Call("runOnUiThread", new AndroidJavaRunnable(() =>
        {
            // ⚠ C# string 을 그대로 넘기면 makeText(Context, String, int) 를 찾다가 실패한다
            //   (실제 서명은 CharSequence) — java.lang.String 객체로 감싸 넘긴다
            using var toastClass = new AndroidJavaClass("android.widget.Toast");
            using var text       = new AndroidJavaObject("java.lang.String", message);
            using var toast      = toastClass.CallStatic<AndroidJavaObject>(
                "makeText", activity, text, toastClass.GetStatic<int>("LENGTH_SHORT"));
            toast.Call("show");
        }));
#endif
    }
}
