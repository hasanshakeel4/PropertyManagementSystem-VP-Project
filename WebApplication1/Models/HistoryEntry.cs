using System;

namespace WebApplication1.Models
{
    // Not a database table — just a view-model used to build a combined,
    // chronological narrative log for the History tab from existing records.
    public class HistoryEntry
    {
        public DateTime Date { get; set; }
        public string EventType { get; set; }
        public string Description { get; set; }
    }
}