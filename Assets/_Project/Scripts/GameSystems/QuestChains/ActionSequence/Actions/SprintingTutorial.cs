using BitCraft.Spacetime;
using BitCraft.UI.Randy;
using BitCraft.UI.Randy.WorldSpace;
using Sappy;
using UnityEngine;

namespace BitCraft.Onboarding.New
{
    public partial class SprintingTutorial : AtomicAction
    {
        private PlayerActionController PlayerAction => PlayerActionController.Shared;

        private bool CompanionSet { get; set; }

        private SmallHexTile LastCoordinates { get; set; }
        private int CloseCount { get; set; }

        public override string Description =>
            "Spawns Wisp, which will guide the player on how to sprint. This action will wait until the player's followed all the necessary steps, and then despawn Wisp.";

        public override void Execute()
        {
            LastCoordinates = Player.Local.SmallHexTileCoordinates;
            Player.Local.PlayerMoved.Add(Sappy.OnLocalPlayerMoved);
            SpacetimeService.conn.Db.StaminaState.OnUpdate += OnStaminaUpdate;
        }

        public override void Tick()
        {
        }

        public override void SkipState()
        {
            DialogueContext.Cancel((ulong)Chain.id);
            Companion.Hide();
        }

        public override void Cleanup()
        {
            Player.Local.PlayerMoved.Remove(Sappy.OnLocalPlayerMoved);
            SpacetimeService.conn.Db.StaminaState.OnUpdate -= OnStaminaUpdate;
            ShowControlsUI.ForceShowControlsUI(ShowControlsUI.ControlUIType.Sprint, false);
        }

        [SapTarget]
        private void OnLocalPlayerMoved()
        {
            var coordinates = Player.Local.SmallHexTileCoordinates;

            if (!CompanionSet)
            {
                CompanionSet = true;

                SpawnInFront();

                ChatBubbles.Show(Companion.Transform, "Hey you! This way!");
            }
            else
            {
                Companion.GetTargetCoordinates(out var companionCoordinates);
                var distance = ((SmallHexTile)companionCoordinates).DistanceTo(coordinates);

                if (distance > 12)
                {
                    GetCloser();

                    ChatBubbles.Show(Companion.Transform, "Where are you going? This way!");
                }
                else if (distance <= 2 && Player.Local.IsRpWalking)
                {
                    SpawnAway();

                    CloseCount++;

                    if (CloseCount > 1)
                    {
                        ChatBubbles.Show(Companion.Transform, $"Try <style=icon-2>{BasicIcons.Sprint}</style><style=yellow><b>Sprinting</b></style> to catch me.");
                    }
                    else
                    {
                        ShowControlsUI.ForceShowControlsUI(ShowControlsUI.ControlUIType.Sprint, true);
                        UIState.SetOnOff(TogglableUI.ActionBar, true);
                        ChatBubbles.Show(Companion.Transform, "You won't catch me like that!");
                    }
                }
                else if (distance <= 2)
                {
                    Done();
                }
            }

            LastCoordinates = coordinates;
        }

        private void OnStaminaUpdate(EventContext dbEvent, StaminaState oldValue, StaminaState newValue)
        {
            if (oldValue.EntityId != Player.Local.EntityId || Player.Local.State.Stamina > 0)
            {
                return;
            }

            SpacetimeService.conn.Db.StaminaState.OnUpdate -= OnStaminaUpdate;

            const string text = @"Careful now! You can't sprint forever.
You will tire yourself out if you run <style=dialog-highlight>out of stamina.</style>
Be sure to keep an eye on your stamina when doing taxing actions.
You can start to recover by <style=dialog-highlight>not exerting yourself for a few seconds.</style>";

            DialogueContext.Enqueue(new DialogueProps
            {
                id = (ulong)Chain.id,
                speaker = DialogueSource.Wisp,
                speakerName = "???",
                text = text
            });
        }

        private void GetCloser()
        {
            var coordinates = Player.Local.LargeHexTileCoordinates.Coordinates;
            var direction = coordinates.DirectionOfPoint(Companion.Transform.position);
            var targetCoordinates = coordinates.Neighbor(direction, 2);

            SetCompanionPosition((LargeHexTile)targetCoordinates, false);
        }

        private void SpawnInFront()
        {
            var coordinates = Player.Local.SmallHexTileCoordinates.Coordinates;
            var direction = LastCoordinates.Coordinates.DirectionOfPoint(coordinates.ToCenterPosition());
            var targetCoordinates = Player.Local.LargeHexTileCoordinates.Coordinates.Neighbor(direction, 2);

            SetCompanionPosition((LargeHexTile)targetCoordinates, true);
        }

        private void SpawnAway()
        {
            var tile = GetNonSubmergedAwayTile(3);

            SetCompanionPosition(tile, true);
        }

        private LargeHexTile GetNonSubmergedAwayTile(int largeTileDist)
        {
            var dirs = (HexDirection[])HexDirectionExtensions.Flat.Clone();
            for (var i = 0; i < dirs.Length; i++)
            {
                var randomIndex = Random.Range(0, dirs.Length);
                (dirs[i], dirs[randomIndex]) = (dirs[randomIndex], dirs[i]);
            }

            var coordinates = Player.Local.LargeHexTileCoordinates.Coordinates;
            foreach (var dir in dirs)
            {
                var tile = (LargeHexTile)coordinates.Neighbor(dir, largeTileDist);
                if (!TerrainChunks.IsCellSubmerged(tile))
                {
                    return tile;
                }
            }

            return (LargeHexTile)coordinates.Neighbor(dirs[0], largeTileDist);
        }

        private void SetCompanionPosition(LargeHexTile coordinates, bool moveFast)
        {
            if (Companion.MoveTo(coordinates.CenterTile, moveFast))
            {
                return;
            }

            foreach (var direction in HexDirectionExtensions.Flat)
            {
                var neighbor = coordinates.Neighbor(direction);
                if (Companion.MoveTo(neighbor.CenterTile, moveFast))
                {
                    return;
                }
            }
        }
    }
}