using System.Collections.Generic;

namespace WorkPlanApp.Models
{
    public class WorkPlan
    {
        public string Title { get; set; } = "作業計画書";
        public DcInfo DcInfo { get; set; } = new();
        public List<ChecklistItem> Checklist { get; set; } = new();
        public List<WorkStep> Steps { get; set; } = new();
        public List<RackInfo> Racks { get; set; } = new();
        public List<DeviceInfo> Devices { get; set; } = new();
        // 接続情報はペア単位で一元管理
        public List<DeviceLink> Connections { get; set; } = new();
        public string? SavedAt { get; set; }
        public string? TemplateName { get; set; }
    }

    public class DcInfo
    {
        public string DcName { get; set; } = "";
        public string WorkDateTime { get; set; } = "";
        public string Worker { get; set; } = "";
        public string Approver { get; set; } = "";
        public string Summary { get; set; } = "";
        public string FloorZone { get; set; } = "";
        public string Emergency { get; set; } = "";
    }

    public class ChecklistItem
    {
        public string Name { get; set; } = "";
        public string Quantity { get; set; } = "1個";
        public bool Checked { get; set; } = false;
    }

    public class WorkStep
    {
        public int Order { get; set; }
        public string Description { get; set; } = "";
    }

    public class RackInfo
    {
        public string RackId { get; set; } = "";
        public string Name { get; set; } = "";
        public string Memo { get; set; } = "";
        public List<PhotoItem> Photos { get; set; } = new();
    }

    // ペア単位の接続情報（重複なし）
    public class DeviceLink
    {
        public string DeviceA { get; set; } = "";      // 一方のデバイス名
        public string PortA { get; set; } = "";        // DeviceA 側ポート
        public string DeviceB { get; set; } = "";      // もう一方のデバイス名
        public string PortB { get; set; } = "";        // DeviceB 側ポート
        public string Memo { get; set; } = "";         // ケーブル種別・備考
    }

    public class DeviceInfo
    {
        public string DeviceName { get; set; } = "";
        public string ModelSerial { get; set; } = "";
        public string PortInfo { get; set; } = "";
        public string Memo { get; set; } = "";
        public List<PhotoItem> Photos { get; set; } = new();
        // 旧 Connections は削除（後方互換のため残すが使用しない）
        [Newtonsoft.Json.JsonIgnore]
        public List<object> Connections { get; set; } = new();
    }

    public class PhotoItem
    {
        public string FilePath { get; set; } = "";
        public string? AnnotatedBase64 { get; set; }
        public string Caption { get; set; } = "";
        public string GetDisplayPath() =>
            !string.IsNullOrEmpty(AnnotatedBase64) ? AnnotatedBase64 : FilePath;
    }
}
