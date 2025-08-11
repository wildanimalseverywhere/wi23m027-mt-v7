namespace wi23m027.v7.shared.Models
{
    public static class EntityAttributeExtensions
    {
        public static List<Attribute> GetAttributesByColumnMasks(this EntityAttributeModel model, List<int> columns)
        {
            if (model == null || model.Attributes == null)
                return null;
            return model.Attributes.ToList().Where(f => columns != null && columns.Contains(f.ColumnNumber)).ToList();
        }
    }
    public class EntityAttributeModel
    {
        public string odatacontext { get; set; }
        public string MetadataId { get; set; }
        public object HasChanged { get; set; }
        public int ActivityTypeMask { get; set; }
        public bool AutoRouteToOwnerQueue { get; set; }
        public bool CanTriggerWorkflow { get; set; }
        public bool EntityHelpUrlEnabled { get; set; }
        public string EntityHelpUrl { get; set; }
        public bool IsDocumentManagementEnabled { get; set; }
        public bool IsOneNoteIntegrationEnabled { get; set; }
        public bool IsInteractionCentricEnabled { get; set; }
        public bool IsKnowledgeManagementEnabled { get; set; }
        public bool IsSLAEnabled { get; set; }
        public bool IsBPFEntity { get; set; }
        public bool IsDocumentRecommendationsEnabled { get; set; }
        public bool IsMSTeamsIntegrationEnabled { get; set; }
        public object SettingOf { get; set; }
        public object DataProviderId { get; set; }
        public object DataSourceId { get; set; }
        public bool AutoCreateAccessTeams { get; set; }
        public bool IsActivity { get; set; }
        public bool IsActivityParty { get; set; }
        public bool IsAvailableOffline { get; set; }
        public bool IsChildEntity { get; set; }
        public bool IsAIRUpdated { get; set; }
        public object IconLargeName { get; set; }
        public object IconMediumName { get; set; }
        public object IconSmallName { get; set; }
        public object IconVectorName { get; set; }
        public bool IsCustomEntity { get; set; }
        public bool IsBusinessProcessEnabled { get; set; }
        public bool SyncToExternalSearchIndex { get; set; }
        public bool IsOptimisticConcurrencyEnabled { get; set; }
        public bool ChangeTrackingEnabled { get; set; }
        public bool IsImportable { get; set; }
        public bool IsIntersect { get; set; }
        public bool IsManaged { get; set; }
        public bool IsEnabledForCharts { get; set; }
        public bool IsEnabledForTrace { get; set; }
        public bool IsValidForAdvancedFind { get; set; }
        public int DaysSinceRecordLastModified { get; set; }
        public string MobileOfflineFilters { get; set; }
        public bool IsReadingPaneEnabled { get; set; }
        public bool IsQuickCreateEnabled { get; set; }
        public string LogicalName { get; set; }
        public int ObjectTypeCode { get; set; }
        public string OwnershipType { get; set; }
        public string PrimaryNameAttribute { get; set; }
        public string PrimaryImageAttribute { get; set; }
        public string PrimaryIdAttribute { get; set; }
        public object RecurrenceBaseEntityLogicalName { get; set; }
        public string ReportViewName { get; set; }
        public string SchemaName { get; set; }
        public string IntroducedVersion { get; set; }
        public bool IsStateModelAware { get; set; }
        public bool EnforceStateTransitions { get; set; }
        public object ExternalName { get; set; }
        public string EntityColor { get; set; }
        public string LogicalCollectionName { get; set; }
        public object ExternalCollectionName { get; set; }
        public string CollectionSchemaName { get; set; }
        public string EntitySetName { get; set; }
        public bool IsEnabledForExternalChannels { get; set; }
        public bool IsPrivate { get; set; }
        public bool UsesBusinessDataLabelTable { get; set; }
        public bool IsLogicalEntity { get; set; }
        public bool HasNotes { get; set; }
        public bool HasActivities { get; set; }
        public bool HasFeedback { get; set; }
        public bool IsSolutionAware { get; set; }
        public DateTime CreatedOn { get; set; }
        public DateTime ModifiedOn { get; set; }
        public Displayname DisplayName { get; set; }
        public object[] Settings { get; set; }
        public Attribute[] Attributes { get; set; }
    }




    public class Attribute
    {
        public int ColumnNumber { get; set; }
        public string LogicalName { get; set; }
        public string MetadataId { get; set; }
        public string odatatype { get; set; }
    }
}
