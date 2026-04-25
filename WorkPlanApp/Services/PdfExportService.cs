using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using WorkPlanApp.Models;

namespace WorkPlanApp.Services
{
    public static class PdfExportService
    {
        // QuestPDF ライセンス設定（Community = 無料利用可）
        static PdfExportService()
        {
            QuestPDF.Settings.License = LicenseType.Community;
        }

        public static void Export(WorkPlan plan, string outputPath, System.Drawing.Bitmap? mapBitmapRef = null)
        {
            var rackPhotos      = plan.Racks.Where(r => r.Photos.Count > 0).ToList();
            var devicePhotos    = plan.Devices.Where(d => d.Photos.Count > 0).ToList();
            bool hasPhotos      = rackPhotos.Count > 0 || devicePhotos.Count > 0;
            bool hasConnections = plan.Connections.Count > 0;
            // mapBitmapRef はEditorFormから差し込む（ドラッグ後の配置を反映）
            byte[]? mapBytes = null;
            if (hasConnections && mapBitmapRef != null)
            {
                using var ms = new System.IO.MemoryStream();
                mapBitmapRef.Save(ms, System.Drawing.Imaging.ImageFormat.Png);
                mapBytes = ms.ToArray();
            }
            else if (hasConnections)
            {
                mapBytes = GenerateConnectionMapImage(plan);
            }

            Document.Create(container =>
            {
                // ── ① 本文ページ ──
                container.Page(page =>
                {
                    page.Size(PageSizes.A4);
                    page.Margin(15, Unit.Millimetre);
                    page.DefaultTextStyle(x => x.FontFamily("Meiryo UI").FontSize(9));
                    page.Header().Element(ComposeHeader);
                    page.Content().Element(c => ComposeContent(c, plan));
                    page.Footer().AlignCenter().Text(x => ComposeFooter(x));
                });

                // ── ② 接続マップページ（接続情報があれば） ──
                if (mapBytes != null)
                {
                    container.Page(page =>
                    {
                        page.Size(PageSizes.A4);
                        page.Margin(15, Unit.Millimetre);
                        page.DefaultTextStyle(x => x.FontFamily("Meiryo UI").FontSize(9));
                        page.Header().Element(c => ComposeConnectionMapHeader(c, plan));
                        page.Content().Element(c => ComposeConnectionMapPage(c, plan, mapBytes));
                        page.Footer().AlignCenter().Text(x => ComposeFooter(x));
                    });
                }

                // ── ③ 写真資料ページ（写真があれば） ──
                if (hasPhotos)
                {
                    container.Page(page =>
                    {
                        page.Size(PageSizes.A4);
                        page.Margin(15, Unit.Millimetre);
                        page.DefaultTextStyle(x => x.FontFamily("Meiryo UI").FontSize(9));
                        page.Header().Element(ComposePhotoHeader);
                        page.Content().Element(c => ComposePhotoContent(c, rackPhotos, devicePhotos));
                        page.Footer().AlignCenter().Text(x => ComposeFooter(x));
                    });
                }
            }).GeneratePdf(outputPath);
        }

        private static void ComposeFooter(TextDescriptor x)
        {
            x.Span("作成日時: ").FontSize(8).FontColor(Colors.Grey.Medium);
            x.Span(DateTime.Now.ToString("yyyy/MM/dd HH:mm")).FontSize(8).FontColor(Colors.Grey.Medium);
            x.Span("　　").FontSize(8);
            x.CurrentPageNumber().FontSize(8).FontColor(Colors.Grey.Medium);
            x.Span(" / ").FontSize(8).FontColor(Colors.Grey.Medium);
            x.TotalPages().FontSize(8).FontColor(Colors.Grey.Medium);
        }

        // ── 接続マップページ用ヘッダー ──
        private static void ComposeConnectionMapHeader(IContainer container, WorkPlan plan)
        {
            container
                .BorderBottom(2).BorderColor("#1a2540").PaddingBottom(6)
                .Row(row =>
                {
                    row.RelativeItem().Column(col =>
                    {
                        col.Item().Text("デバイス接続マップ")
                            .FontSize(16).Bold().FontColor("#1a2540");
                        col.Item().Text($"{plan.DcInfo.DcName}　{plan.DcInfo.WorkDateTime}")
                            .FontSize(9).FontColor(Colors.Grey.Darken1);
                    });
                });
        }

