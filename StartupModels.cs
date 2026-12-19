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

    internal sealed class StartupItem
    {
        public string Name { get; private set; }
        public string Command { get; private set; }
        public StartupSource Source { get; private set; }
        public string SourceLabel { get; private set; }
        public string Category { get; private set; }
        public bool IsEnabled { get; private set; }
        public string LocationKey { get; private set; }

        public StartupItem(
            string name,
            string command,
            StartupSource source,
            string sourceLabel,
            string category,
            bool isEnabled,
            string locationKey)
        {
            Name = name;
            Command = command;
            Source = source;
            SourceLabel = sourceLabel;
            Category = category;
            IsEnabled = isEnabled;
            LocationKey = locationKey;
        }
    }
}
