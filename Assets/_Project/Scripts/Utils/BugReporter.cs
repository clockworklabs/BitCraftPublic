using System;
using System.IO;
using System.Threading.Tasks;
using UnityEngine;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using BitCraft;
using Newtonsoft.Json;
using System.Linq;

public static class BugReporter
{
    class BugReportData
    {
        public string BuildVersion { get; set; }
        public string Username { get; set; }
        public string UserIdentity { get; set; }
        public string UserCoordinatesLarge { get; set; }
        public string UserCoordinatesSmall { get; set; }
        public string UserCoordinatesFloat { get; set; }
        public string ServerCoordinatesFloat { get; set; }
        public string Message { get; set; }
        public string LogGzFileBase64 { get; set; }
        public string LogPrevGzFileBase64 { get; set; }
        public string ScreenshotBase64 { get; set; }
        public string CrashDumpGzBase64 { get; set; }
    }

    class BugReportResponse
    {
        public string BugId { get; set; }
        public string Error { get; set; }
    }

    public delegate void BugReportHandler(bool success, string bugReportId, string error);

    //Callback will run on main thread
    public static void ReportBug(string message, bool includeLog, bool includeScreenshot, BugReportHandler callback)
    {
        try
        {
            var localPlayer = Player.Local;
            //Get all unity-specific data on main thread and switch to async
            var data = new BugReportData
            {
                BuildVersion = NonEmptyString(BuildVersion.StaticDisplayString),
                Username = NonEmptyString(localPlayer != null ? localPlayer.State?.Username : null),
                UserIdentity = NonEmptyString(SpacetimeService.Identity.ToString())
            };
            FloatHexTile? coord = localPlayer != null ? Player.Local.LocalFloatCoordinates : null;
            data.UserCoordinatesLarge = NonEmptyString(coord?.ParentLargeTile.ToString());
            data.UserCoordinatesSmall = NonEmptyString(coord?.ParentSmallTile.ToString());
            data.UserCoordinatesFloat = NonEmptyString(coord?.ToString());
            data.ServerCoordinatesFloat = NonEmptyString(localPlayer != null ? localPlayer.FloatCoordinates.ToString() : null);
            data.Message = message;

            string logFile = null;
            if (includeLog && !string.IsNullOrEmpty(Application.consoleLogPath))
            {
                logFile = Application.consoleLogPath;
            }

            byte[] screenshot = null;
            if (includeScreenshot)
            {
                var sc = ScreenCapture.CaptureScreenshotAsTexture();
                screenshot = sc.EncodeToPNG();
            }

            _ = SendBugReportAsync(data, logFile, screenshot, callback).ConfigureAwait(false);
        }
        catch (Exception e)
        {
            Log.Error("Failed to submit bug report: " + e);
            callback?.Invoke(false, "", "Failed to submit bug report");
        }
    }

    private static string NonEmptyString(string s, string nullString = "n/a")
    {
        return string.IsNullOrEmpty(s) ? nullString : s;
    }

