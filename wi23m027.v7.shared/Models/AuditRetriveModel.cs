using Newtonsoft.Json;

namespace wi23m027.v7.shared.Models
{
    public class AuditRetriveModel
    {
        public string odatacontext { get; set; }
        public List<AuditValue> value { get; set; }
        [JsonProperty("@odata.nextLink")]
        public string nextLink { get; set; }
        [JsonIgnore]
        public AuditRetriveRequest OriginalRequest { get; set; }
    }
    public class AuditRetriveRequest
    {
        public List<string> IncludedEntities { get; set; }
        public DateTime From { get; set; }
        public DateTime To { get; set; }
        public string[] UserIds { get; set; }
        public List<AuditAction> Actions { get; set; }
    }

    public class AuditValue
    {
        public string _objectid_value { get; set; }
        public string _userid_value { get; set; }
        public AuditOperation operation { get; set; }
        public DateTime createdon { get; set; }
        public string auditid { get; set; }
        public string attributemask { get; set; }
        public AuditAction action { get; set; }
        public string objecttypecode { get; set; }
        public string transactionid { get; set; }
        public object _regardingobjectid_value { get; set; }
        public object useradditionalinfo { get; set; }
        public string _callinguserid_value { get; set; }
    }

}
