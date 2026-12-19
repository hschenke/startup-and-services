namespace StartupAndServices
{
    internal enum StartupSource
    {
        RegistryUser,
        RegistryMachine,
        RegistryMachine32,
        StartupFolderUser,
        StartupFolderCommon,
        ScheduledTask
    }

    internal sealed class StartupMetadata
    {
        public bool IsMine { get; private set; }
        public string OwnerLabel { get; private set; }
        public string Summary { get; private set; }
        public string RiskLevel { get; private set; }
        public string RiskReason { get; private set; }
        public string TooltipText { get; private set; }

        public StartupMetadata(
            bool isMine,
            string ownerLabel,
            string summary,
            string riskLevel,
            string riskReason,
            string tooltipText)
        {
            IsMine = isMine;
            OwnerLabel = ownerLabel;
            Summary = summary;
            RiskLevel = riskLevel;
            RiskReason = riskReason;
            TooltipText = tooltipText;
        }
    }

    internal sealed class StartupItem
    {
        public string Name { get; private set; }
        public string Command { get; private set; }
        public StartupSource Source { get; private set; }
        public string SourceLabel { get; private set; }
        public string Category { get; private set; }
        public bool IsEnabled { get; private set; }
        public string LocationKey { get; private set; }
        public bool IsMine { get; private set; }
        public string OwnerLabel { get; private set; }
        public string Summary { get; private set; }
        public string RiskLevel { get; private set; }
        public string RiskReason { get; private set; }
        public string TooltipText { get; private set; }

        public StartupItem(
            string name,
            string command,
            StartupSource source,
            string sourceLabel,
            string category,
            bool isEnabled,
            string locationKey,
            StartupMetadata meta)
        {
            Name = name;
            Command = command;
            Source = source;
            SourceLabel = sourceLabel;
            Category = category;
            IsEnabled = isEnabled;
            LocationKey = locationKey;
            IsMine = meta.IsMine;
            OwnerLabel = meta.OwnerLabel;
            Summary = meta.Summary;
            RiskLevel = meta.RiskLevel;
            RiskReason = meta.RiskReason;
            TooltipText = meta.TooltipText;
        }
    }
}
