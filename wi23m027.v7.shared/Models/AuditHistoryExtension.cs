using Newtonsoft.Json;

namespace wi23m027.v7.shared.Models
{
    public static class AuditHistoryExtensions
    {
        public static Tuple<bool, List<Auditdetail>> GetAuditdetailsByTypes(this AuditHistoryModel model, List<string> types, bool isCreate)
        {
            if (model == null)
                return null;
            bool mightHaveErrors = false;
            List<Auditdetail> itemsToReturn = new List<Auditdetail>();
            foreach (var item in model.AuditDetailCollection.AuditDetails)
            {
                try
                {
                    Dictionary<string, string> oldvalues = JsonConvert.DeserializeObject<Dictionary<string, string>>(JsonConvert.SerializeObject(item.OldValue));
                    Dictionary<string, string> newvalues = JsonConvert.DeserializeObject<Dictionary<string, string>>(JsonConvert.SerializeObject(item.NewValue));
                    oldvalues.Remove("@odata.type");
                    newvalues.Remove("@odata.type");
                    if (oldvalues.Count == types.Count || newvalues.Count == types.Count)
                    {

                        if (oldvalues.All(f => types.Contains(f.Key)) || newvalues.All(f => types.Contains(f.Key)))
                        {
                            itemsToReturn.Add(item);
                        }
                        else if (oldvalues.All(f => types.Select(g => g.Replace("_", string.Empty)).Contains(f.Key.Replace("_", string.Empty)))
                            || newvalues.All(f => types.Select(g => g.Replace("_", string.Empty)).Contains(f.Key.Replace("_", string.Empty))))
                        {
                            itemsToReturn.Add(item);
                            mightHaveErrors = true;
                        }
                        else if (oldvalues.All(f => types.Select(g => g.Replace("_", string.Empty).Replace("value", string.Empty)).Contains(f.Key.Replace("_", string.Empty).Replace("value", string.Empty)))
        || newvalues.All(f => types.Select(g => g.Replace("_", string.Empty).Replace("value", string.Empty)).Contains(f.Key.Replace("_", string.Empty).Replace("value", string.Empty))))
                        {
                            itemsToReturn.Add(item);
                            mightHaveErrors = true;
                        }
                    }
                    else if (isCreate && oldvalues.Count == 0)
                    {
                        itemsToReturn.Add(item);
                    }
                }
                catch (Exception e)
                {
                    Console.WriteLine("occurs if properties are null");
                    mightHaveErrors = true;
                }
            }
            if (itemsToReturn.Count == 0)
            {
                mightHaveErrors = true;
                return new Tuple<bool, List<Auditdetail>>(mightHaveErrors, model.AuditDetailCollection.AuditDetails.ToList());
            }
            if (itemsToReturn.Count != 1)
            {
                mightHaveErrors = true;
            }
            foreach (var item in itemsToReturn)
            {
                Dictionary<string, string> oldvalues = JsonConvert.DeserializeObject<Dictionary<string, string>>(JsonConvert.SerializeObject(item.OldValue));
                Dictionary<string, string> newvalues = JsonConvert.DeserializeObject<Dictionary<string, string>>(JsonConvert.SerializeObject(item.NewValue));
                oldvalues.Remove("@odata.type");
                newvalues.Remove("@odata.type");
                if (oldvalues.Count == types.Count || newvalues.Count == types.Count)
                {
                    mightHaveErrors = false;
                }
                else
                {
                    mightHaveErrors = true;
                }
            }
            return new Tuple<bool, List<Auditdetail>>(mightHaveErrors, itemsToReturn);
        }
    }
    public class AuditHistoryModel
    {
        public string odatacontext { get; set; }
        public Auditdetailcollection AuditDetailCollection { get; set; }
    }

    public class Auditdetailcollection
    {
        public bool MoreRecords { get; set; }
        public object PagingCookie { get; set; }
        public int TotalRecordCount { get; set; }
        public Auditdetail[] AuditDetails { get; set; }
    }

    public class Auditdetail
    {
        public Auditrecord AuditRecord { get; set; }
        public string odatatype { get; set; }
        public object[] InvalidNewValueAttributes { get; set; }
        public string RelationshipName { get; set; }
        public object[] TargetRecords { get; set; }
        public int LocLabelLanguageCode { get; set; }
        public Deletedattributes DeletedAttributes { get; set; }
        public dynamic OldValue { get; set; }
        public dynamic NewValue { get; set; }
    }

    public class Deletedattributes
    {
        public int Count { get; set; }
        public object[] Keys { get; set; }
        public object[] Values { get; set; }
    }

}
