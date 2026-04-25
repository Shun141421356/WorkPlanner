using System;
using System.Collections.Generic;
using System.IO;
using Newtonsoft.Json;
using WorkPlanApp.Models;

namespace WorkPlanApp.Services
{
    public static class TemplateService
    {
        // テンプレート保存ディレクトリ（exeと同じフォルダ内の Templates\）
        // → USBや共有フォルダにアプリを置くだけで配布・共有が可能
        private static readonly string TemplateDir = Path.Combine(
            AppContext.BaseDirectory, "Templates");

        static TemplateService()
        {
            Directory.CreateDirectory(TemplateDir);
        }

        // 保存済みテンプレート一覧を返す
        public static List<TemplateEntry> GetTemplates()
        {
            var result = new List<TemplateEntry>();
            foreach (var file in Directory.GetFiles(TemplateDir, "*.json"))
            {
                var name = Path.GetFileNameWithoutExtension(file);
                var info = new FileInfo(file);
                result.Add(new TemplateEntry
                {
                    Name = name,
                    FilePath = file,
                    SavedAt = info.LastWriteTime.ToString("yyyy/MM/dd HH:mm")
                });
            }
            result.Sort((a, b) => string.Compare(b.SavedAt, a.SavedAt, StringComparison.Ordinal));
            return result;
        }

        // テンプレートを保存
        public static void SaveTemplate(WorkPlan plan, string templateName)
        {
            var copy = DeepCopy(plan);
            copy.TemplateName = templateName;
            copy.SavedAt = DateTime.Now.ToString("yyyy/MM/dd HH:mm");
            var filePath = Path.Combine(TemplateDir, SanitizeFileName(templateName) + ".json");
            var json = JsonConvert.SerializeObject(copy, Formatting.Indented);
            File.WriteAllText(filePath, json, System.Text.Encoding.UTF8);
        }

        // テンプレートを読み込む
        public static WorkPlan? LoadTemplate(string filePath)
        {
            if (!File.Exists(filePath)) return null;
            var json = File.ReadAllText(filePath, System.Text.Encoding.UTF8);
            return JsonConvert.DeserializeObject<WorkPlan>(json);
        }

        // テンプレートを削除
        public static void DeleteTemplate(string filePath)
        {
            if (File.Exists(filePath))
                File.Delete(filePath);
        }

        // ファイル名に使えない文字を除去
        private static string SanitizeFileName(string name)
        {
            foreach (char c in Path.GetInvalidFileNameChars())
                name = name.Replace(c, '_');
            return name;
        }

        // ディープコピー（写真のBase64を含む）
        private static WorkPlan DeepCopy(WorkPlan plan)
        {
            var json = JsonConvert.SerializeObject(plan);
            return JsonConvert.DeserializeObject<WorkPlan>(json)!;
        }
    }

    public class TemplateEntry
    {
        public string Name { get; set; } = "";
        public string FilePath { get; set; } = "";
        public string SavedAt { get; set; } = "";
    }
}