        // ── 接続マップページ本文 ──
        private static void ComposeConnectionMapPage(IContainer container, WorkPlan plan, byte[] mapBytes)
        {
            container.Column(col =>
            {
                col.Spacing(10);

                // 接続マップ画像（A4幅いっぱい）
                col.Item()
                    .Border(1).BorderColor(Colors.Grey.Lighten2)
                    .Image(mapBytes).FitWidth();

                // 接続一覧表
                col.Item().PaddingTop(8).Element(c => SectionTitle(c, "■ 接続一覧"));
                col.Item().Border(1).BorderColor(Colors.Grey.Lighten2).Table(table =>
                {
                    table.ColumnsDefinition(c =>
                    {
                        c.RelativeColumn(2); c.RelativeColumn(1.5f);
                        c.RelativeColumn(2); c.RelativeColumn(1.5f); c.RelativeColumn(2);
                    });
                    void Hdr(string t) => table.Cell().Background("#1a2540").Padding(4)
                        .Text(t).FontColor(Colors.White).FontSize(8).Bold();
                    Hdr("送信元デバイス"); Hdr("自ポート"); Hdr("接続先デバイス"); Hdr("相手ポート"); Hdr("備考");

                    foreach (var link in plan.Connections)
                    {
                        table.Cell().Border(0.5f).BorderColor(Colors.Grey.Lighten2).Padding(4)
                            .Text(link.DeviceA).FontSize(8).Bold();
                        table.Cell().Border(0.5f).BorderColor(Colors.Grey.Lighten2).Padding(4)
                            .Text(link.PortA).FontSize(8);
                        table.Cell().Border(0.5f).BorderColor(Colors.Grey.Lighten2).Padding(4)
                            .Text(link.DeviceB).FontSize(8).Bold();
                        table.Cell().Border(0.5f).BorderColor(Colors.Grey.Lighten2).Padding(4)
                            .Text(link.PortB).FontSize(8);
                        table.Cell().Border(0.5f).BorderColor(Colors.Grey.Lighten2).Padding(4)
                            .Text(link.Memo).FontSize(8);
                    }
                });
            });
        }

        // ── 写真ページ用ヘッダー ──
        private static void ComposePhotoHeader(IContainer container)
        {
            container
                .BorderBottom(2).BorderColor("#1a2540")
                .PaddingBottom(6)
                .Row(row =>
                {
                    row.RelativeItem().Column(col =>
                    {
                        col.Item().Text("作 業 計 画 書　─　写 真 資 料")
                            .FontSize(14).Bold().FontColor("#1a2540");
                    });
                });
        }

