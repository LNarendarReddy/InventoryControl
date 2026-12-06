using DataAccess;
using DevExpress.XtraSplashScreen;
using Dropbox.Api;
using Dropbox.Api.Files;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Data;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace NSRetail.Utilities
{
    /// <summary>
    /// Matches the JSON returned by USP_R_DROPBOX_CONFIG.
    /// </summary>
    internal class DropboxOptions
    {
        public string AccessToken { get; set; }

        public string AppKey { get; set; }

        public string AppSecret { get; set; }

        /// <summary>When true, AccessToken, AppKey and AppSecret are encrypted and are decrypted after loading.</summary>
        public bool Encrypted { get; set; }

        public bool Overwrite { get; set; } = true;

        public int MaxRetryCount { get; set; } = 3;

        public int RetryDelaySeconds { get; set; } = 30;

        /// <summary>Not used (images are uploaded in a single request).</summary>
        public int ChunkSizeBytes { get; set; }

        [JsonIgnore]
        public TimeSpan RetryDelay => TimeSpan.FromSeconds(Math.Max(0, RetryDelaySeconds));
    }

    internal class DropBoxRepository
    {
        public async static Task<string> DownloadFile()
        {
            string localFilePath = Path.Combine(Application.UserAppDataPath, "NSRetail.exe")
                , serverFilePath = @"/NSRetail/NSRetail_Build_Drops/ProdWANBuilds/NSRetail.exe"
                , key = Utility.Decrypt("rtvOKSkGkto9Vigl6T78F4J2Ho8QXn7nHabO9HG6qOxqIpuvr+QO1FllQLXioqEik4ToI0FA33hV67QJlRndoQJhSymVXUJuesAQF6AMIWQ=")
                , appId = Utility.Decrypt("VKWCC6efz906q5aWM/e6Wg==")
                , appValue = Utility.Decrypt("taKC2YKSWI77QcU6abVbCA==");

            SplashScreenManager.Default.SetWaitFormDescription("Establishig connection");

            using (var dbx = new DropboxClient(key, appId, appValue))
            {
                SplashScreenManager.Default.SetWaitFormDescription("Connection established, Searching for installer");
                using (var response = await dbx.Files.DownloadAsync(serverFilePath))
                {
                    ulong fileSize = response.Response.Size;
                    const int bufferSize = 1024 * 1024;

                    var buffer = new byte[bufferSize];

                    using (var fileStream = File.Create(localFilePath))
                    {
                        using (var stream = await response.GetContentAsStreamAsync())
                        {
                            var length = stream.Read(buffer, 0, bufferSize);

                            while (length > 0)
                            {
                                fileStream.Write(buffer, 0, length);
                                var percentage = 100 * (ulong)fileStream.Length / fileSize;
                                SplashScreenManager.Default.SetWaitFormDescription($"Download progress : {percentage}%");

                                length = stream.Read(buffer, 0, bufferSize);
                            }
                        }
                    }
                }
            }

            return localFilePath;
        }

        #region Expense images

        private const string ExpenseImagesRootFolder = "/NSRetail/Backups/Expense_Images";

        private static DropboxOptions _dropboxOptions;
        private static readonly object _dropboxOptionsLock = new object();

        // One client for the whole session: it is thread-safe, reuses its HTTP connections and keeps the
        // short-lived access token it gets from the refresh token, renewing it only when it expires.
        // It is never disposed; it lives until the application closes.
        private static DropboxClient _dropboxClient;
        private static readonly object _dropboxClientLock = new object();

        /// <summary>
        /// Returns the Dropbox settings from USP_R_DROPBOX_CONFIG. They never change, so the procedure
        /// runs only on the first call and the result is kept for the rest of the session.
        /// </summary>
        public static DropboxOptions GetDropboxOptions()
        {
            if (_dropboxOptions != null) return _dropboxOptions;

            lock (_dropboxOptionsLock)
            {
                // A failed load is not cached, so the next call tries the database again
                if (_dropboxOptions == null)
                    _dropboxOptions = LoadDropboxOptions();
            }

            return _dropboxOptions;
        }

        /// <summary>
        /// Loads Dropbox settings from USP_R_DROPBOX_CONFIG, which returns one row with one column
        /// holding the settings as a JSON string.
        /// </summary>
        private static DropboxOptions LoadDropboxOptions()
        {
            DataTable dtConfig = new ReportRepository().GetReportData("USP_R_DROPBOX_CONFIG");

            string json = dtConfig?.Rows.Count > 0 ? Convert.ToString(dtConfig.Rows[0][0]) : null;
            if (string.IsNullOrWhiteSpace(json))
                throw new Exception("Dropbox configuration not found (USP_R_DROPBOX_CONFIG returned no data)");

            DropboxOptions options;
            try
            {
                options = JsonConvert.DeserializeObject<DropboxOptions>(json);
            }
            catch (JsonException ex)
            {
                throw new Exception($"Dropbox configuration is not valid JSON - {ex.Message}");
            }

            if (options == null)
                throw new Exception("Dropbox configuration is empty");

            if (options.Encrypted)
            {
                options.AccessToken = DecryptValue(options.AccessToken);
                options.AppKey = DecryptValue(options.AppKey);
                options.AppSecret = DecryptValue(options.AppSecret);
                options.Encrypted = false;
            }

            if (string.IsNullOrWhiteSpace(options.AccessToken))
                throw new Exception("Dropbox access token is not configured");

            return options;
        }

        private static string DecryptValue(string value)
        {
            return string.IsNullOrWhiteSpace(value) ? value : Utility.Decrypt(value.Trim());
        }

        /// <summary>
        /// Returns the shared Dropbox client, creating it on first use. Do not dispose the returned client.
        /// </summary>
        public static DropboxClient GetClient()
        {
            if (_dropboxClient != null) return _dropboxClient;

            lock (_dropboxClientLock)
            {
                if (_dropboxClient == null)
                    _dropboxClient = CreateClient(GetDropboxOptions());
            }

            return _dropboxClient;
        }

        private static DropboxClient CreateClient(DropboxOptions options)
        {
            if (!string.IsNullOrWhiteSpace(options.AppKey) && !string.IsNullOrWhiteSpace(options.AppSecret))
                return new DropboxClient(options.AccessToken, options.AppKey, options.AppSecret);

            return new DropboxClient(options.AccessToken);
        }

        /// <summary>
        /// Uploads an expense image to /NSRetail/Backups/Expense_Images/{year}/{month}/{branchID}_{guid}
        /// and returns the relative path "{year}/{month}/{branchID}_{guid}" to be saved in the database.
        /// Dropbox creates the year and month folders automatically if they do not exist yet.
        /// </summary>
        public static async Task<string> UploadExpenseImageAsync(byte[] image, object branchID, DateTime expenseDate)
        {
            if (image == null || image.Length == 0)
                throw new ArgumentException("Image is empty", nameof(image));

            string relativePath = $"{expenseDate:yyyy}/{expenseDate:MM}/{branchID}_{Guid.NewGuid()}";
            string dropboxPath = $"{ExpenseImagesRootFolder}/{relativePath}";

            ReportText("Loading Dropbox configuration");
            DropboxOptions options = GetDropboxOptions();

            for (int attempt = 0; ; attempt++)
            {
                try
                {
                    ReportText(attempt == 0
                        ? "Uploading expense image, please wait..."
                        : $"Retrying expense image upload (attempt {attempt + 1} of {options.MaxRetryCount + 1})");

                    DropboxClient client = GetClient();
                    using (MemoryStream stream = new MemoryStream(image))
                    {
                        await client.Files.UploadAsync(dropboxPath, WriteMode.Add.Instance, body: stream).ConfigureAwait(false);
                    }

                    ReportText("Expense image uploaded");
                    return relativePath;
                }
                catch (Exception ex) when (attempt < options.MaxRetryCount)
                {
                    ReportText($"Upload failed ({ex.Message}), retrying in {options.RetryDelay.TotalSeconds:0} seconds");
                    await Task.Delay(options.RetryDelay).ConfigureAwait(false);
                }
            }
        }

        public static async Task<byte[]> DownloadExpenseImageAsync(string relativePath)
        {
            if (string.IsNullOrWhiteSpace(relativePath)) return null;

            string dropboxPath = $"{ExpenseImagesRootFolder}/{relativePath.Replace("\\", "/").Trim('/')}";
            DropboxClient client = GetClient();

            using (var response = await client.Files.DownloadAsync(dropboxPath).ConfigureAwait(false))
            {
                return await response.GetContentAsByteArrayAsync().ConfigureAwait(false);
            }
        }

        /// <summary>
        /// Shows progress text on the wait form (frmProgress) when it is open.
        /// </summary>
        private static void ReportText(string text)
        {
            if (SplashScreenManager.Default?.IsSplashFormVisible == true)
                SplashScreenManager.Default.SetWaitFormDescription(text);
        }

        #endregion
    }
}
