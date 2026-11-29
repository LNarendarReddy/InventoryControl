using Dropbox.Api;
using Dropbox.Api.Files;
using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;

namespace BackupUploadAPI
{
    internal class DropboxFastRepository
    {
        // Dropbox concurrent session constraints:
        // Every non-final chunk must be a multiple of 4 MB.
        private const int ChunkSizeMB = 16;
        private const int MaxConcurrentChunks = 4;

        private const int DropboxBlockSize = 4 * 1024 * 1024;
        private const long SingleUploadLimit = 150L * 1024 * 1024;

        private static readonly object ConsoleLock = new object();

        public static async Task Upload(string localPath, string remotePath)
        {
            string key = Utility.Decrypt("rtvOKSkGkto9Vigl6T78F4J2Ho8QXn7nHabO9HG6qOxqIpuvr+QO1FllQLXioqEik4ToI0FA33hV67QJlRndoQJhSymVXUJuesAQF6AMIWQ=");
            string appId = Utility.Decrypt("VKWCC6efz906q5aWM/e6Wg==");
            string appValue = Utility.Decrypt("taKC2YKSWI77QcU6abVbCA==");

            using (var client = new DropboxClient(key, appId, appValue))
            {
                string folder = (remotePath ?? "").Trim('/');
                string fileName = Path.GetFileName(localPath);

                string destination = string.IsNullOrEmpty(folder)
                    ? "/" + fileName
                    : "/" + folder + "/" + fileName;

                await UploadFile(client, localPath, destination);
            }
        }

        private static async Task UploadFile(DropboxClient client, string localPath, string remotePath)
        {
            var fileInfo = new FileInfo(localPath);

            if (!fileInfo.Exists)
                throw new FileNotFoundException("File not found.", localPath);

            if (fileInfo.Length == 0)
                throw new InvalidOperationException("Empty files are not supported by this uploader.");

            Console.WriteLine($"Starting upload: {fileInfo.Name}");

            Console.WriteLine($"File size: {FormatSize(fileInfo.Length)}");

            if (fileInfo.Length <= SingleUploadLimit)
            {
                using (var stream = File.OpenRead(localPath))
                {
                    await client.Files.UploadAsync(remotePath, body: stream);
                }

                Console.WriteLine("Upload completed: 100%");
                return;
            }

            await ConcurrentChunkUpload(client, localPath, remotePath, fileInfo.Length);
        }

        private static async Task ConcurrentChunkUpload(DropboxClient client, string localPath, string remotePath, long fileLength)
        {
            int chunkSize = ChunkSizeMB * 1024 * 1024;

            if (chunkSize % DropboxBlockSize != 0)
                throw new InvalidOperationException("Chunk size must be a multiple of 4 MB.");

            // Start a concurrent Dropbox upload session.
            // No file content is sent during session start.
            UploadSessionStartResult session;

            using (var emptyStream = new MemoryStream())
            {
                session = await client.Files.UploadSessionStartAsync(
                    close: false,
                    sessionType: UploadSessionType.Concurrent.Instance,
                    body: emptyStream);
            }

            string sessionId = session.SessionId;

            Console.WriteLine("Concurrent session started: " + sessionId);

            long uploadedBytes = 0;

            // Reserve the last chunk for a separate final append.
            // This ensures close=true is sent only after all
            // other concurrent append operations have completed.
            long lastOffset =
                ((fileLength - 1) / chunkSize) * chunkSize;

            long nextOffset = 0;

            // Upload all chunks except the last one concurrently.
            while (nextOffset < lastOffset)
            {
                var tasks = new List<Task<int>>();

                for (int i = 0; i < MaxConcurrentChunks && nextOffset < lastOffset; i++)
                {
                    long offset = nextOffset;

                    tasks.Add(UploadChunk(client, localPath, sessionId, offset, chunkSize, false));

                    nextOffset += chunkSize;
                }

                // Wait for this group of chunks.
                int[] completedChunks = await Task.WhenAll(tasks);

                foreach (int bytes in completedChunks)
                    uploadedBytes += bytes;

                ReportProgress(uploadedBytes, fileLength);
            }

            // Upload the final chunk.
            // It may be smaller than 4 MB.
            int lastChunkSize = (int)(fileLength - lastOffset);

            Console.WriteLine("Uploading final chunk...");

            int finalBytes = await UploadChunk(client, localPath, sessionId, lastOffset, lastChunkSize, true);

            uploadedBytes += finalBytes;

            ReportProgress(uploadedBytes, fileLength);

            // Finish only after every append has completed.
            // No file content is sent during finish.
            var cursor = new UploadSessionCursor(sessionId, (ulong)fileLength);

            FileMetadata metadata;

            using (var emptyStream = new MemoryStream())
            {
                metadata = await client.Files.UploadSessionFinishAsync(
                    cursor,
                    new CommitInfo(remotePath),
                    body: emptyStream);
            }

            Console.WriteLine("Upload completed: " + metadata.PathDisplay);

            Console.WriteLine();
            Console.WriteLine("UPLOAD COMPLETED");
            Console.WriteLine(metadata.PathDisplay);
        }

        private static async Task<int> UploadChunk(DropboxClient client, string localPath, string sessionId
            , long offset, int length, bool close)
        {
            // Each concurrent task gets its own file stream.
            // This avoids sharing a FileStream position between tasks.
            byte[] buffer = new byte[length];

            using (var fileStream = new FileStream(localPath, FileMode.Open, FileAccess.Read, FileShare.Read, 1024 * 1024, true))
            {
                fileStream.Seek(offset, SeekOrigin.Begin);

                int bytesRead = 0;

                while (bytesRead < length)
                {
                    int read = await fileStream.ReadAsync(buffer, bytesRead, length - bytesRead);

                    if (read == 0)
                        throw new EndOfStreamException(
                            "Unexpected end of file.");

                    bytesRead += read;
                }
            }

            using (var chunkStream = new MemoryStream(buffer, false))
            {
                var cursor = new UploadSessionCursor(sessionId, (ulong)offset);

                await client.Files.UploadSessionAppendV2Async(cursor, close, body: chunkStream);
            }

            lock (ConsoleLock)
            {
                Console.WriteLine($"Chunk uploaded: Offset={FormatSize(offset)}, " + $"Size={FormatSize(length)}, Close={close}");
            }

            return length;
        }

        private static void ReportProgress(long uploaded, long total)
        {
            double percentage = uploaded * 100.0 / total;

            lock (ConsoleLock)
            {
                Console.WriteLine($"Overall progress: {percentage:F2}% " + $"({FormatSize(uploaded)} / {FormatSize(total)})");
            }
        }

        private static string FormatSize(long bytes)
        {
            double size = bytes;
            string[] units = { "B", "KB", "MB", "GB", "TB" };

            int index = 0;

            while (size >= 1024 && index < units.Length - 1)
            {
                size /= 1024;
                index++;
            }

            return $"{size:F2} {units[index]}";
        }
    }
}
