using HarmonyLib;
using Vintagestory.API.Common;
using Vintagestory.API.Server;
using Vintagestory.API.Common.Entities;
using Vintagestory.API.MathTools;
using System.Linq;

namespace NoSpawnDamage
{
    [HarmonyPatch]
    public class NoSpawnDamageModSystem : ModSystem
    {
        public static ICoreAPI api;
        public Harmony harmony;

        private const string TARGET_PLAYER_NAME = "Flajakay";
        private const string TARGET_CLAIM_NAME = "spawn";

        public override void StartServerSide(ICoreServerAPI api)
        {
            NoSpawnDamageModSystem.api = api;
            api.World.Logger.Debug("[NoSpawnDamage] Mod loaded");

            if (!Harmony.HasAnyPatches(Mod.Info.ModID))
            {
                harmony = new Harmony(Mod.Info.ModID);
                harmony.PatchAll();
                api.World.Logger.Debug("[NoSpawnDamage] Harmony patches applied");
            }
        }

        [HarmonyPrefix]
        [HarmonyPatch(typeof(Entity), nameof(Entity.ReceiveDamage))]
        public static bool PreventDamageInSpawnClaim(Entity __instance, DamageSource damageSource, float damage)
        {
            if (ShouldBlockDamage(__instance, damageSource, damage))
            {
                return false;
            }
            return true;
        }

        private static bool ShouldBlockDamage(Entity entity, DamageSource damageSource, float damage)
        {
            IWorldAccessor world = entity.World;

            if (world?.Side != EnumAppSide.Server ||
                damageSource?.Type == EnumDamageType.Heal ||
                damage <= 0)
            {
                return false;
            }

            return IsPlayerInTargetClaim(entity, world);
        }

        private static bool IsPlayerInTargetClaim(Entity entity, IWorldAccessor world)
        {
            try
            {
                BlockPos entityPos = new BlockPos(
                    (int)entity.Pos.X, 
                    (int)entity.Pos.Y, 
                    (int)entity.Pos.Z, 
                    entity.Pos.Dimension
                );

                var claims = world.Claims?.Get(entityPos);
                if (claims == null || claims.Length == 0)
                {
                    return false;
                }

                foreach (var claim in claims)
                {
                    if (IsTargetClaim(claim, world))
                    {
                        return true;
                    }
                }
            }
            catch (System.Exception ex)
            {
                world.Logger.Error($"[NoSpawnDamage] Error checking land claim: {ex.Message}");
            }

            return false;
        }

        private static bool IsTargetClaim(LandClaim claim, IWorldAccessor world)
        {
            if (string.IsNullOrEmpty(claim.Description) || 
                !claim.Description.Equals(TARGET_CLAIM_NAME, System.StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }

            if (!string.IsNullOrEmpty(claim.OwnedByPlayerUid))
            {
                var player = world.AllPlayers.FirstOrDefault(p => p.PlayerUID == claim.OwnedByPlayerUid);
                if (player != null)
                {
                    return player.PlayerName.Equals(TARGET_PLAYER_NAME, System.StringComparison.OrdinalIgnoreCase);
                }
            }

            if (!string.IsNullOrEmpty(claim.LastKnownOwnerName))
            {
                return claim.LastKnownOwnerName.IndexOf(TARGET_PLAYER_NAME, System.StringComparison.OrdinalIgnoreCase) >= 0;
            }

            return false;
        }

        public override void Dispose()
        {
            harmony?.UnpatchAll(Mod.Info.ModID);
        }
    }
}