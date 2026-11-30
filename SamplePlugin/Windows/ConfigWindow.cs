using Dalamud.Interface.Windowing;
using ImGuiNET;
using System;
using System.Numerics;

namespace SamplePlugin.Windows;

public class ConfigWindow : Window, IDisposable
{
    private readonly Configuration _config;
    private readonly Plugin _plugin;

    private string _spreadsheetId = string.Empty;
    private string _serviceAccountPath = string.Empty;

    public ConfigWindow(Plugin plugin, Configuration config) : base("VibePrivateAnnouncer Config###VPAConfig")
    {
        _plugin = plugin;
        _config = config;

        SizeConstraints = new WindowSizeConstraints
        {
            MinimumSize = new Vector2(500, 200),
            MaximumSize = new Vector2(800, 400)
        };

        // load current values into locals
        _spreadsheetId = _config.SpreadsheetId ?? string.Empty;
        _serviceAccountPath = _config.ServiceAccountJsonPath ?? string.Empty;
    }

    public override void Draw()
    {
        ImGui.Text("Spreadsheet ID");
        if (ImGui.InputText("##spreadsheetId", ref _spreadsheetId, 128))
        {
            _config.SpreadsheetId = _spreadsheetId;
        }

        ImGui.Spacing();
        ImGui.Text("Service Account JSON Path");
        if (ImGui.InputText("##saPath", ref _serviceAccountPath, 512))
        {
            _config.ServiceAccountJsonPath = _serviceAccountPath;
        }

        ImGui.TextDisabled("Paste the full path to your service account .json file");

        ImGui.Spacing();
        if (ImGui.Button("Save"))
        {
            _config.Save();
        }
    }

    public void Dispose() { }
}
