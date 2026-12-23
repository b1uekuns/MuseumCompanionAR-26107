using System.IO;
using UnityEditor;
using UnityEngine;
using Vuforia;

namespace MuseumCompanion.EditorTools
{
    /// <summary>
    /// Gán Vuforia license key từ file Tools/vuforia_license.txt (file này KHÔNG commit, xem .gitignore).
    /// Mỗi thành viên tự tạo file với key của nhóm, hoặc dán key trong Vuforia Engine Configuration.
    /// </summary>
    public static class VuforiaSetup
    {
        const string KeyFile = "Tools/vuforia_license.txt";

        [MenuItem("Museum/Setup/Apply Vuforia license (from Tools/vuforia_license.txt)", priority = 24)]
        public static void ApplyLicense()
        {
            if (!File.Exists(KeyFile)) { Debug.LogError($"[VuforiaSetup] Không thấy {KeyFile}"); return; }
            string key = File.ReadAllText(KeyFile).Trim();
            var cfg = VuforiaConfiguration.Instance;
            cfg.Vuforia.LicenseKey = key;
            if (string.IsNullOrEmpty(AssetDatabase.GetAssetPath(cfg)))
            {
                Directory.CreateDirectory("Assets/Resources");
                AssetDatabase.CreateAsset(cfg, "Assets/Resources/VuforiaConfiguration.asset");
            }
            EditorUtility.SetDirty(cfg);
            AssetDatabase.SaveAssets();
            Debug.Log($"[VuforiaSetup] Đã gán license key ({key.Length} ký tự) vào {AssetDatabase.GetAssetPath(cfg)}");
        }

        /// <summary>Xóa key khỏi VuforiaConfiguration.asset để repo public không chứa key (BuildScript gán lại lúc build).</summary>
        [MenuItem("Museum/Setup/Clear Vuforia license from project", priority = 25)]
        public static void ClearLicense()
        {
            var cfg = VuforiaConfiguration.Instance;
            cfg.Vuforia.LicenseKey = "";
            EditorUtility.SetDirty(cfg);
            AssetDatabase.SaveAssets();
            // Vuforia còn lưu một bản mã hóa (ufoLicenseKey): xóa thẳng trong file YAML
            string path = AssetDatabase.GetAssetPath(cfg);
            if (!string.IsNullOrEmpty(path))
            {
                var text = System.Text.RegularExpressions.Regex.Replace(File.ReadAllText(path),
                    @"^(\s*(?:vuforiaLicenseKey|ufoLicenseKey):).*$", "$1 ", System.Text.RegularExpressions.RegexOptions.Multiline);
                File.WriteAllText(path, text);
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            }
            Debug.Log("[VuforiaSetup] Đã xóa license key khỏi project.");
        }

        public static bool HasKeyFile => File.Exists(KeyFile) && File.ReadAllText(KeyFile).Trim().Length > 0;

        /// <summary>Batchmode: cài scene Vuforia (lần 2) + gán license + test.</summary>
        public static void RunAll()
        {
            ProjectSetup.InstallVuforiaScene();
            ApplyLicense();
            CoreSmokeTest.Run();
        }
    }
}
