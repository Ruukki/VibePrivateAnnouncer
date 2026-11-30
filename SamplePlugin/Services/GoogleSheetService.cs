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

        var range = "plugin!A2:H6";
        var request = _sheetsService!.Spreadsheets.Values.Get(_config.SpreadsheetId, range);
        var response = await request.ExecuteAsync();

        var messages = new List<ScheduledMessage>();
        if (response.Values == null)
            return messages;

        foreach (var row in response.Values)
        {
            if (row.Count == 0 || string.IsNullOrWhiteSpace(row[0]?.ToString()))
                continue;

            var timeText = row[0].ToString()!.Trim();
            if (!TimeSpan.TryParse(timeText, out var time))
                continue;

            for (int col = 1; col < row.Count && col <= 7; col++)
            {
                var text = row[col]?.ToString()?.Trim();
                if (string.IsNullOrWhiteSpace(text))
                    continue;

                if (!text.StartsWith("/"))
                    text = "/" + text;

                messages.Add(new ScheduledMessage
                {
                    Time = time,
                    RawText = text
                    // Id is computed / readonly — do not set it
                });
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
