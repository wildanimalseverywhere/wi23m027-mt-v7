namespace wi23m027.v7.shared.Models
{
    public static class AuditDetailExtensions
    {
        public static List<int> GetAttributeMasks(this AuditDetailModel model)
        {
            if (model == null)
                return null;
            if (model.AuditDetail == null)
                return null;
            if (model.AuditDetail.AuditRecord == null)
                return null;
            if (String.IsNullOrEmpty(model.AuditDetail.AuditRecord.attributemask))
                return null;
            if (!String.IsNullOrEmpty(model.AuditDetail.AuditRecord.attributemask) && model.AuditDetail.AuditRecord.attributemask.Contains(','))
                return model.AuditDetail.AuditRecord.attributemask.Split(',').Select(f => Convert.ToInt32(f)).ToList();
            else if (!String.IsNullOrEmpty(model.AuditDetail.AuditRecord.attributemask) && !model.AuditDetail.AuditRecord.attributemask.Contains(','))
                return new List<int>() {
                    Convert.ToInt32(model.AuditDetail.AuditRecord.attributemask)
                    };
            else if (!String.IsNullOrEmpty(model.AuditDetail.AuditRecord.attributemask))
                throw new Exception("attribute mask not null - but not parsable to int");
            return null;


        }
    }
    public class AuditDetailModel
    {
        public string odatacontext { get; set; }
        public Auditdetail AuditDetail { get; set; }
    }

    public class Auditrecord
    {
        public string odatatype { get; set; }
        public string _objectid_value { get; set; }
        public string _userid_value { get; set; }
        public AuditOperation operation { get; set; }
        public string auditid { get; set; }
        public string attributemask { get; set; }
        public AuditAction action { get; set; }
        public string objecttypecode { get; set; }
        public DateTime createdon { get; set; }
    }

}