        // ── 写真ページ本文 ──
        private static void ComposePhotoContent(IContainer container,
            List<RackInfo> rackPhotos, List<DeviceInfo> devicePhotos)
        {
            container.Column(col =>
            {
                col.Spacing(12);

                // ── ラック写真 ──
                foreach (var rack in rackPhotos)
                {
                    var validPhotos = rack.Photos
                        .Select(p => GetImageBytes(p))
                        .Where(b => b != null).ToList();
                    if (validPhotos.Count == 0) continue;

                    col.Item().Column(rackCol =>
                    {
                        // ラック見出し
                        rackCol.Item().Background("#1a2540").Padding(6)
                            .Text($"■ ラック：【{rack.RackId}】 {rack.Name}")
                            .FontColor(Colors.White).FontSize(10).Bold();

                        if (!string.IsNullOrWhiteSpace(rack.Memo))
                            rackCol.Item().PaddingTop(4).PaddingLeft(4)
                                .Text($"備考: {rack.Memo}").FontSize(8).FontColor(Colors.Grey.Darken2);

                        // 写真：2列グリッド、各写真は横幅の半分（約85mm）× 縦63mm
                        rackCol.Item().PaddingTop(6).Column(photoGrid =>
                        {
                            for (int i = 0; i < validPhotos.Count; i += 2)
                            {
                                var left  = validPhotos[i];
                                var right = i + 1 < validPhotos.Count ? validPhotos[i + 1] : null;

                                photoGrid.Item().PaddingBottom(4).Row(photoRow =>
                                {
                                    photoRow.RelativeItem().Height(160)
                                        .Border(1).BorderColor(Colors.Grey.Lighten2)
                                        .Padding(2).Image(left!).FitArea();

                                    photoRow.ConstantItem(8); // 列間隔

                                    if (right != null)
                                        photoRow.RelativeItem().Height(160)
                                            .Border(1).BorderColor(Colors.Grey.Lighten2)
                                            .Padding(2).Image(right).FitArea();
                                    else
                                        photoRow.RelativeItem(); // 空欄
                                });

                                // キャプション行
                                photoGrid.Item().PaddingBottom(8).Row(capRow =>
                                {
                                    capRow.RelativeItem().AlignCenter()
                                        .Text($"写真 {i + 1}").FontSize(7).FontColor(Colors.Grey.Medium);
                                    capRow.ConstantItem(8);
                                    if (right != null)
                                        capRow.RelativeItem().AlignCenter()
                                            .Text($"写真 {i + 2}").FontSize(7).FontColor(Colors.Grey.Medium);
                                    else
                                        capRow.RelativeItem();
                                });
                            }
                        });
                    });
                }

                // ── デバイス写真 ──
                foreach (var dev in devicePhotos)
                {
                    var validPhotos = dev.Photos
                        .Select(p => GetImageBytes(p))
                        .Where(b => b != null).ToList();
                    if (validPhotos.Count == 0) continue;

                    col.Item().Column(devCol =>
                    {
                        devCol.Item().Background("#2e7de0").Padding(6)
                            .Text($"■ デバイス：{dev.DeviceName}　（{dev.ModelSerial}）")
                            .FontColor(Colors.White).FontSize(10).Bold();

                        if (!string.IsNullOrWhiteSpace(dev.PortInfo))
                            devCol.Item().PaddingTop(4).PaddingLeft(4)
                                .Text($"ポート: {dev.PortInfo}").FontSize(8).FontColor(Colors.Grey.Darken2);

                        devCol.Item().PaddingTop(6).Column(photoGrid =>
                        {
                            for (int i = 0; i < validPhotos.Count; i += 2)
                            {
                                var left  = validPhotos[i];
                                var right = i + 1 < validPhotos.Count ? validPhotos[i + 1] : null;

                                photoGrid.Item().PaddingBottom(4).Row(photoRow =>
                                {
                                    photoRow.RelativeItem().Height(160)
                                        .Border(1).BorderColor(Colors.Grey.Lighten2)
                                        .Padding(2).Image(left!).FitArea();
                                    photoRow.ConstantItem(8);
                                    if (right != null)
                                        photoRow.RelativeItem().Height(160)
                                            .Border(1).BorderColor(Colors.Grey.Lighten2)
                                            .Padding(2).Image(right).FitArea();
                                    else
                                        photoRow.RelativeItem();
                                });

                                photoGrid.Item().PaddingBottom(8).Row(capRow =>
                                {
                                    capRow.RelativeItem().AlignCenter()
                                        .Text($"写真 {i + 1}").FontSize(7).FontColor(Colors.Grey.Medium);
                                    capRow.ConstantItem(8);
                                    if (right != null)
                                        capRow.RelativeItem().AlignCenter()
                                            .Text($"写真 {i + 2}").FontSize(7).FontColor(Colors.Grey.Medium);
                                    else
                                        capRow.RelativeItem();
                                });
                            }
                        });
                    });
                }
            });
        }

        // ─── ヘッダー ───
        private static void ComposeHeader(IContainer container)
        {
            container
                .BorderBottom(2).BorderColor("#1a2540")
                .PaddingBottom(6)
                .Row(row =>
                {
                    row.RelativeItem().Column(col =>
                    {
                        col.Item().Text("作 業 計 画 書")
                            .FontSize(18).Bold().FontColor("#1a2540");
                    });
                });
        }

