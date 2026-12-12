namespace Vessel.Bridge
{
    using System.Collections.Generic;
    using UnityEngine;

    /// <summary>
    /// 소리 (기획서 12.6·12.7). 원작 효과음 44·배경음 5 파일을 그대로 쓰되, 재생은 이 장면 전용 AudioSource 풀로 함.
    /// 원작 AudioManager를 안 쓴 이유: 클립을 인스펙터 배열로 들고 있어(Audio/AudioManager.cs 23~31행 주석·51·54행)
    /// 이 장면에서는 비어 있고, 음량·끄기를 원작 BattleSettingsData에서 읽어(같은 파일 148~152·160~165행) 우리 설정(S16)이 안 먹음.
    /// 예산 발상(키마다 간격·한 프레임 수 제한, 초과분은 버림)은 같은 파일 70~110행 방식을 따름.
    /// 소리 이름 → 파일 이름·예산은 AssetTable(순수 C#, 테스트로 파일 존재 검사).
    /// 클립이 없으면 조용히 넘어감(카탈로그를 안 만들었어도 게임은 돎).
    /// </summary>
    public sealed class AudioBridge
    {
        const int Voices = 16;
        readonly VesselAssets catalog;
        readonly AudioSource[] voices = new AudioSource[Voices];
        readonly AudioSource bgmA, bgmB;
        AudioSource bgmNow;
        string bgmName;
        float bgmFade;                    // 0→1 (새 곡으로 넘어가는 중)
        readonly Dictionary<string, float> lastPlayed = new Dictionary<string, float>();
        readonly Dictionary<string, int> playedThisFrame = new Dictionary<string, int>();
        readonly Dictionary<string, AudioClip> clipCache = new Dictionary<string, AudioClip>();
        int frame = -1, next;

        public float Master = 1f, Music = 0.7f, Effects = 0.8f;

        public AudioBridge(Transform parent, VesselAssets assets)
        {
            catalog = assets;
            var go = new GameObject("VesselAudio");
            go.transform.SetParent(parent, false);
            for (int i = 0; i < Voices; i++)
            {
                voices[i] = go.AddComponent<AudioSource>();
                voices[i].playOnAwake = false;
                voices[i].spatialBlend = 0f;
            }
            bgmA = go.AddComponent<AudioSource>();
            bgmB = go.AddComponent<AudioSource>();
            foreach (var b in new[] { bgmA, bgmB }) { b.playOnAwake = false; b.loop = true; b.spatialBlend = 0f; b.volume = 0f; }
            bgmNow = bgmA;
        }

        AudioClip Clip(string cue)
        {
            AudioClip c;
            if (clipCache.TryGetValue(cue, out c)) return c;
            c = catalog != null ? (catalog.Sfx(cue) ?? catalog.Sfx(AssetTable.SfxFile(cue))) : null;
            clipCache[cue] = c;
            return c;
        }

        /// <summary>효과음 한 번. cue = 코어 SfxKey("SKILL_Meteor") 또는 별명("levelup"). 예산을 넘으면 버림.</summary>
        public void Play(string cue, float volumeScale = 1f)
        {
            if (string.IsNullOrEmpty(cue) || Master <= 0f || Effects <= 0f) return;
            AudioClip clip = Clip(cue);
            if (clip == null) return;
            float vol, gap; int perFrame;
            AssetTable.Budget(cue, out vol, out gap, out perFrame);
            float now = Time.unscaledTime;
            if (Time.frameCount != frame) { frame = Time.frameCount; playedThisFrame.Clear(); }
            int n;
            playedThisFrame.TryGetValue(cue, out n);
            if (n >= perFrame) return;
            float last;
            if (n == 0 && lastPlayed.TryGetValue(cue, out last) && now - last < gap) return;
            playedThisFrame[cue] = n + 1;
            lastPlayed[cue] = now;
            AudioSource src = voices[next];
            next = (next + 1) % Voices;
            src.PlayOneShot(clip, Mathf.Clamp01(vol * volumeScale * Master * Effects));
        }

        /// <summary>배경음 바꾸기(같은 곡이면 무시). 0.8초 동안 엇갈려 넘어감. null이면 끔.</summary>
        public void PlayBgm(string name)
        {
            if (name == bgmName) return;
            bgmName = name;
            AudioClip clip = catalog != null ? catalog.Bgm(name) : null;
            AudioSource other = bgmNow == bgmA ? bgmB : bgmA;
            other.Stop();
            other.clip = clip;
            other.volume = 0f;
            if (clip != null) other.Play();
            bgmNow = other;
            bgmFade = 0f;
        }

        /// <summary>매 프레임: 배경음 음량(설정)·엇갈림.</summary>
        public void Update()
        {
            bgmFade = Mathf.Min(1f, bgmFade + Time.unscaledDeltaTime / 0.8f);
            float target = 0.5f * Master * Music;
            AudioSource old = bgmNow == bgmA ? bgmB : bgmA;
            bgmNow.volume = target * bgmFade;
            old.volume = target * (1f - bgmFade);
            if (bgmFade >= 1f && old.isPlaying) old.Stop();
        }
    }
}
