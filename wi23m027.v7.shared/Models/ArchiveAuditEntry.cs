using Newtonsoft.Json;
using System.ComponentModel;

namespace wi23m027.v7.shared.Models
{

    public enum AuditEntryConsistency
    {
        CONSISTENT_NO_DOUBTS = 0,
        INCONSISTENT_WITH_WARNING = 1
    }
    public class ArchiveAuditEntry
    {
        public ArchiveAuditEntry()
        {
            Modifications = new List<ArchiveAuditEntryModification>();
        }
        public DateTime TimeStamp { get; set; }
        public string Action { get; set; }
        public string Operation { get; set; }
        public string UserId { get; set; }
        public string EntityType { get; set; }
        public string ObjectId { get; set; }
        public string AuditId { get; set; }
        public string TransactionId { get; set; }
        public void AddModificationsFromValues(dynamic oldValue, dynamic newValue, Deletedattributes deletedAttributes)
        {
            if (oldValue != null)
            {
                Dictionary<String, Object> oldValues = ConvertToDictionary(oldValue);
                foreach (var item in oldValues)
                {
                    if (item.Key.StartsWith("@"))
                        continue;
                    this.Modifications.Add(new ArchiveAuditEntryModification()
                    {
                        FieldName = item.Key,
                        OldValue = JsonConvert.SerializeObject(item.Value),
                    });
                }
            }
            if (newValue != null)
            {
                Dictionary<String, Object> newValues = ConvertToDictionary(newValue);
                foreach (var item in newValues)
                {
                    if (item.Key.StartsWith("@"))
                        continue;
                    var value = JsonConvert.SerializeObject(item.Value);
                    if (this.Modifications.Any(t => t.FieldName == item.Key))
                    {

                        this.Modifications.First(f => f.FieldName == item.Key).UpdateNewValue(value);
                    }
                    else
                    {
                        this.Modifications.Add(new ArchiveAuditEntryModification()
                        {
                            FieldName = item.Key,
                            NewValue = value
                        });
                    }
                }
            }
            if (deletedAttributes != null && deletedAttributes.Count > 0)
            {
                Modifications.Add(new ArchiveAuditEntryModification()
                {
                    DeletedValue = JsonConvert.SerializeObject(deletedAttributes)
                });
            }
        }
        private Dictionary<String, Object> ConvertToDictionary(dynamic dynObj)
        {
            var dictionary = new Dictionary<string, object>();
            foreach (PropertyDescriptor propertyDescriptor in TypeDescriptor.GetProperties(dynObj))
            {
                object obj = propertyDescriptor.GetValue(dynObj);
                dictionary.Add(propertyDescriptor.Name, obj);
            }
            return dictionary;
        }
        public List<ArchiveAuditEntryModification> Modifications { get; set; }
    }

    public class ArchiveAuditEntryModification
    {
        public string DeletedValue { get; set; }
        public string OldValue { get; set; }
        public string NewValue { get; set; }
        public string FieldName { get; set; }
        public string FieldId { get; set; }

        public void UpdateNewValue(string value)
        {
            this.NewValue = value;
        }
    }
}