        // ─── 本文 ───
        private static void ComposeContent(IContainer container, WorkPlan plan)
        {
            container.Column(col =>
            {
                col.Spacing(8);

                // DC・局舎情報
                col.Item().Element(c => ComposeDcInfo(c, plan.DcInfo));

                // 持ち物チェックリスト
                if (plan.Checklist.Count > 0)
                    col.Item().Element(c => ComposeChecklist(c, plan.Checklist));

                // 作業手順
                if (plan.Steps.Count > 0)
                    col.Item().Element(c => ComposeSteps(c, plan.Steps));

                // ラック情報
                if (plan.Racks.Count > 0)
                    col.Item().Element(c => ComposeRacks(c, plan.Racks));

                // デバイス情報
                if (plan.Devices.Count > 0)
                    col.Item().Element(c => ComposeDevices(c, plan.Devices, plan));
            });
        }

        // ─── セクションヘッダー共通 ───
        private static void SectionTitle(IContainer c, string title)
        {
            c.Background("#1a2540").Padding(5)
             .Text(title).FontColor(Colors.White).FontSize(10).Bold();
        }

        // ─── DC情報テーブル ───
        private static void ComposeDcInfo(IContainer container, DcInfo info)
        {
            container.Column(col =>
            {
                col.Item().Element(c => SectionTitle(c, "■ DC・局舎情報"));
                col.Item().Border(1).BorderColor(Colors.Grey.Lighten2).Table(table =>
                {
                    table.ColumnsDefinition(c =>
                    {
                        c.RelativeColumn(1); c.RelativeColumn(2);
                        c.RelativeColumn(1); c.RelativeColumn(2);
                    });
                    void AddRow(string k1, string v1, string k2, string v2)
                    {
                        table.Cell().Background("#e8f1fc").Border(0.5f).BorderColor(Colors.Grey.Lighten2)
                             .Padding(4).Text(k1).FontSize(8).Bold();
                        table.Cell().Border(0.5f).BorderColor(Colors.Grey.Lighten2)
                             .Padding(4).Text(v1 ?? "—").FontSize(8);
                        table.Cell().Background("#e8f1fc").Border(0.5f).BorderColor(Colors.Grey.Lighten2)
                             .Padding(4).Text(k2).FontSize(8).Bold();
                        table.Cell().Border(0.5f).BorderColor(Colors.Grey.Lighten2)
                             .Padding(4).Text(v2 ?? "—").FontSize(8);
                    }
                    AddRow("DC / 局舎名", info.DcName, "作業日時", info.WorkDateTime);
                    AddRow("作業者", info.Worker, "承認者", info.Approver);
                    AddRow("フロア / ゾーン", info.FloorZone, "緊急連絡先", info.Emergency);

                    // 作業概要（全幅）
                    table.Cell().Background("#e8f1fc").Border(0.5f).BorderColor(Colors.Grey.Lighten2)
                         .Padding(4).Text("作業概要").FontSize(8).Bold();
                    table.Cell().ColumnSpan(3).Border(0.5f).BorderColor(Colors.Grey.Lighten2)
                         .Padding(4).Text(info.Summary ?? "—").FontSize(8);
                });
            });
        }

        // ─── チェックリスト ───
        private static void ComposeChecklist(IContainer container, List<ChecklistItem> items)
        {
            container.Column(col =>
            {
                col.Item().Element(c => SectionTitle(c, "■ 持ち物チェックリスト"));
                col.Item().Border(1).BorderColor(Colors.Grey.Lighten2).Table(table =>
                {
                    table.ColumnsDefinition(c =>
                    {
                        c.ConstantColumn(20); c.RelativeColumn(4); c.RelativeColumn(1);
                    });
                    // ヘッダー
                    table.Cell().Background("#2e7de0").Padding(4).AlignCenter()
                         .Text("✓").FontColor(Colors.White).FontSize(8).Bold();
                    table.Cell().Background("#2e7de0").Padding(4)
                         .Text("持ち物名").FontColor(Colors.White).FontSize(8).Bold();
                    table.Cell().Background("#2e7de0").Padding(4)
                         .Text("数量").FontColor(Colors.White).FontSize(8).Bold();

                    foreach (var item in items)
                    {
                        table.Cell().Border(0.5f).BorderColor(Colors.Grey.Lighten2)
                             .Padding(4).AlignCenter().Text("□").FontSize(8);
                        table.Cell().Border(0.5f).BorderColor(Colors.Grey.Lighten2)
                             .Padding(4).Text(item.Name).FontSize(8);
                        table.Cell().Border(0.5f).BorderColor(Colors.Grey.Lighten2)
                             .Padding(4).Text(item.Quantity).FontSize(8);
                    }
                });
            });
        }

