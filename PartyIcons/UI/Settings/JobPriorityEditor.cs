using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Utility.Raii;
using PartyIcons.Runtime;

namespace PartyIcons.UI.Settings;

internal sealed class JobPriorityEditor
{
    private string[]? _draft;
    private string _feedback = "";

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
        _draft ??= settings.JobPriorityRows is { Length: 8 } saved
            ? System.Array.ConvertAll(saved, row => row ?? "") : JobPriority.Defaults();
        ImGui.TextWrapped("報位 > 固定分配 > 職業優先 > 隊伍順序");
        ImGui.TextWrapped("輸入職業縮寫, 用空格分開, 左側優先。每個職業只能填一次, 可留空。");
        for (int i = 0; i < _draft.Length; i++)
        {
            ImGui.TextUnformatted(Plugin.PlayerStylesheet.GetRoleName(JobPriority.Slots[i]));
            ImGui.SameLine();
            ImGui.SetNextItemWidth(-1);
            if (ImGui.InputText($"##priority{i}", ref _draft[i], 96)) _feedback = "";
        }
        if (ImGui.Button("套用並重新分配"))
        {
            if (JobPriority.Parse(_draft, out _, out _feedback))
            {
                settings.JobPriorityRows = (string[])_draft.Clone();
                settings.Save();
                Plugin.RoleTracker.CalculateUnassignedPartyRoles();
                _feedback = "已套用";
            }
        }
        ImGui.SameLine();
        if (ImGui.Button("還原預設"))
        {
            _draft = JobPriority.Defaults();
            _feedback = "請按套用儲存";
        }
        if (_feedback.Length > 0) ImGui.TextUnformatted(_feedback);
    }
}
