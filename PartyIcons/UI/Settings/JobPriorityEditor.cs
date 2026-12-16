using System;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Utility.Raii;
using PartyIcons.Entities;
using PartyIcons.Runtime;

namespace PartyIcons.UI.Settings;

internal sealed class JobPriorityEditor
{
    private JobPriorityDraft? _draft;
    private string _feedback = "";
    private static readonly string[] Codes = Array.ConvertAll(Enum.GetValues<Job>(), JobPriorityDraft.Code);

    public void Draw()
    {
        var settings = Plugin.Settings;
        if (ImGui.Checkbox("Job Priority (職業優先順序)", ref settings.UseJobPriority))
        {
            settings.Save();
            Plugin.RoleTracker.CalculateUnassignedPartyRoles();
        }
        if (!settings.UseJobPriority) return;
        using var indent = ImRaii.PushIndent();
        if (_draft == null)
        {
            if (!JobPriority.Parse(settings.JobPriorityRows, out var saved, out _feedback))
            {
                ImGui.TextUnformatted(_feedback);
                if (ImGui.Button("還原預設")) Reset();
                return;
            }
            _draft = new(saved);
        }

        ImGui.TextWrapped("報位 > 固定分配 > 職業優先 > 隊伍順序");
        ImGui.TextWrapped("每個職業選一個位置。選自動會補空位。同一位置有多個職業時, 可在選單內調整順位。");
        var groups = JobPriorityDraft.Groups;
        var min = ImGui.CalcTextSize("WWW").X + ImGui.CalcTextSize("自動").X
            + ImGui.GetFrameHeight() + ImGui.GetStyle().ItemSpacing.X
            + 2 * (ImGui.GetStyle().CellPadding.X + ImGui.GetStyle().FramePadding.X) + 8;
        int columns = JobPriorityDraft.Columns(ImGui.GetContentRegionAvail().X, min);
        if (ImGui.BeginTable("##jobGroups", columns, ImGuiTableFlags.SizingStretchSame | ImGuiTableFlags.BordersInnerV))
        {
            try
            {
                for (int i = 0; i < groups.Length; i++)
                {
                    ImGui.TableNextColumn();
                    ImGui.TextUnformatted(groups[i].Label);
                    ImGui.Separator();
                    foreach (var job in groups[i].Jobs)
                        DrawJob(_draft, job);
                    ImGui.Spacing();
                }
            }
            finally { ImGui.EndTable(); }
        }

        if (ImGui.Button("套用並重新分配"))
        {
            var rows = _draft.Save();
            if (JobPriority.Parse(rows, out _, out _feedback))
            {
                settings.JobPriorityRows = rows;
                settings.Save();
                Plugin.RoleTracker.CalculateUnassignedPartyRoles();
                _feedback = "已套用";
            }
        }
        ImGui.SameLine();
        if (ImGui.Button("還原預設")) Reset();
        if (_feedback.Length > 0) ImGui.TextUnformatted(_feedback);
    }

    private void Reset()
    {
        if (JobPriority.Parse(JobPriority.Defaults(), out var rows, out _feedback))
        {
            _draft = new(rows);
            _feedback = "請按套用儲存";
        }
    }

    private static string Label(int slot) => slot < 0 ? "自動"
        : Plugin.PlayerStylesheet.GetRoleName(JobPriority.Slots[slot]);

    private void DrawJob(JobPriorityDraft draft, Job job)
    {
        using var id = ImRaii.PushId((int)job);
        var slot = draft.Slot(job);
        float start = ImGui.GetCursorPosX();
        ImGui.AlignTextToFramePadding();
        ImGui.TextUnformatted(Codes[(int)job]);
        ImGui.SameLine();
        ImGui.SetCursorPosX(start + ImGui.CalcTextSize("WWW").X + ImGui.GetStyle().ItemSpacing.X);
        ImGui.SetNextItemWidth(-1);
        using var combo = ImRaii.Combo("##position", Label(slot));
        if (!combo) return;
        for (int i = -1; i < JobPriority.Slots.Length; i++)
        {
            if (i >= 0 && !JobPriority.Compatible(job.GetRole(), JobPriority.Slots[i])) continue;
            if (ImGui.Selectable(Label(i), i == slot))
            {
                if (draft.Select(job, i)) _feedback = "請按套用儲存";
                return;
            }
        }
        if (slot < 0 || draft.Row(slot).Count < 2) return;
        ImGui.Separator();
        ImGui.TextDisabled($"{Codes[(int)job]} 移至");
        var row = draft.Row(slot);
        for (int rank = 0; rank < row.Count; rank++)
        {
            if (ImGui.Selectable($"第 {rank + 1} 順位 ({JobPriorityDraft.Code(row[rank])})", row[rank] == job))
            {
                if (draft.Move(job, rank)) _feedback = "請按套用儲存";
                return;
            }
        }
    }
}