        // ─── 作業手順 ───
        private static void ComposeSteps(IContainer container, List<WorkStep> steps)
        {
            container.Column(col =>
            {
                col.Item().Element(c => SectionTitle(c, "■ 作業手順"));
                col.Item().Border(1).BorderColor(Colors.Grey.Lighten2)
                   .Padding(8).Column(stepsCol =>
                {
                    stepsCol.Spacing(4);
                    foreach (var step in steps.OrderBy(s => s.Order))
                    {
                        stepsCol.Item().Row(row =>
                        {
                            row.ConstantItem(22).Height(22)
                               .Background("#2e7de0").AlignCenter().AlignMiddle()
                               .Text(step.Order.ToString())
                               .FontColor(Colors.White).FontSize(9).Bold();
                            row.ConstantItem(4);
                            row.RelativeItem().AlignMiddle()
                               .Text(step.Description).FontSize(8);
                        });
                    }
                });
            });
        }

        // ─── ラック情報 ───
        private static void ComposeRacks(IContainer container, List<RackInfo> racks)
        {
            container.Column(col =>
            {
                col.Item().Element(c => SectionTitle(c, "■ ラック情報"));
                col.Item().Border(1).BorderColor(Colors.Grey.Lighten2).Column(rCol =>
                {
                    foreach (var rack in racks)
                    {
                        rCol.Item().BorderBottom(0.5f).BorderColor(Colors.Grey.Lighten2)
                            .Padding(6).Column(r =>
                        {
                            r.Item().Row(row =>
                            {
                                row.RelativeItem().Text($"【{rack.RackId}】 {rack.Name}")
                                   .FontSize(9).Bold();
                            });
                            if (!string.IsNullOrWhiteSpace(rack.Memo))
                                r.Item().PaddingTop(2).Text($"備考: {rack.Memo}").FontSize(8)
                                        .FontColor(Colors.Grey.Darken1);

                            // 写真は別ページ（写真資料ページ）に掲載
                            if (rack.Photos.Count > 0)
                                r.Item().PaddingTop(2)
                                    .Text($"写真 {rack.Photos.Count} 枚 → 写真資料ページ参照")
                                    .FontSize(7).FontColor(Colors.Grey.Medium).Italic();
                        });
                    }
                });
            });
        }

        // ─── デバイス情報 ───
        private static void ComposeDevices(IContainer container, List<DeviceInfo> devices, WorkPlan plan)
        {
            container.Column(col =>
            {
                col.Item().Element(c => SectionTitle(c, "■ デバイス情報"));
                col.Item().Border(1).BorderColor(Colors.Grey.Lighten2).Table(table =>
                {
                    table.ColumnsDefinition(c =>
                    {
                        c.RelativeColumn(2); c.RelativeColumn(2); c.RelativeColumn(1.5f); c.ConstantColumn(40); c.RelativeColumn(2);
                    });
                    void Hdr(string t) => table.Cell().Background("#2e7de0").Padding(4)
                        .Text(t).FontColor(Colors.White).FontSize(8).Bold();
                    Hdr("デバイス名"); Hdr("型番 / シリアル"); Hdr("ポート情報"); Hdr("接続数"); Hdr("備考");

                    foreach (var d in devices)
                    {
                        table.Cell().Border(0.5f).BorderColor(Colors.Grey.Lighten2).Padding(4).Text(d.DeviceName).FontSize(8);
                        table.Cell().Border(0.5f).BorderColor(Colors.Grey.Lighten2).Padding(4).Text(d.ModelSerial).FontSize(8);
                        table.Cell().Border(0.5f).BorderColor(Colors.Grey.Lighten2).Padding(4).Text(d.PortInfo).FontSize(8);
                        table.Cell().Border(0.5f).BorderColor(Colors.Grey.Lighten2).Padding(4).AlignCenter().Text(plan.Connections.Count(l => l.DeviceA == d.DeviceName || l.DeviceB == d.DeviceName) is int c && c > 0 ? $"{c}" : "—").FontSize(8);
                        var memoText = d.Memo + (d.Photos.Count > 0 ? $"\n📷 写真{d.Photos.Count}枚" : "");
                        table.Cell().Border(0.5f).BorderColor(Colors.Grey.Lighten2).Padding(4).Text(memoText).FontSize(8);
                    }
                });

                // 写真は別ページ（写真資料ページ）に掲載
            });
        }

