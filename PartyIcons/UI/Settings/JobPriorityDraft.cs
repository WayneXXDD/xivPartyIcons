using System;
using System.Collections.Generic;
using PartyIcons.Entities;
using PartyIcons.Runtime;

namespace PartyIcons.UI.Settings;

// The saved format stays slot-based so existing rankings survive editing.
internal sealed class JobPriorityDraft
{
    internal static readonly (string Label, Job[] Jobs)[] Groups =
    [
        ("坦克", [Job.PLD, Job.WAR, Job.DRK, Job.GNB]),
        ("補師", [Job.WHM, Job.SCH, Job.AST, Job.SGE]),
        ("近戰", [Job.MNK, Job.DRG, Job.NIN, Job.SAM, Job.RPR, Job.VIP, Job.BST]),
        ("遠程", [Job.BRD, Job.MCH, Job.DNC]),
        ("法師", [Job.BLM, Job.SMN, Job.RDM, Job.PCT, Job.BLU])
    ];

    private readonly List<Job>[] rows;
    private readonly Dictionary<Job, int> slots = new();
    internal static string Code(Job job) => job == Job.VIP ? "VPR" : job.ToString();
    internal static int Columns(float width, float minimum) =>
        Math.Clamp((int)(width / minimum), 1, Groups.Length);

    internal JobPriorityDraft(Job[][] source)
    {
        rows = Array.ConvertAll(source, row => new List<Job>(row));
        for (int i = 0; i < rows.Length; i++)
            foreach (var job in rows[i]) slots.Add(job, i);
    }

    internal int Slot(Job job) => slots.GetValueOrDefault(job, -1);
    internal IReadOnlyList<Job> Row(int i) => rows[i];

    internal bool Select(Job job, int slot)
    {
        var old = Slot(job);
        if (old == slot || slot < -1 || slot >= rows.Length ||
            (slot >= 0 && !JobPriority.Compatible(job.GetRole(), JobPriority.Slots[slot])))
            return false;
        if (old >= 0) rows[old].Remove(job);
        if (slot < 0) slots.Remove(job);
        else
        {
            rows[slot].Add(job);
            slots[job] = slot;
        }
        return true;
    }

    internal bool Move(Job job, int index)
    {
        int slot = Slot(job);
        if (slot < 0 || index < 0 || index >= rows[slot].Count || rows[slot][index] == job)
            return false;
        rows[slot].Remove(job);
        rows[slot].Insert(index, job);
        return true;
    }

    internal string[] Save() => Array.ConvertAll(rows, row => string.Join(" ", row.ConvertAll(Code)));
}
