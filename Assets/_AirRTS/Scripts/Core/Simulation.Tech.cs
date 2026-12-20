using System.Linq;
using AirRTS.Data;
using AirRTS.Orders;
using UnityEngine;

namespace AirRTS.Core
{
    public sealed partial class Simulation
    {
        public GameRules.Upgrade NextUpgrade(int f)
        {
            int index = Economy[f].TechLevel - 1;
            return Rules != null && Rules.upgrades != null && index < 2 && index < Rules.upgrades.Length ? Rules.upgrades[index] : null;
        }

        CommandResult UpgradeTech(int f)
        {
            if (f < 0 || f >= FactionCount) return CommandResult.Refused("invalid faction");
            var hq = Headquarters(f);
            if (hq == null || !hq.Complete) return CommandResult.Refused("hq not ready");
            var row = NextUpgrade(f);
            if (row == null) return CommandResult.Refused("max tech");
            if (hq.UpgradeRemaining > 0) return CommandResult.Refused("upgrading");
            if (hq.Queue.Count > 0 || _jobs.Values.Any(job => job.Site == hq)) return CommandResult.Refused("hq busy");
            foreach (var group in row.requires.GroupBy(id => id))
                if (BuildingsOf(f).Count(b => b.Complete && b.Def.id == group.Key) < group.Count())
                    return CommandResult.Refused("missing prerequisites");
            if (Economy[f].Money < row.cost) return CommandResult.Refused("not enough money");
            Economy[f].Money -= row.cost;
            hq.UpgradeRemaining = Mathf.Max(1, row.seconds);
            return CommandResult.Done(hq.Id);
        }
    }
}