        // ── 接続マップをビットマップで生成してPNG bytes で返す ──
        private static byte[]? GenerateConnectionMapImage(WorkPlanApp.Models.WorkPlan plan)
        {
            var devList = plan.Devices.Where(d => !string.IsNullOrWhiteSpace(d.DeviceName)).ToList();
            if (devList.Count == 0 || plan.Connections.Count == 0) return null;

            const int BOX_W = 200, BOX_H = 60, H_PAD = 80, V_PAD = 50, COLS = 3;
            int rows = (int)Math.Ceiling(devList.Count / (double)COLS);
            int bmpW = COLS * (BOX_W + H_PAD) + H_PAD;
            int bmpH = rows * (BOX_H + V_PAD) + V_PAD + 40;

            using var bmp = new System.Drawing.Bitmap(Math.Max(bmpW, 500), Math.Max(bmpH, 200));
            using var g = System.Drawing.Graphics.FromImage(bmp);
            g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
            g.Clear(System.Drawing.Color.White);

            var centers = new Dictionary<string, (int cx, int cy, int bx, int by)>();
            for (int i = 0; i < devList.Count; i++)
            {
                int col = i % COLS, row = i / COLS;
                int bx = H_PAD + col * (BOX_W + H_PAD);
                int by = V_PAD + row * (BOX_H + V_PAD);
                centers[devList[i].DeviceName] = (bx + BOX_W / 2, by + BOX_H / 2, bx, by);
            }

            // 接続線
            using var linePen  = new System.Drawing.Pen(System.Drawing.Color.FromArgb(46, 125, 224), 2f);
            using var labelFont = new System.Drawing.Font("Meiryo UI", 8f);
            using var labelBg  = new System.Drawing.SolidBrush(System.Drawing.Color.FromArgb(220, 232, 241, 252));
            using var labelFg  = new System.Drawing.SolidBrush(System.Drawing.Color.FromArgb(26, 37, 64));
            using var memoFg   = new System.Drawing.SolidBrush(System.Drawing.Color.FromArgb(100, 80, 40));

            void DrawLbl(float x, float y, string txt, System.Drawing.SolidBrush fg)
            {
                var sz = g.MeasureString(txt, labelFont);
                g.FillRectangle(labelBg, new System.Drawing.RectangleF(x-sz.Width/2-2,y-sz.Height/2-1,sz.Width+4,sz.Height+2));
                g.DrawString(txt, labelFont, fg, new System.Drawing.PointF(x-sz.Width/2, y-sz.Height/2));
            }

            foreach (var link in plan.Connections)
            {
                if (!centers.TryGetValue(link.DeviceA, out var src)) continue;
                if (!centers.TryGetValue(link.DeviceB, out var dst)) continue;
                g.DrawLine(linePen, src.cx, src.cy, dst.cx, dst.cy);
                float ddx=dst.cx-src.cx, ddy=dst.cy-src.cy;
                float dlen=MathF.Sqrt(ddx*ddx+ddy*ddy); if(dlen<1f) continue;
                float uux=ddx/dlen, uuy=ddy/dlen;
                const float LOFF=14f;
                var pp1=BoxEdgePoint(src.cx,src.cy,BOX_W,BOX_H, uux, uuy,LOFF);
                var pp2=BoxEdgePoint(dst.cx,dst.cy,BOX_W,BOX_H,-uux,-uuy,LOFF);
                float md=MathF.Sqrt((pp2.X-pp1.X)*(pp2.X-pp1.X)+(pp2.Y-pp1.Y)*(pp2.Y-pp1.Y));
                if (!string.IsNullOrWhiteSpace(link.PortA)) DrawLbl(pp1.X, pp1.Y, link.PortA, labelFg);
                if (!string.IsNullOrWhiteSpace(link.PortB)) DrawLbl(pp2.X, pp2.Y, link.PortB, labelFg);
                if (!string.IsNullOrWhiteSpace(link.Memo) && md>40f)
                    DrawLbl((src.cx+dst.cx)/2f,(src.cy+dst.cy)/2f-12, link.Memo, memoFg);
            }

            // ボックス
            using var boxFill   = new System.Drawing.SolidBrush(System.Drawing.Color.FromArgb(232, 241, 252));
            using var boxHeader = new System.Drawing.SolidBrush(System.Drawing.Color.FromArgb(26, 37, 64));
            using var boxPen    = new System.Drawing.Pen(System.Drawing.Color.FromArgb(26, 37, 64), 1.5f);
            using var nameFont  = new System.Drawing.Font("Meiryo UI", 9f, System.Drawing.FontStyle.Bold);
            using var subFont   = new System.Drawing.Font("Meiryo UI", 7.5f);
            using var whiteBrush= new System.Drawing.SolidBrush(System.Drawing.Color.White);
            using var grayBrush = new System.Drawing.SolidBrush(System.Drawing.Color.FromArgb(80,100,130));
            var sfC = new System.Drawing.StringFormat { Alignment = System.Drawing.StringAlignment.Center, LineAlignment = System.Drawing.StringAlignment.Center };

            foreach (var dev in devList)
            {
                if (!centers.TryGetValue(dev.DeviceName, out var pos)) continue;
                // 影
                g.FillRectangle(new System.Drawing.SolidBrush(System.Drawing.Color.FromArgb(25, 0, 0, 0)),
                    new System.Drawing.Rectangle(pos.bx+4, pos.by+4, BOX_W, BOX_H));
                // ボックス本体
                g.FillRectangle(boxFill, new System.Drawing.Rectangle(pos.bx, pos.by, BOX_W, BOX_H));
                g.DrawRectangle(boxPen,  new System.Drawing.Rectangle(pos.bx, pos.by, BOX_W, BOX_H));
                // ヘッダー帯
                var hdrRect = new System.Drawing.Rectangle(pos.bx, pos.by, BOX_W, 22);
                g.FillRectangle(boxHeader, hdrRect);
                g.DrawString(dev.DeviceName, nameFont, whiteBrush, hdrRect, sfC);
                // 型番
                g.DrawString(dev.ModelSerial, subFont, grayBrush,
                    new System.Drawing.RectangleF(pos.bx+4, pos.by+24, BOX_W-8, 16), sfC);
                // ポート
                if (!string.IsNullOrWhiteSpace(dev.PortInfo))
                    g.DrawString($"Port: {dev.PortInfo}", new System.Drawing.Font("Meiryo UI", 7f), grayBrush,
                        new System.Drawing.RectangleF(pos.bx+4, pos.by+42, BOX_W-8, 14), sfC);
            }

            using var ms = new MemoryStream();
            bmp.Save(ms, System.Drawing.Imaging.ImageFormat.Png);
            return ms.ToArray();
        }

