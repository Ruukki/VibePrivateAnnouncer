using Dalamud.Interface.Windowing;
using Dalamud.Bindings.ImGui;
using System;
using System.Numerics;
using System.Windows.Forms;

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
        ImGui.SetNextItemWidth(ImGui.GetContentRegionAvail().X - 80);
        if (ImGui.InputText("##saPath", ref _serviceAccountPath, 512))
        {
            _config.ServiceAccountJsonPath = _serviceAccountPath;
        }

        ImGui.SameLine();
        if (ImGui.Button("Browse"))
        {
            BrowseForJson();
        }

        ImGui.Spacing();
        if (ImGui.Button("Save"))
        {
            _config.Save();
        }
    }

    private void BrowseForJson()
    {
        using var dialog = new OpenFileDialog
        {
            Title = "Select Service Account JSON",
            Filter = "JSON files (*.json)|*.json|All files (*.*)|*.*",
            CheckFileExists = true,
            Multiselect = false
        };

        if (dialog.ShowDialog() == DialogResult.OK)
        {
            _serviceAccountPath = dialog.FileName;
            _config.ServiceAccountJsonPath = _serviceAccountPath;
            _config.Save();
        }
    }

    public void Dispose() { }
}
