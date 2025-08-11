namespace wi23m027.v7.shared.Models
{
    public class MetaDataModel
    {
        public string odatacontext { get; set; }
        public List<MetaItem> value { get; set; }
    }

    public class MetaItem
    {
        public bool IsKnowledgeManagementEnabled { get; set; }
        public string EntitySetName { get; set; }
        public string MetadataId { get; set; }
        public Displayname DisplayName { get; set; }
    }

    public class Displayname
    {
        public Localizedlabel[] LocalizedLabels { get; set; }
        public Userlocalizedlabel UserLocalizedLabel { get; set; }
    }

    public class Userlocalizedlabel
    {
        public string Label { get; set; }
        public int LanguageCode { get; set; }
        public bool IsManaged { get; set; }
        public string MetadataId { get; set; }
        public object HasChanged { get; set; }
    }

    public class Localizedlabel
    {
        public string Label { get; set; }
        public int LanguageCode { get; set; }
        public bool IsManaged { get; set; }
        public string MetadataId { get; set; }
        public object HasChanged { get; set; }
    }
}