        private static System.Drawing.PointF BoxEdgePoint(float cx, float cy, float w, float h, float ux, float uy, float offset)
        {
            if (MathF.Abs(ux) < 0.0001f && MathF.Abs(uy) < 0.0001f) return new System.Drawing.PointF(cx, cy);
            float hw = w/2f, hh = h/2f;
            float tX = ux != 0 ? (ux > 0 ? hw : -hw)/ux : float.MaxValue;
            float tY = uy != 0 ? (uy > 0 ? hh : -hh)/uy : float.MaxValue;
            float t = MathF.Min(MathF.Abs(tX), MathF.Abs(tY));
            return new System.Drawing.PointF(cx + ux*(t+offset), cy + uy*(t+offset));
        }

        // 写真をバイト配列に変換（Base64注釈済み or ファイルパス）
        private static byte[]? GetImageBytes(PhotoItem photo)
        {
            try
            {
                if (!string.IsNullOrEmpty(photo.AnnotatedBase64))
                {
                    // "data:image/png;base64,XXX" 形式
                    var base64 = photo.AnnotatedBase64;
                    int commaIdx = base64.IndexOf(',');
                    if (commaIdx >= 0) base64 = base64[(commaIdx + 1)..];
                    return Convert.FromBase64String(base64);
                }
                if (!string.IsNullOrEmpty(photo.FilePath) && File.Exists(photo.FilePath))
                    return File.ReadAllBytes(photo.FilePath);
            }
            catch { /* 画像読み込み失敗は無視 */ }
            return null;
        }
    }
}
