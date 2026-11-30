using System;
using System.Numerics;
using System.Threading.Tasks;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Utility.Raii;
using Dalamud.Interface.Windowing;

namespace SamplePlugin.Windows;

public class MainWindow : Window, IDisposable
{
    private readonly Plugin _plugin;
    private string _status = "Ready";
    private bool _loading;

    public MainWindow(Plugin plugin)
        : base("Vibe Private Announcer##VPA", ImGuiWindowFlags.NoScrollbar | ImGuiWindowFlags.NoScrollWithMouse)
    {
        SizeConstraints = new WindowSizeConstraints
        {
            MinimumSize = new Vector2(520, 420),
            MaximumSize = new Vector2(float.MaxValue, float.MaxValue)
        };
        _plugin = plugin;
    }

    public void Dispose() { }

    public override void Draw()
    {
        if (ImGui.Button("Load from Sheet") && !_loading)
            _ = LoadAsync();

        ImGui.SameLine();
        if (ImGui.Button("Begin new shift"))
            _plugin.Scheduler.BeginNewShift();

        ImGui.SameLine();
        if (ImGui.Button("End shift"))
            _plugin.Scheduler.EndShift();

        ImGui.SameLine();
        if (ImGui.Button("Send test messages"))
            _plugin.Scheduler.SendTestMessages();

        ImGui.SameLine();
        if (ImGui.Button("Settings"))
            _plugin.ToggleConfigUi();

        var shiftStatus = _plugin.Scheduler.IsShiftActive ? "ACTIVE" : "INACTIVE";
        ImGui.Text($"Shift: {shiftStatus} | {_status}");
        ImGui.Separator();

        // Scrollable area for the messages
        var available = ImGui.GetContentRegionAvail();
        if (ImGui.BeginChild("MessagesScroll", available, true, ImGuiWindowFlags.HorizontalScrollbar))
        {
            var messages = _plugin.Scheduler.Messages;
            if (messages.Count == 0)
            {
                ImGui.Text("No messages loaded.");
            }
            else if (ImGui.BeginTable("msgTable", 3, ImGuiTableFlags.Borders | ImGuiTableFlags.RowBg | ImGuiTableFlags.ScrollY | ImGuiTableFlags.ScrollX))
            {
                ImGui.TableSetupColumn("Time", ImGuiTableColumnFlags.WidthFixed, 80);
                ImGui.TableSetupColumn("Command", ImGuiTableColumnFlags.WidthStretch);
                ImGui.TableSetupColumn("Status", ImGuiTableColumnFlags.WidthFixed, 80);
                ImGui.TableHeadersRow();

                foreach (var msg in messages)
                {
                    ImGui.TableNextRow();
                    ImGui.TableNextColumn();
                    ImGui.Text(msg.Time.ToString(@"hh\:mm"));
                    ImGui.TableNextColumn();
                    ImGui.Text(msg.CommandText);
                    ImGui.TableNextColumn();
                    ImGui.Text(msg.SentThisShift ? "Sent" : "Pending");
                }
                ImGui.EndTable();
            }
        }
        ImGui.EndChild();
    }

    private async Task LoadAsync()
    {
        _loading = true;
        _status = "Loading...";

        try
        {
            var messages = await _plugin.SheetService.LoadMessagesAsync();

            _plugin.Scheduler.SetMessages(messages);
            _status = $"Loaded {messages.Count} messages.";
        }
        catch (Exception ex)
        {
            _status = $"Error: {ex.Message}";
            Plugin.Log.Error(ex, "Failed to load sheet");
        }
        finally
        {
            _loading = false;
        }
    }
}
