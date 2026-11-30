using Dalamud.Configuration;
using System.Collections.Generic;

namespace SamplePlugin;

public class Configuration : IPluginConfiguration
{
    public int Version { get; set; } = 3;

    public string SpreadsheetId { get; set; } = string.Empty;
    public string ServiceAccountJsonPath { get; set; } = string.Empty; // full path to the .json key file

    public List<string> SentThisShiftIds { get; set; } = new();
    public bool IsShiftActive { get; set; } = false;

    public void Save()
    {
        Plugin.PluginInterface.SavePluginConfig(this);
    }
}
