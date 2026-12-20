using System.Collections.Generic;
using System.Linq;
using BitCraft.Internationalization;
using BitCraft.Spacetime;

namespace BitCraft.UI.Randy
{
    public static class EmpireNotificationUtilities
    {
        /*  Note Missing Notifications:
            You Got New Rank
            You Submitted Your Empire
            Empire Submitted to You
            Your Empire Dissolved
            Your Empire’s Directive Updated
        */

        private static readonly Dictionary<byte, string>
            _empireNotificationTitles = new()
            {
                { (byte)Global.EmpireNotificationType.None, "New Event" },
                { (byte)Global.EmpireNotificationType.NewMember, "New Citizen" },
                { (byte)Global.EmpireNotificationType.MemberLeft, "Citizen Left" },
                { (byte)Global.EmpireNotificationType.MarkedForSiege, "Marked for Siege" },
                { (byte)Global.EmpireNotificationType.StartedSiege, "Siege Started" },
                { (byte)Global.EmpireNotificationType.StartedDefense, "Siege Started" },
                { (byte)Global.EmpireNotificationType.SuccessfulSiege, "Siege Won" },
                { (byte)Global.EmpireNotificationType.SuccessfulDefense, "Siege Won" },
                { (byte)Global.EmpireNotificationType.FailedSiege, "Siege Lost" },
                { (byte)Global.EmpireNotificationType.FailedDefense, "Siege Lost" },
                { (byte)Global.EmpireNotificationType.WatchtowerBuilt, "New Watchtower" },
                { (byte)Global.EmpireNotificationType.ClaimJoined, "Settlement Submitted" },
                { (byte)Global.EmpireNotificationType.ClaimLeft, "Settlement Seceded" },
                { (byte)Global.EmpireNotificationType.Donation, "New Donation" },
                { (byte)Global.EmpireNotificationType.DonationByProxy, "New Gift" },
            };

        public static string GetTitleForNotification(Global.EmpireNotificationState notification)
        {
            switch (notification.NotificationType)
            {
                case Global.EmpireNotificationType.NewMember:
                case Global.EmpireNotificationType.MemberLeft:
                    {
                        if (NotificationSubjectIsLocalPlayer(notification))
                        {
                            return notification.NotificationType == Global.EmpireNotificationType.NewMember
                                ? "Joined Empire"
                                : "Left Empire";
                        }

                        break;
                    }
            }
            return _empireNotificationTitles.GetValueOrDefault((byte)notification.NotificationType, "New Event");
        }

        private static readonly Dictionary<byte, string>
            _empireNotificationSymbols = new()
            {
                { (byte)Global.EmpireNotificationType.None, SimplifiedIcons.Empire },
                { (byte)Global.EmpireNotificationType.NewMember, BasicIcons.User },
                { (byte)Global.EmpireNotificationType.MemberLeft, BasicIcons.User },
                { (byte)Global.EmpireNotificationType.MarkedForSiege, BasicIcons.CrossSwords },
                { (byte)Global.EmpireNotificationType.StartedSiege, BasicIcons.CrossSwords },
                { (byte)Global.EmpireNotificationType.StartedDefense, BasicIcons.CrossSwords },
                { (byte)Global.EmpireNotificationType.SuccessfulSiege, BasicIcons.SettlementNew },
                { (byte)Global.EmpireNotificationType.SuccessfulDefense, BasicIcons.SettlementNew },
                { (byte)Global.EmpireNotificationType.FailedSiege, BasicIcons.SettlementLost },
                { (byte)Global.EmpireNotificationType.FailedDefense, BasicIcons.SettlementLost },
                { (byte)Global.EmpireNotificationType.WatchtowerBuilt, BasicIcons.Watchtower },
                { (byte)Global.EmpireNotificationType.ClaimJoined, BasicIcons.Claim },
                { (byte)Global.EmpireNotificationType.ClaimLeft, BasicIcons.Claim },
                { (byte)Global.EmpireNotificationType.Donation, BasicIcons.Gem }, //note: not used
                { (byte)Global.EmpireNotificationType.DonationByProxy, BasicIcons.Gem }, //note: not used
            };

