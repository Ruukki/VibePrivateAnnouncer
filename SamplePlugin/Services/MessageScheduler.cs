using Dalamud.Plugin.Services;
using FFXIVClientStructs.FFXIV.Client.System.Framework;
using FFXIVClientStructs.FFXIV.Client.System.String;
using FFXIVClientStructs.FFXIV.Client.UI;
using SamplePlugin.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using FFXIVClientStructs.FFXIV.Common;

namespace SamplePlugin.Services;

public sealed class MessageScheduler : IDisposable
{
    private readonly IClientState _clientState;
    private readonly IPluginLog _log;
    private readonly Configuration _config;
    private readonly IChatGui _chatGui;
    private readonly List<ScheduledMessage> _messages = new();
    public bool IsShiftActive { get; private set; } = false;

    public IReadOnlyList<ScheduledMessage> Messages => _messages;

    public MessageScheduler(IClientState clientState, IPluginLog log, Configuration config, IChatGui chatGui)
    {
        _clientState = clientState;
        _log = log;
        _config = config;
        _chatGui = chatGui;
        IsShiftActive = _config.IsShiftActive;
    }

    public void SetMessages(List<ScheduledMessage> messages)
    {
        _messages.Clear();
        _messages.AddRange(messages);

        // Restore sent state from config
        var sent = new HashSet<string>(_config.SentThisShiftIds ?? new());
        foreach (var m in _messages)
            m.SentThisShift = sent.Contains(m.Id);

        _log.Information($"Scheduler loaded {_messages.Count} messages ({_messages.Count(m => m.SentThisShift)} already sent this shift).");
    }

    public void BeginNewShift()
    {
        IsShiftActive = true;
        _config.IsShiftActive = true;

        // clear sent flags for the new shift
        foreach (var msg in Messages)
            msg.SentThisShift = false;

        _config.SentThisShiftIds.Clear();
        _config.Save();

        Plugin.Log.Information("Shift started.");
    }

    public void EndShift()
    {
        IsShiftActive = false;
        _config.IsShiftActive = false;
        _config.Save();
        Plugin.Log.Information("Shift ended. Message sending disabled.");
    }

    public void SendTestMessages()
    {
        var serverTime = GetServerTime();
        _chatGui.Print($"[Test] Server time: {serverTime:HH:mm:ss} UTC");

        // First row only (all messages that share the earliest time, or just the first loaded message group)
        var firstTime = _messages.FirstOrDefault()?.Time;
        if (firstTime == null) return;

        var test = _messages.Where(m => m.Time == firstTime).ToList();
        foreach (var msg in test)
        {
            SendChat(msg.CommandText);
            _log.Information($"Test sent: {msg.CommandText}");
        }
    }

    public void Update()
    {
        if (!IsShiftActive)
            return;

        if (!_clientState.IsLoggedIn || _messages.Count == 0)
            return;

        var now = GetServerTime();
        var current = now.TimeOfDay;

        bool anySent = false;
        foreach (var msg in _messages.Where(m => !m.SentThisShift))
        {
            var delta = (current - msg.Time).Duration();
            // 60-second window so we don't miss it across frames
            if (delta <= TimeSpan.FromSeconds(60))
            {
                SendChat(msg.CommandText);
                msg.SentThisShift = true;
                anySent = true;
                _log.Information($"Sent: {msg.CommandText}");
            }
        }

        if (anySent)
        {
            _config.SentThisShiftIds = _messages.Where(m => m.SentThisShift).Select(m => m.Id).ToList();
            _config.Save();
        }
    }

    private static DateTime GetServerTime()
    {
        unsafe
        {
            var fw = Framework.Instance();
            if (fw == null)
                return DateTime.UtcNow;

            int unixSeconds = fw->UtcTime.Timestamp;
            return DateTimeOffset.FromUnixTimeSeconds(unixSeconds).UtcDateTime;
        }
    }

    private static void SendChat(string message)
    {
        if (string.IsNullOrWhiteSpace(message))
            return;

        unsafe
        {
            var ui = UIModule.Instance();
            if (ui == null)
                return;

            var utf8 = new Utf8String();
            utf8.SetString(message);

            ui->ProcessChatBoxEntry(&utf8, 0, false);

            utf8.Dtor(); // free the native string
        }
    }

    public void Dispose() => _messages.Clear();
}
