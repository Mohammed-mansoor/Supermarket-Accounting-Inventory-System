using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;

namespace Suppermaket.Models
{
    [Index(nameof(Date))]
    [Index(nameof(ActionType))]
    [Index(nameof(UserId))]
    [Index(nameof(EntityName))]
    public class AuditLog
    {
        [Key]
        public long AuditLogId { get; set; }

        // ============================================================
        // التاريخ والوقت
        // ============================================================

        [Required]
        public DateTime Date { get; set; } = DateTime.Now;

        // ============================================================
        // نوع العملية
        // إضافة / تعديل / حذف / مرتجع / إقفال فترة /
        // نسخة احتياطية / استعادة نسخة
        // ============================================================

        [Required]
        [StringLength(50)]
        public string ActionType { get; set; } = string.Empty;

        // ============================================================
        // اسم الجدول / الكيان
        // ============================================================

        [StringLength(150)]
        public string? EntityName { get; set; }

        // ============================================================
        // رقم السجل المتأثر
        // ============================================================

        [StringLength(200)]
        public string? EntityId { get; set; }

        // ============================================================
        // وصف العملية
        // ============================================================

        [StringLength(1000)]
        public string? Description { get; set; }

        // ============================================================
        // المستخدم
        // ============================================================

        [StringLength(450)]
        public string? UserId { get; set; }

        [StringLength(256)]
        public string? UserName { get; set; }

        // ============================================================
        // Controller / Action
        // ============================================================

        [StringLength(150)]
        public string? ControllerName { get; set; }

        [StringLength(150)]
        public string? ActionName { get; set; }

        // ============================================================
        // معلومات الطلب
        // ============================================================

        [StringLength(20)]
        public string? HttpMethod { get; set; }

        [StringLength(1000)]
        public string? RequestPath { get; set; }

        [StringLength(100)]
        public string? IpAddress { get; set; }

        [StringLength(1000)]
        public string? UserAgent { get; set; }

        // ============================================================
        // البيانات قبل التعديل
        // JSON
        // ============================================================

        public string? OldValues { get; set; }

        // ============================================================
        // البيانات بعد التعديل
        // JSON
        // ============================================================

        public string? NewValues { get; set; }

        // ============================================================
        // معلومات إضافية
        // ============================================================

        public string? ExtraData { get; set; }
    }
}