        public static string GetSymbolForNotification(Global.EmpireNotificationState notification)
        {
            return _empireNotificationSymbols.GetValueOrDefault((byte)notification.NotificationType, SimplifiedIcons.Empire);
        }

        public static string GetSubTitleForNotification(Global.EmpireNotificationState notification)
        {
            var notificationType = notification.NotificationType;
            switch (notificationType)
            {
                case Global.EmpireNotificationType.None:
                    break;
                case Global.EmpireNotificationType.Donation:
                case Global.EmpireNotificationType.DonationByProxy:
                case Global.EmpireNotificationType.NewMember:
                case Global.EmpireNotificationType.MemberLeft:
                    {
                        var empire = SpacetimeService.global.Db.EmpireState.EntityId.Find(notification.EmpireEntityId);
                        return empire != null && !string.IsNullOrEmpty(empire.CensoredName) ? I18N.DontLocalize(empire.CensoredName) : "Empire";
                    }
                case Global.EmpireNotificationType.StartedDefense:
                case Global.EmpireNotificationType.MarkedForSiege:
                case Global.EmpireNotificationType.StartedSiege:
                case Global.EmpireNotificationType.ClaimLeft:
                case Global.EmpireNotificationType.ClaimJoined:
                case Global.EmpireNotificationType.SuccessfulSiege:
                case Global.EmpireNotificationType.FailedSiege:
                case Global.EmpireNotificationType.WatchtowerBuilt:
                case Global.EmpireNotificationType.SuccessfulDefense:
                case Global.EmpireNotificationType.FailedDefense:
                    {
                        var coords = notification.TextReplacement[0];
                        var split = coords.Split(',');
                        if (split.Length == 2)
                        {
                            var n = split[0].Replace("N:", "");
                            var e = split[1].Replace("E:", "");

                            if (int.TryParse(e, out var x) &&
                                int.TryParse(n, out var z))
                            {
                                var smallHexTile = new SmallHexTile(new OffsetCoordinates(x * 3, z * 3, Dimensions.OVERWORLD));
                                var empireNodeStates = SpacetimeService.global.Db.EmpireNodeState.EmpireEntityId.Filter(notification.EmpireEntityId);
                                foreach (var node in empireNodeStates)
                                {
                                    var smallHexTileLocation = (SmallHexTile)node.Location;
                                    if (smallHexTileLocation == smallHexTile &&
                                        BuildingNicknameState.TryGet(node.EntityId, out var buildingNicknameState))
                                    {
                                        return !string.IsNullOrEmpty(buildingNicknameState.CensoredNickname)
                                            ? I18N.DontLocalize(buildingNicknameState.CensoredNickname)
                                            : "Watchtower";
                                    }
                                }
                            }
                        }

                        break;
                    }
            }

            return "";
        }

        private static bool NotificationSubjectIsLocalPlayer(Global.EmpireNotificationState notificationState)
        {
            if (Player.Local == null ||
                Player.Local.State == null) return false;

            //note: unsafe if format ever changes
            var username = GetEmpireNotificationUserName(notificationState);
            return Player.Local.State.Username.Equals(username);
        }

        public static string GetEmpireNotificationUserName(Global.EmpireNotificationState notificationState)
        {
            return !notificationState.TextReplacement.Any() ? string.Empty : notificationState.TextReplacement[0];
        }

        public static int GetEmpireNotificationAmount(Global.EmpireNotificationState notificationState)
        {
            return notificationState.TextReplacement.Count <= 1 ||
                   !int.TryParse(notificationState.TextReplacement[1], out var amount)
                ? 0
                : amount;
        }

