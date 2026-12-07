using UnityEngine;
using UnityEngine.UI;

namespace SoulMercenaries
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Image))]
    public sealed class SoulTitleLogo : MonoBehaviour
    {
        Image image;
        Sprite korean, english;
        LocalizationManager localization;

        void Awake()
        {
            image = GetComponent<Image>();
            korean = Resources.Load<Sprite>("Title/soul_vessel_ko");
            english = Resources.Load<Sprite>("Title/soul_vessel_en");
        }

        void OnEnable()
        {
            localization = LocalizationManager.Instance;
            localization.LanguageChanged += Refresh;
            Refresh();
        }

        void OnDisable() => localization.LanguageChanged -= Refresh;

        void Refresh()
        {
            var language = GetComponentInParent<SoulSplashView>() != null ? localization.SplashLanguage : localization.CurrentLanguage;
            image.sprite = language == GameLanguage.Korean ? korean : english;
        }
    }
}
