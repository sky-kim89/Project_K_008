namespace Vessel.View
{
    using System;
    using System.IO;
    using UnityEngine;
    using Vessel.Core.Meta;

    /// <summary>
    /// 자체 저장 파일 (기획서 11.2-18·12.8, 계획 M4): Application.persistentDataPath/vessel_save.json.
    /// 원작 UserDataManager·SaveKey는 쓰지 않음(원작 파일을 고쳐야 해서). 문자열 변환은 코어 SaveCodec.
    /// 쓰기 전에 지금 파일을 .bak으로 복사, 새 내용은 .tmp에 쓴 뒤 바꿔 끼움(쓰다 꺼져도 둘 중 하나는 남게).
    /// 읽기 실패 → .bak 시도 → 그것도 실패면 새 저장(깨진 파일은 .broken으로 남겨 둠 — S01 "백업 복구 / 새로 시작"은 M5 화면).
    /// </summary>
    public static class SaveFile
    {
        public const string FileName = "vessel_save.json";

        public enum LoadStatus { New, Loaded, FromBackup, Failed }

        public static string MainPath { get { return Path.Combine(Application.persistentDataPath, FileName); } }
        public static string BackupPath { get { return MainPath + ".bak"; } }

        public static MetaState Load(out LoadStatus status)
        {
            string main = MainPath, bak = BackupPath;
            if (!File.Exists(main) && !File.Exists(bak))
            {
                status = LoadStatus.New;
                return MetaState.NewGame();
            }
            try
            {
                status = LoadStatus.Loaded;
                return SaveCodec.Load(File.ReadAllText(main));
            }
            catch (Exception e)
            {
                Debug.LogWarning("[Vessel] 저장을 읽지 못함 → 백업 시도: " + e.Message);
            }
            try
            {
                MetaState m = SaveCodec.Load(File.ReadAllText(bak));
                status = LoadStatus.FromBackup;
                return m;
            }
            catch (Exception e)
            {
                Debug.LogWarning("[Vessel] 백업도 읽지 못함 → 새 저장: " + e.Message);
            }
            try { if (File.Exists(main)) File.Copy(main, main + ".broken", true); } catch (Exception) { }
            status = LoadStatus.Failed;
            return MetaState.NewGame();
        }

        public static bool Save(MetaState m)
        {
            string main = MainPath, tmp = main + ".tmp";
            try
            {
                string text = SaveCodec.Save(m);
                Directory.CreateDirectory(Path.GetDirectoryName(main));
                File.WriteAllText(tmp, text);
                if (File.Exists(main))
                {
                    File.Copy(main, BackupPath, true);
                    File.Delete(main);
                }
                File.Move(tmp, main);
                return true;
            }
            catch (Exception e)
            {
                Debug.LogWarning("[Vessel] 저장 실패: " + e.Message);
                return false;
            }
        }
    }
}