        private static readonly HashSet<byte> _displayedPlayerIconInEventSideNotification = new()
        {
            // (byte)Global.EmpireNotificationType.Rank, //todo
            (byte)Global.EmpireNotificationType.NewMember,
            (byte)Global.EmpireNotificationType.MemberLeft,
            // (byte)Global.EmpireNotificationType.Subscribed, //todo,
            (byte)Global.EmpireNotificationType.Donation,
            (byte)Global.EmpireNotificationType.DonationByProxy,
        };

        public static bool ShouldDisplayPlayerPortrait(Global.EmpireNotificationType notificationType) =>
            _displayedPlayerIconInEventSideNotification.Contains((byte)notificationType);

        private static readonly HashSet<byte> _empireNotificationsToIgnoreInSide_Highlight = new()
        {
            (byte)Global.EmpireNotificationType.Donation,
            (byte)Global.EmpireNotificationType.DonationByProxy,
        };

        public static bool DisplayEmpireEventSideNotification_Highlight(Global.EmpireNotificationState notificationState)
        {
            if (NotificationSubjectIsLocalPlayer(notificationState)) return false;

            //local only
            var playerEmpireEntityId = SpacetimeService.global.Db.EmpirePlayerDataState.EntityId.Find(Player.LocalEntityId)?.EmpireEntityId;
            if (notificationState.EmpireEntityId != playerEmpireEntityId) return false;

            // TODO: Check rank and if subscribed
            // if (notificationState.NotificationType is
            //     Global.EmpireNotificationType.MemberLeft or
            //     Global.EmpireNotificationType.NewMember
            //     )
            // {
            // }

            return !_empireNotificationsToIgnoreInSide_Highlight.Contains((byte)notificationState.NotificationType);
        }

        private static readonly HashSet<byte> _empireNotificationsInSide_Loot = new()
        {
            (byte)Global.EmpireNotificationType.Donation,
            (byte)Global.EmpireNotificationType.DonationByProxy,
        };

        public static bool DisplayEmpireEventSideNotification_Loot(Global.EmpireNotificationState notificationState)
        {
            //local only
            var playerEmpireEntityId = SpacetimeService.global.Db.EmpirePlayerDataState.EntityId.Find(Player.LocalEntityId)?.EmpireEntityId;
            if (notificationState.EmpireEntityId != playerEmpireEntityId) return false;

            if (NotificationSubjectIsLocalPlayer(notificationState)) return false;
            return _empireNotificationsInSide_Loot.Contains((byte)notificationState.NotificationType);
        }

        private static readonly HashSet<byte> EmpireNotificationsToIgnoreInBanner = new()
        {
            (byte)Global.EmpireNotificationType.Donation,
            (byte)Global.EmpireNotificationType.DonationByProxy,
        };

        public static bool DisplayEmpireEventBannerNotification(Global.EmpireNotificationState notificationState)
        {
            switch (notificationState.NotificationType)
            {
                case Global.EmpireNotificationType.MemberLeft:
                case Global.EmpireNotificationType.NewMember:
                    {
                        if (!NotificationSubjectIsLocalPlayer(notificationState))
                            return false;
                        break;
                    }
            }

            return !EmpireNotificationsToIgnoreInBanner.Contains((byte)notificationState.NotificationType);
        }

        public static string GetEmpireDonationText(Global.EmpireNotificationType notificationType, string username)
        {
            switch (notificationType)
            {
                // TODO - Shard Donation [or any other item donation] is half supported. Will need an extra enum for ShardDonation and ShardDonationByProxy if we fully support it.
                case Global.EmpireNotificationType.Donation: return $"{{0}} donated|~{ItemDesc.EmpireCurrencyName}";
                case Global.EmpireNotificationType.DonationByProxy: return $"{{0}} gifted by {{1}}|~{ItemDesc.EmpireCurrencyName}|~{username}";
            }

            return string.Empty;
        }

    }
}