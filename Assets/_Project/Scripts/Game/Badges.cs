using System.Linq;
using MuseumCompanion.Core;

namespace MuseumCompanion.Game
{
    /// <summary>
    /// Tên hiển thị, mô tả và luật trao huy hiệu (lưu trong ProgressManager).
    /// artifact_&lt;id&gt;: tìm đúng hiện vật trong trò chơi truy tìm, hoặc qua câu đố với hiện vật làm thêm;
    /// zone_dongson / zone_ceramics: hoàn thành các bước của khu trong trò chơi truy tìm;
    /// zone_sculpture: giải mã đủ hiện vật Khu C; perfect_scholar: đúng hết câu đố của 8 hiện vật trong hành trình.
    /// </summary>
    public static class Badges
    {
        public const string ZoneDongSon = "zone_dongson";
        public const string ZoneCeramics = "zone_ceramics";
        public const string ZoneSculpture = "zone_sculpture";
        public const string PerfectScholar = "perfect_scholar";
        public const string ArtifactPrefix = "artifact_";

        /// <summary>Các huy hiệu lớn, hiện thành dải trong Bộ sưu tập (kể cả khi chưa đạt).</summary>
        public static readonly string[] Special = { ZoneDongSon, ZoneCeramics, ZoneSculpture, PerfectScholar };

        public static string ZoneBadge(MuseumZone z) => z switch
        {
            MuseumZone.DongSon => ZoneDongSon,
            MuseumZone.Ceramics => ZoneCeramics,
            _ => ZoneSculpture,
        };

        public static string ZoneName(MuseumZone z) => z switch
        {
            MuseumZone.DongSon => "Khu A · Đông Sơn và Sa Huỳnh",
            MuseumZone.Ceramics => "Khu B · Gốm sứ Việt Nam",
            _ => "Khu C · Điêu khắc Lý – Trần",
        };

        public static string Title(string id)
        {
            switch (id)
            {
                case ZoneDongSon: return "Chiến binh Đông Sơn";
                case ZoneCeramics: return "Nghệ nhân gốm Việt";
                case ZoneSculpture: return "Thợ chạm kinh thành";
                case PerfectScholar: return "Học giả xuất sắc";
            }
            if (id != null && id.StartsWith(ArtifactPrefix))
            {
                return ArtifactRegistry.TryGetById(id.Substring(ArtifactPrefix.Length), out var a)
                    ? $"{(a.isCore ? "Đã tìm thấy" : "Đã giải mã")}: {a.displayName}" : id;
            }
            return id;
        }

        public static string Description(string id)
        {
            switch (id)
            {
                case ZoneDongSon: return "Hoàn thành chặng Khu A trong trò chơi truy tìm";
                case ZoneCeramics: return "Hoàn thành chặng Khu B trong trò chơi truy tìm";
                case ZoneSculpture: return "Giải mã cả 3 hiện vật Khu C · Điêu khắc Lý – Trần";
                case PerfectScholar: return "Trả lời đúng tất cả câu đố của hành trình";
            }
            return "Tìm thấy hoặc giải mã được hiện vật";
        }

        /// <summary>
        /// Sau mỗi lần làm câu đố (không bắt buộc). Hiện vật làm thêm (isCore = false) qua câu đố thì được huy hiệu hiện vật;
        /// đủ hiện vật Khu C thì được huy hiệu khu. Hiện vật bắt buộc nhận huy hiệu khi tìm thấy trong trò chơi truy tìm;
        /// đúng hết câu đố của các hiện vật này thì được huy hiệu Học giả xuất sắc.
        /// </summary>
        public static void OnFreeQuiz(ArtifactData a, int correct, int total)
        {
            if (a == null) return;
            if (a.isCore)
            {
                if (ArtifactRegistry.Core.All(c => { var q = ProgressManager.BestQuiz(c.id); return q != null && q.correct == q.total; }))
                    ProgressManager.AwardBadge(PerfectScholar);
                return;
            }
            if (!HuntStateMachine.Passed(correct, total)) return;
            ProgressManager.Unlock(a);
            ProgressManager.AwardBadge(ArtifactPrefix + a.id);
            if (a.zone == MuseumZone.Sculpture &&
                ArtifactRegistry.InZone(MuseumZone.Sculpture).All(x => ProgressManager.HasBadge(ArtifactPrefix + x.id)))
                ProgressManager.AwardBadge(ZoneSculpture);
        }
    }
}
