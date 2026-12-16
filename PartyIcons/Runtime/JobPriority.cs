using System;
using System.Collections.Generic;
using PartyIcons.Entities;

namespace PartyIcons.Runtime;

internal static class JobPriority
{
    internal static readonly RoleId[] Slots =
        [RoleId.MT, RoleId.OT, RoleId.H1, RoleId.H2, RoleId.M1, RoleId.M2, RoleId.R1, RoleId.R2];

    internal static string[] Defaults() =>
        ["WAR DRK", "PLD GNB", "WHM AST", "SCH SGE", "SAM MNK VPR", "DRG NIN RPR", "BRD DNC MCH", "BLM PCT RDM SMN"];

    internal readonly record struct Member(string Id, Job Job, GenericRole Role);

    internal static bool Compatible(GenericRole group, RoleId slot) => group switch
    {
        GenericRole.Tank => slot is RoleId.MT or RoleId.OT,
        GenericRole.Healer => slot is RoleId.H1 or RoleId.H2,
        GenericRole.Melee or GenericRole.Ranged => slot is RoleId.M1 or RoleId.M2 or RoleId.R1 or RoleId.R2,
        _ => false
    };

    internal static bool Parse(string[]? rows, out Job[][] result, out string error)
    {
        result = new Job[Slots.Length][];
        error = "設定格式錯誤, 請重設";
        if (rows == null || rows.Length != Slots.Length) return false;
        var seen = new HashSet<Job>();
        for (int i = 0; i < rows.Length; i++)
        {
            var tokens = (rows[i] ?? "").ToUpperInvariant().Split(
                new char[] { ' ', ',', '、', '，', '\t' }, StringSplitOptions.RemoveEmptyEntries);
            result[i] = new Job[tokens.Length];
            for (int j = 0; j < tokens.Length; j++)
            {
                string code = tokens[j] == "VPR" ? "VIP" : tokens[j];
                if (code.Length != 3 || !Enum.TryParse<Job>(code, out var job) || !Enum.IsDefined(job) || job.ToString() != code ||
                    job == Job.ADV || !Compatible(job.GetRole(), Slots[i]))
                {
                    error = $"第 {i+1} 列職業錯誤 - {tokens[j]}";
                    return false;
                }
                if (!seen.Add(job))
                {
                    error = $"職業重複 - {tokens[j]}";
                    return false;
                }
                result[i][j] = job;
            }
        }
        error = "";
        return true;
    }

    internal static Dictionary<string, RoleId> Assign(List<Member> members,
        Dictionary<string, RoleId> called, Dictionary<string, RoleId> fixedRoles, Job[][] rows)
    {
        var result = new Dictionary<string, RoleId>();
        var free = new HashSet<RoleId>(Slots);
        foreach (var member in members)
            if (called.TryGetValue(member.Id, out var role) && free.Remove(role))
                result[member.Id] = role;
        foreach (var member in members)
            if (!result.ContainsKey(member.Id) && fixedRoles.TryGetValue(member.Id, out var role)
                && Compatible(member.Role, role) && free.Remove(role))
                result[member.Id] = role;

        // Reserve all explicit choices before filling gaps in party order.
        for (int i = 0; i < Slots.Length; i++)
        {
            var slot = Slots[i];
            if (!free.Contains(slot)) continue;
            foreach (var job in rows[i])
            {
                foreach (var member in members)
                {
                    if (member.Job != job || !Compatible(member.Role, slot) || result.ContainsKey(member.Id)) continue;
                    result[member.Id] = slot;
                    free.Remove(slot);
                    break;
                }
                if (!free.Contains(slot)) break;
            }
        }
        foreach (var member in members)
        {
            if (result.ContainsKey(member.Id)) continue;
            foreach (var slot in Fallback(member.Role))
                if (free.Remove(slot))
                {
                    result[member.Id] = slot;
                    break;
                }
        }
        return result;
    }

    private static ReadOnlySpan<RoleId> Fallback(GenericRole group) => group switch
    {
        GenericRole.Tank => [RoleId.MT, RoleId.OT],
        GenericRole.Healer => [RoleId.H1, RoleId.H2],
        GenericRole.Melee => [RoleId.M1, RoleId.M2, RoleId.R1, RoleId.R2],
        GenericRole.Ranged => [RoleId.R1, RoleId.R2, RoleId.M1, RoleId.M2],
        _ => []
    };
}