    private static async Task SendBugReportAsync(BugReportData data, string logPath, byte[] screenshot, BugReportHandler callback)
    {
        try
        {
            await Task.Delay(1); //Switch off main thread

            bool hasErrors = false;
            if (screenshot != null)
            {
                try
                {
                    var sc = ScreenCapture.CaptureScreenshotAsTexture();
                    var bytes = sc.EncodeToJPG();
                    var str = Convert.ToBase64String(bytes);
                    data.ScreenshotBase64 = str;
                }
                catch (Exception e)
                {
                    Log.Error("Failed to capture screenshot: " + e);
                    hasErrors = true;
                }
            }

            if (logPath != null)
            {
                #region Prev log and crash dump
                string prevLogPath = null;
                if (logPath.EndsWith(".log"))
                {
                    prevLogPath = logPath.Substring(0, logPath.Length - 4) + "-prev.log";
                }
                if (prevLogPath != null && File.Exists(prevLogPath))
                {
                    try
                    {
                        //Read and compress log-prev (and possibly crash dump)
                        var logMs = await ReadFileAsync(prevLogPath);
                        data.CrashDumpGzBase64 = await TryGetCrashReportFromLog(logMs);
                        data.LogPrevGzFileBase64 = await CompressAndEncodeFile(logMs);
                    }
                    catch (Exception e)
                    {
                        Log.Error("Failed to get prev logs: " + e);
                        hasErrors = true;
                    }
                }
                #endregion

                #region Cur log
                try
                {
                    //Read and compress log
                    var logMs = await ReadFileAsync(logPath);
                    data.LogGzFileBase64 = await CompressAndEncodeFile(logMs);
                }
                catch (Exception e)
                {
                    Log.Error("Failed to get logs: " + e);
                    hasErrors = true;
                }
                #endregion
            }

            string json = JsonConvert.SerializeObject(data);

            #region Size check
            //Currently AWS payload limit is 10mb (we'll fix this later), and if we ecxeed it AWS will reject bug report before it reaches lambda
            const int MAX_REPORT_SIZE = 10 * 1024 * 1024;

            if (json.Length > MAX_REPORT_SIZE && data.CrashDumpGzBase64 != null)
            {
                //If a report is too big we can discard crash dump in hopes that it will reduce message size enough to get it through AWS
                //(crash dumps are 1mb+ compressed and rarely have any useful info anyway)
                data.CrashDumpGzBase64 = null;
                json = JsonConvert.SerializeObject(data);
            }

            if (json.Length > MAX_REPORT_SIZE && data.ScreenshotBase64 != null)
            {
                //If report is STILL too big we can try discarding screenshot too
                data.ScreenshotBase64 = null;
                json = JsonConvert.SerializeObject(data);
            }
            #endregion

            HttpClient client = new();
            client.Timeout = TimeSpan.FromSeconds(30);
            HttpContent content = new StringContent(json);
            content.Headers.ContentType = new MediaTypeHeaderValue("application/json");
            var response = await client.PostAsync(BitCraft.Config.BugReportUrl, content);
            string respStr;
            switch (response.StatusCode)
            {
                case HttpStatusCode.OK: //200
                    respStr = await response.Content.ReadAsStringAsync();
                    var r200 = JsonConvert.DeserializeObject<BugReportResponse>(respStr);
                    Dispatch.MainAsync(() => callback(true, r200.BugId, hasErrors ? "Error uploading files" : ""));
                    break;

                case HttpStatusCode.PartialContent: //206
                    respStr = await response.Content.ReadAsStringAsync();
                    var r206 = JsonConvert.DeserializeObject<BugReportResponse>(respStr);
                    Dispatch.MainAsync(() => callback(true, r206.BugId, hasErrors ? "Error uploading files" : r206.Error));
                    break;

                case HttpStatusCode.BadRequest: //400
                    respStr = await response.Content.ReadAsStringAsync();
                    var r400 = JsonConvert.DeserializeObject<BugReportResponse>(respStr);
                    Dispatch.MainAsync(() => callback(false, "", r400.Error));
                    break;

                case HttpStatusCode.InternalServerError: //500
                    respStr = await response.Content.ReadAsStringAsync();
                    BugReportResponse r500 = null;
                    try
                    {
                        r500 = JsonConvert.DeserializeObject<BugReportResponse>(respStr);
                    }
                    catch { }
                    Dispatch.MainAsync(() => callback(false, "", r500?.Error ?? "Unexpected server error"));
                    break;

                default: //???
                    try
                    {
                        respStr = await response.Content.ReadAsStringAsync();
                    }
                    catch { }
                    Log.Error("Failed to submit bug report - got HTTP code " + (int)response.StatusCode);
                    Dispatch.MainAsync(() => callback(false, "", "Unexpected error"));
                    break;
            }
        }
        catch (Exception e)
        {
            Log.Error("Failed to submit bug report: " + e);
            Dispatch.MainAsync(() => callback(false, "", "Failed to submit bug report"));
        }
    }

    private static async Task<MemoryStream> ReadFileAsync(string path)
    {
        //This method is similar to File.ReadAllBytesAsync, with two notable differences being
        // - This method opens files in non-exclusive mode. This allows us to read log files while unity (or any other process) has a write lock on them
        // - This method returns MemoryStream instead of byte[] (minor, but convenient in some cases)
        var fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
        var msIn = new MemoryStream((int)fs.Length);
        await fs.CopyToAsync(msIn);
        fs.Close();
        msIn.Seek(0, SeekOrigin.Begin);
        return msIn;
    }

    private static async Task<string> CompressAndEncodeFile(MemoryStream ms)
    {
        var data = ms.GetBuffer();
        using var msOut = new MemoryStream(data.Length);
        using var outStream = new ICSharpCode.SharpZipLib.GZip.GZipOutputStream(msOut);
        outStream.SetLevel(9); //Max compression
        await outStream.WriteAsync(data);
        await outStream.FinishAsync(default);
        return Convert.ToBase64String(msOut.GetBuffer(), 0, (int)msOut.Length);
    }

    private static async Task<string> TryGetCrashReportFromLog(MemoryStream logStream)
    {
        try
        {
            logStream.Seek(0, SeekOrigin.Begin);
            StreamReader sr = new StreamReader(logStream);
            string l;
            string dumpFolder = null;
            while (sr.Peek() > -1)
            {
                l = sr.ReadLine();
                if (l.StartsWith("A crash has been intercepted by the crash handler. For call stack and other details, see the latest crash report generated in"))
                {
                    l = sr.ReadLine();
                    if (l.StartsWith(" * "))
                    {
                        dumpFolder = l.Substring(3).Trim();
                        break;
                    }
                }
            }

            if (dumpFolder == null || !Directory.Exists(dumpFolder))
            {
                return null;
            }

            var dmpDir = Directory.EnumerateDirectories(dumpFolder)
                .OrderByDescending(d => new DirectoryInfo(d).CreationTime)
                .FirstOrDefault();
            if (dmpDir == null)
            {
                return null;
            }

            string dmpFile = Path.Combine(dmpDir, "crash.dmp");
            if (!File.Exists(dmpFile))
            {
                return null;
            }

            var dmpMs = await ReadFileAsync(dmpFile);
            return await CompressAndEncodeFile(dmpMs);
        }
        catch (Exception e)
        {
            Log.Error("Error getting crash dump file: " + e);
            return null;
        }
    }
}