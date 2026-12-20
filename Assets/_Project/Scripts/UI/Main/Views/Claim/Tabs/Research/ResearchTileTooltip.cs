using System.Linq;
using BitCraft.Spacetime;
using RishUI;
using RishUI.MemoryManagement;
using Roots;


namespace BitCraft.UI.Randy
{
    public partial class ClaimResearchTab
    {
        // TODO: Refactor
        public partial class ResearchTileTooltip : RishElement<ClaimResearchTileTooltipProps>
        {
            protected override Element Render()
            {
                if (!ClaimState.TryGet(Props.claimEntityId, out var claimDesc)) return Element.Null;

                var claimTechState = SpacetimeService.conn.Db.ClaimTechState.EntityId.Find(claimDesc.EntityId);
                if (claimTechState == null) return Element.Null;

                var claimTechDesc = SpacetimeService.conn.Db.ClaimTechDesc.Id.Find(Props.claimTechId);
                var playerPerms = claimDesc.GetClaimMemberPermissions(Player.LocalEntityId);
                var isOwner = playerPerms >= ClaimMemberPermissionsCode.CoOwner;

                Children inputChildren = new Children();
                foreach (ItemStack itemStack in claimTechDesc.Input)
                {
                    inputChildren.Add(itemStack.ItemType switch
                    {
                        ItemType.Item => ItemInstance.Create(id: itemStack.ItemId, quantity: itemStack.Quantity),
                        ItemType.Cargo => CargoInstance.Create(id: itemStack.ItemId, quantity: itemStack.Quantity),
                    });
                }

                return Div.Create(
                    className: new ClassName()
                    {
                        "claim-research-tooltip",
                        "align-items-center",
                        "text-middle-center",
                        "themed",
                    },
                    children: new Children
                    {
                        VStack.Create(
                            gap: 2,
                            className: new ClassName()
                            {
                                "align-items-center",
                                "text-center",
                                "themed",
                            },
                            children: new Children
                            {
                                CreateHeaderElement(isOwner),
                                isOwner ? P.Create(className: new ClassName(){"text-azure", "themed"}, text: claimTechDesc.Description) : Element.Null,
                                CreateWarningElements(isOwner, claimTechState, claimTechDesc),

                                isOwner ? HStack.Create(
                                    gap: 2,
                                    className: new ClassName()
                                    {
                                        "align-items-center",
                                        "text-middle-center",
                                    },
                                    children: new Children
                                    {
                                        BadgeLabel.Create(badge: BasicIcons.Supplies, label: $"{{0}} supplies|~{claimTechDesc.SuppliesCost}", bold: true),
                                        BadgeLabel.Create(badge: BasicIcons.Timer, label: $"{TimeFormat.Short(claimTechDesc.ResearchTime)}", bold: true)
                                    }) : Element.Null,
                                isOwner && inputChildren.Count > 0 ? HStack.Create(
                                    gap: 2,
                                    className: new ClassName()
                                    {
                                        "align-items-center",
                                        "text-middle-center",
                                    },
                                    children: inputChildren
                                    ) : Element.Null,
                            }),
                    });
            }

            [RequiresManagedContext]
            private Children CreateWarningElements(bool isOwner, ClaimTechState claimTechState, ClaimTechDesc claimTechDesc)
            {
                var children = new Children();
                if (isOwner)
                {
                    if (claimTechState.Researching != 0)
                    {
                        children.Add(P.Create(className: "text-red", text: "Already researching another upgrade."));
                    }

                    var unlearnedRequirements = claimTechDesc.Requirements.Where(a => !claimTechState.Learned.Contains(a)).ToArray();
                    if (unlearnedRequirements.Any())
                    {
                        var text = "Requires ";
                        for (int i = 0, n = unlearnedRequirements.Length; i < n; i++)
                        {
                            var requirement = unlearnedRequirements[i];
                            if (!claimTechState.Learned.Contains(requirement))
                            {
                                var requiredTech = SpacetimeService.conn.Db.ClaimTechDesc.Id.Find((int)requirement);
                                if (requiredTech != null)
                                {
                                    text = $"{{0}}{{1}}|~{text}|~{ClaimModalCommon.GetResearchTechName(requiredTech)}";
                                    if (n > 1)
                                    {
                                        if (i == n - 2)
                                        {
                                            if (n > 2)
                                            {
                                                text = $"{{0}}, and |~{text}";
                                            }
                                            else
                                            {
                                                text = $"{{0}} and |~{text}";
                                            }
                                        }
                                        else if (i < n - 2)
                                        {
                                            if (n > 2)
                                            {
                                                text = $"{{0}}, |~{text}";
                                            }
                                            else
                                            {
                                                text = $"{{0}} and |~{text}";
                                            }
                                        }
                                    }
                                }
                            }
                        }
                        children.Add(P.Create(className: "text-red", text: text));
                    }
                }
                else
                {
                    children.Add(P.Create(className: "text-red",
                        text: "Only the claim owner can choose what to research."));
                }

                return children;
            }

            [RequiresManagedContext]
            private Element CreateHeaderElement(bool isOwner)
            {
                return H5.Create(
                    className: new ClassName
                    {
                        "text-azure",
                        "themed",
                    },
                    text: isOwner ? Props.claimTechName : "Not Claim Owner");
            }
        }

        [RishValueType]
        public struct ClaimResearchTileTooltipProps
        {
            public ulong claimEntityId;
            public int claimTechId;
            public RishString claimTechName;
        }
    }
}