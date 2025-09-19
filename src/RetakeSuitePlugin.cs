using CounterStrikeSharp.API;
using CounterStrikeSharp.API.Core;
using CounterStrikeSharp.API.Core.Attributes;
using CounterStrikeSharp.API.Core.Attributes.Registration;
using CounterStrikeSharp.API.Modules.Admin;
using CounterStrikeSharp.API.Modules.Cvars;
using CounterStrikeSharp.API.Modules.Commands;
using CounterStrikeSharp.API.Modules.Utils;
using System.IO;

namespace RetakeSuite
{
    public class RetakeSuitePlugin : BasePlugin
    {
        public override string ModuleName => "RetakeSuite (All-in-One Retakes)";
        public override string ModuleVersion => "0.1.0";
        public override string ModuleAuthor => "Micka";
        public override string ModuleDescription => "Retakes suite + !retake + MatchZy bridge";

        private const string PersistCfgPath = "csgo/cfg/retakesuite.cfg";
        private const string RetakeCvar = "retakes_enabled";
        private const string Tag = "[Retake]";

        public override void Load(bool hotReload)
        {
            Server.PrintToConsole("[RetakeSuite] Loaded (sanity)");
            AddCommandListener("say", OnSay);
            AddCommandListener("say_team", OnSay);
            TryLoadPersistedState();
        }

        [ConsoleCommand("css_retake")]
        [CommandHelper(whoCanExecute: CommandUsage.CLIENT_AND_SERVER, usage: "!retake [on|off]")]
        [RequiresPermissions("@css/admin")]
        public void CmdRetake(CCSPlayerController? caller, CommandInfo info)
        {
            var arg = info.ArgCount >= 2 ? info.GetArg(1)?.ToLowerInvariant() : null;
            if (arg == "on")  { ActivateRetakes("Commande admin"); return; }
            if (arg == "off") { DeactivateRetakes("Commande admin"); return; }
            if (IsOn()) DeactivateRetakes("Toggle"); else ActivateRetakes("Toggle");
        }

        private HookResult OnSay(CCSPlayerController? player, CommandInfo cmd)
        {
            var text = cmd.ArgCount >= 2 ? cmd.GetArg(1) : string.Empty;
            if (string.IsNullOrWhiteSpace(text)) return HookResult.Continue;

            var msg = text.Trim().ToLowerInvariant();

            if (msg == "!retake" || msg == ".retake")
            {
                if (!HasAdminPerm(player))
                {
                    player?.PrintToChat($"{Tag} Tu n'as pas la permission.");
                    return HookResult.Continue;
                }
                if (IsOn()) DeactivateRetakes("Toggle chat"); else ActivateRetakes("Toggle chat");
                return HookResult.Continue;
            }

            if (msg.StartsWith("!prac") || msg.StartsWith(".prac"))
            {
                if (IsOn()) DeactivateRetakes("MatchZy practice");
                return HookResult.Continue;
            }

            return HookResult.Continue;
        }

        private static bool HasAdminPerm(CCSPlayerController? p)
            => p == null || CounterStrikeSharp.API.Modules.Admin.AdminManager.PlayerHasPermissions(p, "@css/admin");

        private static bool IsOn()
        {
            var cvar = ConVar.Find(RetakeCvar);
            return cvar != null && cvar.GetPrimitiveValue<bool>();
        }

        private static void SetOn(bool on) => Server.ExecuteCommand($"{RetakeCvar} {(on ? 1 : 0)}");

        private void ActivateRetakes(string reason)
        {
            Server.ExecuteCommand("css_exitprac");
            SetOn(true);
            Announce($"{Tag} ACTIVÉ", reason);
            SaveState();
        }

        private void DeactivateRetakes(string reason)
        {
            SetOn(false);
            Announce($"{Tag} DÉSACTIVÉ", reason);
            SaveState();
        }

        private static void Announce(string msg, string? reason)
        {
            var why = string.IsNullOrEmpty(reason) ? "" : $" ({reason})";
            Server.PrintToChatAll($"{msg}{why}");
            foreach (var p in Utilities.GetPlayers())
                if (p != null && p.IsValid) p.PrintToCenter(msg);
        }

        private void SaveState()
        {
            try {
                Directory.CreateDirectory(Path.GetDirectoryName(PersistCfgPath)!);
                File.WriteAllText(PersistCfgPath, $"{RetakeCvar} {(IsOn() ? 1 : 0)}\n");
            } catch {}
        }
        private void TryLoadPersistedState()
        {
            try {
                if (File.Exists(PersistCfgPath))
                    SetOn(File.ReadAllText(PersistCfgPath).Contains($"{RetakeCvar} 1"));
            } catch {}
        }
    }
}
