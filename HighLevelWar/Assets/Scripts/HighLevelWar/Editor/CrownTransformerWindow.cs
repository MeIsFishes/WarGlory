using System;
using System.Diagnostics;
using System.IO;
using System.Text;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEngine;

namespace HighLevelWar.Editor
{
    public static class CrownTransformerWindow
    {
        static string Project => Directory.GetParent(Application.dataPath).FullName;

        [MenuItem("Crown/Transformer")]
        public static void Open()
        {
            MigratePreferences();
            string launcher = Path.Combine(Project, "Assets/Scripts/HighLevelWar/Simulation/TransformerForecast~/Desktop/StartConsole.cmd");
            try
            {
                if (!File.Exists(launcher)) throw new FileNotFoundException("找不到桌面控制台的启动脚本。", launcher);
                using var process = Process.Start(new ProcessStartInfo(launcher) {
                    WorkingDirectory = Project, UseShellExecute = true, WindowStyle = ProcessWindowStyle.Hidden
                });
            }
            catch (Exception error) { EditorUtility.DisplayDialog("Transformer 训练控制台", error.Message, "关闭"); }
        }

        [InitializeOnLoadMethod]
        static void MigratePreferences()
        {
            string file = Path.Combine(Project, "UserSettings/TransformerConsole.json");
            if (File.Exists(file)) return;
            string key = "Crown.Transformer." + Project;
            if (!EditorPrefs.HasKey(key) && !EditorPrefs.HasKey(key + ".job")) return;
            string tmp = file + "." + Guid.NewGuid().ToString("N") + ".tmp";
            try
            {
                var state = new JObject {
                    ["settings"] = JToken.Parse(EditorPrefs.GetString(key, "null")),
                    ["job"] = JToken.Parse(EditorPrefs.GetString(key + ".job", "null"))
                };
                Directory.CreateDirectory(Path.GetDirectoryName(file));
                File.WriteAllText(tmp, state.ToString(), new UTF8Encoding(false));
                if (!File.Exists(file)) File.Move(tmp, file);
            }
            catch (IOException) when (File.Exists(file)) { }
            catch (Exception error) { UnityEngine.Debug.LogWarning("Transformer 控制台旧设置迁移失败。" + error.Message); }
            finally { if (File.Exists(tmp)) File.Delete(tmp); }
        }
    }
}
