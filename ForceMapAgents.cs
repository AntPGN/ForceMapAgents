using System;
using CounterStrikeSharp.API;
using CounterStrikeSharp.API.Core;
using CounterStrikeSharp.API.Core.Attributes;
using CounterStrikeSharp.API.Modules.Events;
using CounterStrikeSharp.API.Modules.Timers;

namespace ForceMapAgents
{
    [MinimumApiVersion(292)]
    public class ForceMapAgentsPlugin : BasePlugin
    {
        public override string ModuleName    => "Force Map Agents";
        public override string ModuleVersion => "1.1.0";
        public override string ModuleAuthor  => "Ant";

        private readonly float _applyDelay   = 0.10f;
        private readonly bool  _reapply      = true; // fight late overrides
        private readonly float _reapplyDelay = 0.50f;

        private readonly string _defaultCt = "characters/models/ctm_sas/ctm_sas.vmdl";
        private readonly string _defaultT  = "characters/models/tm_phoenix/tm_phoenix.vmdl";

        public override void Load(bool hotReload)
        {
            Console.WriteLine($"[ForceMapAgents] Loaded v{ModuleVersion}");
            RegisterEventHandler<EventPlayerSpawn>(OnPlayerSpawn);
        }

        private HookResult OnPlayerSpawn(EventPlayerSpawn ev, GameEventInfo info)
        {
            var c = ev.Userid;
            if (c is null || !c.IsValid || c.PlayerPawn is null)
                return HookResult.Continue;

            var pawn = c.PlayerPawn.Value;
            if (pawn != null && pawn.IsValid)
            {
                // Log the model the map/engine gave us BEFORE override.
                var current = pawn.CBodyComponent?.SceneNode?
                    .GetSkeletonInstance()?.ModelState?.ModelName;

                Console.WriteLine($"[ForceMapAgents] Map default for {c.PlayerName} (team {c.TeamNum}) = '{current ?? "<null>"}'");
            }

            // Delay override so we see original first.
            AddTimer(_applyDelay, () => ForceModel(c), TimerFlags.STOP_ON_MAPCHANGE);
            if (_reapply)
                AddTimer(_reapplyDelay, () => ForceModel(c), TimerFlags.STOP_ON_MAPCHANGE);

            return HookResult.Continue;
        }

        private void ForceModel(CCSPlayerController c)
        {
            try
            {
                if (c is null || !c.IsValid || c.PlayerPawn is null)
                    return;

                var pawn = c.PlayerPawn.Value;
                if (pawn is null || !pawn.IsValid)
                    return;

                var model = NormalizeModelPath(PickModelForTeam(c.TeamNum));
                if (string.IsNullOrWhiteSpace(model))
                    return;

                pawn.SetModel(model);

                var after = pawn.CBodyComponent?.SceneNode?
                    .GetSkeletonInstance()?.ModelState?.ModelName;

                Console.WriteLine($"[ForceMapAgents] Forced '{model}' on {c.PlayerName}. Now = '{after ?? "<null>"}'");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[ForceMapAgents] ForceModel error: {ex.Message}");
            }
        }

        private string PickModelForTeam(int teamNum)
        {
            // 2 = T, 3 = CT
            if (teamNum == 3) return _defaultCt;
            if (teamNum == 2) return _defaultT;
            return string.Empty;
        }

        private static string NormalizeModelPath(string path)
        {
            if (string.IsNullOrWhiteSpace(path))
                return path;

            // Convert
            if (path.EndsWith(".vmdl_c", StringComparison.OrdinalIgnoreCase))
                path = path[..^2]; // remove the trailing "_c"

            // Fix bad paths
            if (path.StartsWith("models/", StringComparison.OrdinalIgnoreCase))
                path = path.Substring("models/".Length);

            return path;
        }
    }
}
