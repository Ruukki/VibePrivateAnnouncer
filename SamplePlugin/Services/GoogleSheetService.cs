using Google.Apis.Auth.OAuth2;
using Google.Apis.Services;
using Google.Apis.Sheets.v4;
using SamplePlugin.Models;
using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;

namespace SamplePlugin.Services;

public class GoogleSheetService : IDisposable
{
    private readonly Configuration _config;
    private SheetsService? _sheetsService;

    public GoogleSheetService(Configuration config)
    {
        _config = config;
    }

    public async Task<List<ScheduledMessage>> LoadMessagesAsync()
    {
        if (string.IsNullOrWhiteSpace(_config.SpreadsheetId) ||
            string.IsNullOrWhiteSpace(_config.ServiceAccountJsonPath) ||
            !File.Exists(_config.ServiceAccountJsonPath))
        {
            return new List<ScheduledMessage>();
        }

        EnsureService();

        // Read A2:H8 so we get intro (A2), time rows (A3:H7), and outro (A8)
        var range = "plugin!A2:H8";
        var request = _sheetsService!.Spreadsheets.Values.Get(_config.SpreadsheetId, range);
        var response = await request.ExecuteAsync();

        var messages = new List<ScheduledMessage>();
        if (response.Values == null || response.Values.Count == 0)
            return messages;

        // A2 = intro (row index 0)
        string? intro = response.Values.Count > 0 && response.Values[0].Count > 0
            ? response.Values[0][0]?.ToString()?.Trim()
            : null;

        // A8 = outro (row index 6, because A2 is index 0)
        string? outro = response.Values.Count > 6 && response.Values[6].Count > 0
            ? response.Values[6][0]?.ToString()?.Trim()
            : null;

        // Time rows are A3:H7 → indices 1 through 5
        for (int rowIndex = 1; rowIndex <= 5 && rowIndex < response.Values.Count; rowIndex++)
        {
            var row = response.Values[rowIndex];
            if (row.Count == 0 || string.IsNullOrWhiteSpace(row[0]?.ToString()))
                continue;

            var timeText = row[0].ToString()!.Trim();
            if (!TimeSpan.TryParse(timeText, out var time))
                continue;

            // Intro first
            if (!string.IsNullOrWhiteSpace(intro))
            {
                var introCmd = intro.StartsWith("/") ? intro : "/" + intro;
                messages.Add(new ScheduledMessage { Time = time, RawText = introCmd });
            }

            // Then the messages from this row (columns B-H)
            for (int col = 1; col < row.Count && col <= 7; col++)
            {
                var text = row[col]?.ToString()?.Trim();
                if (string.IsNullOrWhiteSpace(text))
                    continue;

                if (!text.StartsWith("/"))
                    text = "/" + text;

                messages.Add(new ScheduledMessage { Time = time, RawText = text });
            }

            // Outro last
            if (!string.IsNullOrWhiteSpace(outro))
            {
                var outroCmd = outro.StartsWith("/") ? outro : "/" + outro;
                messages.Add(new ScheduledMessage { Time = time, RawText = outroCmd });
            }
        }

        return messages;
    }

    private void EnsureService()
    {
        if (_sheetsService != null)
            return;

        GoogleCredential credential;
        using (var stream = new FileStream(_config.ServiceAccountJsonPath, FileMode.Open, FileAccess.Read))
        {
            credential = GoogleCredential.FromStream(stream)
                .CreateScoped(SheetsService.Scope.SpreadsheetsReadonly);
        }

        _sheetsService = new SheetsService(new BaseClientService.Initializer
        {
            HttpClientInitializer = credential,
            ApplicationName = "VibePrivateAnnouncer"
        });
    }

    public void Dispose()
    {
        _sheetsService?.Dispose();
        _sheetsService = null;
    }
}
