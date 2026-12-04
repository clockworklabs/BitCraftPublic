using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Runtime.CompilerServices;
using Sappy;
using ListExtensions = Unity.Collections.ListExtensions;

namespace BitCraft
{
    public partial class UserPrefChatTab
    {
        public event Action OnFiltersChange;

        public UserPrefString Name { get; }
        public UserPrefBool Local { get; }
        public UserPrefBool General { get; }
        public UserPrefBool LookingForGroup { get; }
        public UserPrefBool Trade { get; }
        public UserPrefBool System { get; }
        public UserPrefBool Whisper { get; }

        private string PrefsNamePrefix { get; }
        private bool ChannelsByDefault { get; }

        private Dictionary<ulong, int> ChannelsIndices { get; set; }
        private List<UserPrefBool> Channels { get; }
        public ReadOnlyCollection<UserPrefBool> AllChannels { get; }

        private Dictionary<ulong, int> ChannelsIndicesBuffer { get; set; }
        private List<UserPrefBool> ChannelsBuffer { get; }

        private bool Subscribed { get; set; }

        public UserPrefChatTab(string defaultName, [CallerMemberName] string prefsNamePrefix = "", bool localByDefault = false, bool generalByDefault = false, bool lookingForGroupByDefault = false, bool tradeByDefault = false, bool systemByDefault = false, bool whisperByDefault = false, bool channelsByDefault = false)
        {
            Name = new UserPrefString("Tab Name", defaultName, $"{prefsNamePrefix}Name");
            Local = new UserPrefBool("Local", localByDefault, $"{prefsNamePrefix}Local");
            General = new UserPrefBool("General", generalByDefault, $"{prefsNamePrefix}Region");
            LookingForGroup = new UserPrefBool("Looking For Group", lookingForGroupByDefault, $"{prefsNamePrefix}LookingForGroup");
            Trade = new UserPrefBool("Trade", tradeByDefault, $"{prefsNamePrefix}Trade");
            System = new UserPrefBool("System", systemByDefault, $"{prefsNamePrefix}System");
            Whisper = new UserPrefBool("Whisper", whisperByDefault, $"{prefsNamePrefix}Whisper");

            Local.ValueChanged += OnFiltersChanged;
            General.ValueChanged += OnFiltersChanged;
            LookingForGroup.ValueChanged += OnFiltersChanged;
            Trade.ValueChanged += OnFiltersChanged;
            System.ValueChanged += OnFiltersChanged;
            Whisper.ValueChanged += OnFiltersChanged;

            PrefsNamePrefix = prefsNamePrefix;
            ChannelsByDefault = channelsByDefault;

            Channels = new List<UserPrefBool>();
            AllChannels = Channels.AsReadOnly();
            ChannelsIndices = new Dictionary<ulong, int>();
            ChannelsIndicesBuffer = new Dictionary<ulong, int>();
            ChannelsBuffer = new List<UserPrefBool>();

            GameInitializer.onLoadingProgress += OnLoadingProgress;
        }

        private void OnLoadingProgress(float value, string message)
        {
            if (value < 1)
            {
                Unsubscribe();
            }
            else
            {
                Subscribe();
            }
        }

        private void Subscribe()
        {
            if (Subscribed) return;

            Subscribed = true;

            PlayerChatChannels.OnChannelsUpdate.Add(Sappy.SetChannels);

            Init();
        }

        private void Unsubscribe()
        {
            if (!Subscribed) return;

            Subscribed = false;

            PlayerChatChannels.OnChannelsUpdate.Remove(Sappy.SetChannels);
        }

        private void Init()
        {
            SetChannels(PlayerChatChannels.GetChannels());
        }

        private void OnFiltersChanged(bool _) => OnFiltersChange?.Invoke();

        [SapTarget]
        private void SetChannels(ReadOnlyCollection<ChatChannelData> value)
        {
            ChannelsBuffer.Clear();
            ChannelsBuffer.AddRange(Channels);

            Channels.Clear();
            ChannelsIndicesBuffer.Clear();
            foreach (var data in value)
            {
                var entityId = data.entityId;
                UserPrefBool userPref;
                if (ChannelsIndices.TryGetValue(entityId, out var index) && index >= 0)
                {
                    userPref = ChannelsBuffer[index];
                    userPref.UpdateLabel(data.name);
                }
                else
                {
                    userPref = new UserPrefBool(data.name, ChannelsByDefault, $"{PrefsNamePrefix}Channel{entityId}");
                }
                ChannelsIndicesBuffer.Add(entityId, Channels.Count);
                Channels.Add(userPref);
            }

            (ChannelsIndices, ChannelsIndicesBuffer) = (ChannelsIndicesBuffer, ChannelsIndices);
        }

        public bool IsChannelEnabled(ulong entityId)
        {
            var index = ChannelsIndices[entityId];
            return Channels[index].Value;
        }
    }
}