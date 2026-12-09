using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using VRC.SDK3.Components;

// プレイヤーの機体の座席（VRCStation）の「Disable Station Exit」を全部オンにする
//  オフだと、デスクトップで Space（撃つ）を押した時に VRChat の標準の動きで座席から降りてしまう
//  （降りるのは controller が Enter / VR のジャンプで自分で行う）
//  Tools/機体の座席から勝手に降りないようにする、または Backup_flight/run_station.flag。結果は Backup_flight/station_report.txt
[InitializeOnLoad]
public static class StationExitFix
{
    const string FlagPath = "Backup_flight/run_station.flag";
    static StationExitFix() { EditorApplication.delayCall += TryFlag; }
    static void TryFlag()
    {
        if (!File.Exists(FlagPath)) return;
        if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || EditorApplication.isUpdating) { EditorApplication.delayCall += TryFlag; return; }
        File.Delete(FlagPath);
        Run();
    }

    [MenuItem("Tools/機体の座席から勝手に降りないようにする")]
    public static void Run()
    {
        var log = new StringBuilder();
        int fixedN = 0, okN = 0;
        foreach (var c in Object.FindObjectsOfType<controller>(true))
        {
            var st = c.GetComponent<VRCStation>();
            if (st == null) continue;
            string name = c.car != null ? c.car.name : c.name;
            if (st.disableStationExit) { okN++; continue; }
            Undo.RecordObject(st, "Station exit");
            st.disableStationExit = true;
            EditorUtility.SetDirty(st);
            PrefabUtility.RecordPrefabInstancePropertyModifications(st);
            log.AppendLine("直した: " + name + "（Disable Station Exit がオフだった）");
            fixedN++;
        }
        foreach (var g in Object.FindObjectsOfType<GunnerStation>(true))
        {
            var st = g.GetComponent<VRCStation>();
            if (st == null || st.disableStationExit) continue;
            Undo.RecordObject(st, "Station exit"); st.disableStationExit = true; EditorUtility.SetDirty(st);
            PrefabUtility.RecordPrefabInstancePropertyModifications(st);
            log.AppendLine("直した: ガンナー席 " + g.name);
            fixedN++;
        }
        log.AppendLine("もともとオン: " + okN + " 席 / 直した: " + fixedN + " 席");
        if (fixedN > 0) { var sc = EditorSceneManager.GetActiveScene(); EditorSceneManager.MarkSceneDirty(sc); log.AppendLine("シーン保存: " + (EditorSceneManager.SaveScene(sc) ? "OK" : "失敗")); }
        log.AppendLine("DONE");
        Directory.CreateDirectory("Backup_flight");
        File.WriteAllText("Backup_flight/station_report.txt", log.ToString());
    }
}
