namespace wi23m027.v7.shared.Models
{
    public enum QueryOperator
    {
        IS = 0, 
        NOT = 1
    }
    public class AuditLogRequest
    {
        public bool FromCache { get; set; } = false;
        public int Count { get; set; } = 100;
        public DateTime From { get; set; } = DateTime.Now.AddDays(-5);         // Pflicht
        public DateTime To { get; set; } = DateTime.Now;             // Pflicht
        public List<string>? UserIds { get; set; }    // Optional
        public List<string>? EntityTypes { get; set; } // Optional
        public List<AuditOperation>? Operations { get; set; } // Optional
        public List<AuditAction>? Actions { get; set; } // Optional

        public string OrderBy { get; set; } = "createdon";

        public QueryOperator EntityQueryOperator { get; set; } = QueryOperator.IS;
    }
}
